using FinanceManager.Application.Accounts;
using FinanceManager.Application.Contacts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Application.Savings;
using FinanceManager.Application.Securities;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Web.Mcp;
using FinanceManager.Web.Mcp.Tools;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Tests the record-level (datensatzscharf) delete-scope enforcement of
/// <see cref="FmPostingReverseHandler"/> (Buchungen, Löschung): before the enqueue and again
/// before the approved execution the target posting and every affected group member must be
/// checked with <see cref="McpRightKind.Delete"/> against fully resolved record contexts.
/// A negative or undecidable verdict on any member forbids the reversal and is classified
/// as a vanished target — never as a distinguishable scope error.
/// </summary>
public sealed class FmPostingReverseHandlerTests_RecordScopes : McpToolTestBase
{
    /// <inheritdoc />
    protected override McpAccessLevel DefaultLevel => McpAccessLevel.Buchhalter;

    private static Posting NewBankPosting(Guid accountId, Guid? groupId = null)
    {
        var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        if (groupId.HasValue)
        {
            posting.SetGroup(groupId.Value);
        }
        return posting;
    }

    private const string FachlichesDetail = "fachlicher Validierungszustand, der niemals nach außen dringen darf";

    private static Mock<IPostingReversalService> ValidReversals(Guid postingId, Guid owner, IReadOnlyList<Posting> group)
        => ReversalsWithValidation(postingId, owner, group, new ReversalValidationDto(true, Array.Empty<string>()));

    private static Mock<IPostingReversalService> InvalidReversals(Guid postingId, Guid owner, IReadOnlyList<Posting> group, ReversalValidationErrorKind kind)
        => ReversalsWithValidation(postingId, owner, group, new ReversalValidationDto(false, new[] { FachlichesDetail })
        {
            ErrorKinds = new[] { kind }
        });

    private static Mock<IPostingReversalService> ReversalsWithValidation(Guid postingId, Guid owner, IReadOnlyList<Posting> group, ReversalValidationDto validation)
    {
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(validation);
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(group);
        reversals.Setup(r => r.ReversePostingAsync(postingId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalResultDto(
                group.Select(p => p.Id).ToList(),
                group.Select(_ => Guid.NewGuid()).ToList(),
                Guid.NewGuid()));
        return reversals;
    }

    private static Mock<IMcpAuditWriter> NewAuditWriter()
    {
        var auditWriter = new Mock<IMcpAuditWriter>();
        auditWriter.Setup(x => x.StageAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((McpAuditEntry?)null);
        return auditWriter;
    }

    private static FmPostingReverseHandler NewHandler(
        IPostingReversalService reversals,
        IMcpAuditWriter auditWriter,
        Mock<IMcpScopeEvaluator> evaluator,
        Mock<IAccountService>? accounts = null,
        Mock<IContactService>? contacts = null,
        Mock<ISavingsPlanService>? savingsPlans = null,
        Mock<ISecurityService>? securities = null)
    {
        var guard = new McpPostingRecordScopeGuard(
            evaluator.Object,
            (accounts ?? new Mock<IAccountService>()).Object,
            (contacts ?? new Mock<IContactService>()).Object,
            (savingsPlans ?? new Mock<ISavingsPlanService>()).Object,
            (securities ?? new Mock<ISecurityService>()).Object);
        return new FmPostingReverseHandler(reversals, auditWriter, guard);
    }

    private static Mock<IMcpScopeEvaluator> EvaluatorReturning(
        Func<McpRecordContext, McpAccessVerdict> verdict, List<(McpRightKind Right, McpRecordContext Record)>? captured = null)
    {
        var evaluator = new Mock<IMcpScopeEvaluator>();
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(),
                It.IsAny<McpRecordContext>(), It.IsAny<CancellationToken>()))
            .Callback<McpAccess, McpDataType, McpRightKind, McpRecordContext, CancellationToken>(
                (_, _, right, record, _) => captured?.Add((right, record)))
            .ReturnsAsync((McpAccess _, McpDataType _, McpRightKind _, McpRecordContext record, CancellationToken _) => verdict(record));
        return evaluator;
    }

    /// <summary>The enqueue-time validation must reject the request when the target posting is denied by the delete scope.</summary>
    [Fact]
    public async Task ValidateRequest_TargetDeniedByDeleteScope_ThrowsTargetGone()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var evaluator = EvaluatorReturning(_ => McpAccessVerdict.Denied);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.ValidateRequestAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
    }

    /// <summary>The enqueue-time validation must reject the request when any affected group member is denied by the delete scope.</summary>
    [Fact]
    public async Task ValidateRequest_GroupMemberDeniedByDeleteScope_ThrowsTargetGone()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid(), groupId);
        var member = new Posting(Guid.NewGuid(), PostingKind.Contact, null, Guid.NewGuid(), null, null,
            new DateTime(2025, 1, 15), -100m, "contact leg", null, null, null, null);
        member.SetGroup(groupId);
        var reversals = ValidReversals(target.Id, owner, new Posting[] { target, member });
        var evaluator = EvaluatorReturning(record =>
            record.ContactId == member.ContactId ? McpAccessVerdict.Denied : McpAccessVerdict.Allowed);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.ValidateRequestAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
    }

    /// <summary>The approved execution must re-check the delete scope and reject when the target became filtered since approval.</summary>
    [Fact]
    public async Task InvokeAsync_TargetDeniedAtApprovedExecution_ThrowsTargetGoneAndDoesNotReverse()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var evaluator = EvaluatorReturning(_ => McpAccessVerdict.Denied);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"),
            NewCallContext(NewAccessContext(owner).Object, McpToolExecutionMode.ApprovedExecution), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        reversals.Verify(r => r.ReversePostingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>An undecidable record verdict (NotFound) must forbid the execution exactly like a denial.</summary>
    [Fact]
    public async Task InvokeAsync_TargetRecordUndecidableAtExecution_ThrowsTargetGoneAndDoesNotReverse()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var evaluator = EvaluatorReturning(_ => McpAccessVerdict.NotFound);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"),
            NewCallContext(NewAccessContext(owner).Object, McpToolExecutionMode.ApprovedExecution), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        reversals.Verify(r => r.ReversePostingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>A fully allowed group executes the reversal at approved execution.</summary>
    [Fact]
    public async Task InvokeAsync_AllowedDeleteScope_ExecutesReversal()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var evaluator = EvaluatorReturning(_ => McpAccessVerdict.Allowed);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var result = await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"),
            NewCallContext(NewAccessContext(owner).Object, McpToolExecutionMode.ApprovedExecution), CancellationToken.None);

        // Assert
        using var doc = Serialize(result);
        Assert.True(doc.RootElement.GetProperty("applied").GetBoolean());
        reversals.Verify(r => r.ReversePostingAsync(target.Id, owner, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>The record check must use the Löschung right for the target and every group member with fully resolved classification values.</summary>
    [Fact]
    public async Task InvokeAsync_GroupOfTwo_ChecksAllMembersWithDeleteRightAndResolvedContext()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var target = NewBankPosting(accountId, groupId);
        var member = new Posting(Guid.NewGuid(), PostingKind.Contact, null, Guid.NewGuid(), null, null,
            new DateTime(2025, 1, 15), -100m, "contact leg", null, null, null, null);
        member.SetGroup(groupId);
        var reversals = ValidReversals(target.Id, owner, new Posting[] { target, member });
        var captured = new List<(McpRightKind Right, McpRecordContext Record)>();
        var evaluator = EvaluatorReturning(_ => McpAccessVerdict.Allowed, captured);

        var accounts = new Mock<IAccountService>();
        accounts.Setup(a => a.GetAsync(accountId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Girokonto", AccountType.Giro, null, 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, true));
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator, accounts: accounts);

        // Act
        await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"),
            NewCallContext(NewAccessContext(owner).Object, McpToolExecutionMode.ApprovedExecution), CancellationToken.None);

        // Assert
        Assert.Equal(2, captured.Count);
        Assert.All(captured, c => Assert.Equal(McpRightKind.Delete, c.Right));
        var targetRecord = Assert.Single(captured, c => c.Record.AccountId == accountId).Record;
        Assert.Equal((short)AccountType.Giro, targetRecord.AccountTypeValue);
        Assert.Single(captured, c => c.Record.ContactId == member.ContactId);
    }

    /// <summary>A filtered target that is additionally already reversed must still collapse to
    /// Err_TargetGone at enqueue time — the scope filter suppresses every fachliche validation class,
    /// otherwise existence and state of the filtered record would leak.</summary>
    [Fact]
    public async Task ValidateRequest_TargetFilteredAndAlreadyReversed_ThrowsTargetGoneWithoutFachlicheDetails()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = InvalidReversals(target.Id, owner, new[] { target }, ReversalValidationErrorKind.AlreadyReversed);
        var evaluator = EvaluatorReturning(_ => McpAccessVerdict.Denied);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.ValidateRequestAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        Assert.Equal("The posting no longer exists.", ex.Message);
        Assert.DoesNotContain(FachlichesDetail, ex.Message);
    }

    /// <summary>A filtered group member plus a fachlich invalid target must still collapse to
    /// Err_TargetGone at enqueue time — never to a distinguishable validation class.</summary>
    [Fact]
    public async Task ValidateRequest_GroupMemberFilteredAndValidationFailed_ThrowsTargetGoneWithoutFachlicheDetails()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid(), groupId);
        var member = new Posting(Guid.NewGuid(), PostingKind.Contact, null, Guid.NewGuid(), null, null,
            new DateTime(2025, 1, 15), -100m, "contact leg", null, null, null, null);
        member.SetGroup(groupId);
        var reversals = InvalidReversals(target.Id, owner, new Posting[] { target, member }, ReversalValidationErrorKind.IsReversal);
        var evaluator = EvaluatorReturning(record =>
            record.ContactId == member.ContactId ? McpAccessVerdict.Denied : McpAccessVerdict.Allowed);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.ValidateRequestAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        Assert.Equal("The posting no longer exists.", ex.Message);
        Assert.DoesNotContain(FachlichesDetail, ex.Message);
    }

    /// <summary>The approved execution must apply the same suppression: a target filtered since
    /// approval that is already reversed collapses to Err_TargetGone and the reversal never runs.</summary>
    [Fact]
    public async Task InvokeAsync_TargetFilteredAndAlreadyReversedAtExecution_ThrowsTargetGoneWithoutFachlicheDetails()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = InvalidReversals(target.Id, owner, new[] { target }, ReversalValidationErrorKind.AlreadyReversed);
        var evaluator = EvaluatorReturning(_ => McpAccessVerdict.NotFound);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"),
            NewCallContext(NewAccessContext(owner).Object, McpToolExecutionMode.ApprovedExecution), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        Assert.Equal("The posting no longer exists.", ex.Message);
        Assert.DoesNotContain(FachlichesDetail, ex.Message);
        reversals.Verify(r => r.ReversePostingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>The approved execution must suppress fachliche validation classes for a group member
    /// filtered since approval exactly like at enqueue time.</summary>
    [Fact]
    public async Task InvokeAsync_GroupMemberFilteredAndValidationFailedAtExecution_ThrowsTargetGoneWithoutFachlicheDetails()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid(), groupId);
        var member = new Posting(Guid.NewGuid(), PostingKind.Contact, null, Guid.NewGuid(), null, null,
            new DateTime(2025, 1, 15), -100m, "contact leg", null, null, null, null);
        member.SetGroup(groupId);
        var reversals = InvalidReversals(target.Id, owner, new Posting[] { target, member }, ReversalValidationErrorKind.PartiallyReversedGroup);
        var evaluator = EvaluatorReturning(record =>
            record.ContactId == member.ContactId ? McpAccessVerdict.NotFound : McpAccessVerdict.Allowed);
        var handler = NewHandler(reversals.Object, NewAuditWriter().Object, evaluator);

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"),
            NewCallContext(NewAccessContext(owner).Object, McpToolExecutionMode.ApprovedExecution), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        Assert.Equal("The posting no longer exists.", ex.Message);
        Assert.DoesNotContain(FachlichesDetail, ex.Message);
        reversals.Verify(r => r.ReversePostingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
