using FinanceManager.Application.Accounts;
using FinanceManager.Application.Contacts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Application.Savings;
using FinanceManager.Application.Securities;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Web.Mcp;
using FinanceManager.Web.Mcp.Tools;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Tests the record-level (datensatzscharf) read-scope enforcement of
/// <see cref="FmPostingReversalCheckHandler"/> (Buchungen, Lesen): the target posting itself
/// must collapse to <c>found: false</c> when the record scope does not allow it, and both the
/// target and the group members must be evaluated with fully resolved record contexts
/// (account type, contact/savings-plan/security category of every anchor).
/// </summary>
public sealed class FmPostingReversalCheckHandlerTests_RecordScopes : McpToolTestBase
{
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

    private static Mock<IPostingReversalService> ValidReversals(Guid postingId, Guid owner, IReadOnlyList<Posting> group)
    {
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(true, Array.Empty<string>()));
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(group);
        reversals.Setup(r => r.GetRelatedPostingsAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(group.Where(p => p.Id != postingId).ToList());
        return reversals;
    }

    private static FmPostingReversalCheckHandler NewHandler(
        IPostingReversalService reversals,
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
        return new FmPostingReversalCheckHandler(reversals, guard);
    }

    private static Mock<IMcpScopeEvaluator> EvaluatorWithVerdict(McpAccessVerdict verdict, List<McpRecordContext>? captured = null)
    {
        var evaluator = new Mock<IMcpScopeEvaluator>();
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(),
                It.IsAny<McpRecordContext>(), It.IsAny<CancellationToken>()))
            .Callback<McpAccess, McpDataType, McpRightKind, McpRecordContext, CancellationToken>(
                (_, _, _, record, _) => captured?.Add(record))
            .ReturnsAsync(verdict);
        return evaluator;
    }

    /// <summary>A target posting denied by the record-level read scope must behave exactly like a missing posting.</summary>
    [Fact]
    public async Task InvokeAsync_TargetDeniedByReadScope_CollapsesToNotFound()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var evaluator = EvaluatorWithVerdict(McpAccessVerdict.Denied);
        var handler = NewHandler(reversals.Object, evaluator);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.False(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("canReverse").GetBoolean());
        Assert.Equal(0, doc.RootElement.GetProperty("errors").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("relatedPostings").GetArrayLength());
    }

    /// <summary>A target posting whose record verdict is not decidable as visible (NotFound) must behave exactly like a missing posting.</summary>
    [Fact]
    public async Task InvokeAsync_TargetRecordNotFound_CollapsesToNotFound()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var evaluator = EvaluatorWithVerdict(McpAccessVerdict.NotFound);
        var handler = NewHandler(reversals.Object, evaluator);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.False(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.Equal(0, doc.RootElement.GetProperty("errors").GetArrayLength());
    }

    /// <summary>An allowed target posting remains visible with the validation outcome.</summary>
    [Fact]
    public async Task InvokeAsync_TargetAllowedByReadScope_ReturnsFound()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid());
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var evaluator = EvaluatorWithVerdict(McpAccessVerdict.Allowed);
        var handler = NewHandler(reversals.Object, evaluator);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.True(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.True(doc.RootElement.GetProperty("canReverse").GetBoolean());
    }

    /// <summary>A group member denied by the record-level read scope must make the whole answer indistinguishable from a missing posting.</summary>
    [Fact]
    public async Task InvokeAsync_GroupMemberDeniedByReadScope_CollapsesToNotFound()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid(), groupId);
        var member = new Posting(Guid.NewGuid(), PostingKind.Contact, null, Guid.NewGuid(), null, null,
            new DateTime(2025, 1, 15), -100m, "contact leg", null, null, null, null);
        member.SetGroup(groupId);
        var reversals = ValidReversals(target.Id, owner, new Posting[] { target, member });

        var evaluator = new Mock<IMcpScopeEvaluator>();
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), McpDataType.Postings, McpRightKind.Read,
                It.Is<McpRecordContext>(r => r.AccountId == target.AccountId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Allowed);
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), McpDataType.Postings, McpRightKind.Read,
                It.Is<McpRecordContext>(r => r.ContactId == member.ContactId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Denied);
        var handler = NewHandler(reversals.Object, evaluator);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.False(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("canReverse").GetBoolean());
        Assert.Equal(0, doc.RootElement.GetProperty("errors").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("relatedPostings").GetArrayLength());
        reversals.Verify(r => r.CanReverseAsync(target.Id, owner, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>A filtered bank member must make the answer indistinguishable from a missing posting — without any validation details.</summary>
    [Fact]
    public async Task InvokeAsync_FilteredBankGroupMember_CollapsesToNotFoundWithoutValidationDetails()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var target = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, Guid.NewGuid(),
            new DateTime(2025, 1, 15), -100m, "security leg", null, null, SecurityPostingSubType.Buy, 2m);
        target.SetGroup(groupId);
        var filteredBankMember = NewBankPosting(Guid.NewGuid(), groupId);
        var reversals = ValidReversals(target.Id, owner, new Posting[] { target, filteredBankMember });

        var evaluator = new Mock<IMcpScopeEvaluator>();
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), McpDataType.Postings, McpRightKind.Read,
                It.Is<McpRecordContext>(r => r.SecurityId == target.SecurityId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Allowed);
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), McpDataType.Postings, McpRightKind.Read,
                It.Is<McpRecordContext>(r => r.AccountId == filteredBankMember.AccountId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Denied);
        var handler = NewHandler(reversals.Object, evaluator);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.False(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("canReverse").GetBoolean());
        Assert.Equal(0, doc.RootElement.GetProperty("errors").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("relatedPostings").GetArrayLength());
        reversals.Verify(r => r.CanReverseAsync(target.Id, owner, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>A filtered already reversed member must not expose its state; the answer is indistinguishable from a missing posting.</summary>
    [Fact]
    public async Task InvokeAsync_FilteredReversedGroupMember_CollapsesToSameNotFoundWithoutValidationDetails()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var target = NewBankPosting(Guid.NewGuid(), groupId);
        var filteredReversedMember = new Posting(Guid.NewGuid(), PostingKind.Contact, null, Guid.NewGuid(), null, null,
            new DateTime(2025, 1, 15), -100m, "contact leg", null, null, null, null);
        filteredReversedMember.SetGroup(groupId);
        var reversalPosting = new Posting(Guid.NewGuid(), PostingKind.Contact, null, filteredReversedMember.ContactId, null, null,
            new DateTime(2025, 1, 16), 100m, "reversal", null, null, null, null);
        filteredReversedMember.SetReversedBy(reversalPosting, owner);

        const string sensitiveDetail = "Cannot reverse posting: group is partially reversed. All-or-nothing policy enforced.";
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(target.Id, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new[] { sensitiveDetail })
            {
                ErrorKinds = new[] { ReversalValidationErrorKind.PartiallyReversedGroup }
            });
        reversals.Setup(r => r.GetPostingGroupAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Posting[] { target, filteredReversedMember });

        var evaluator = new Mock<IMcpScopeEvaluator>();
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), McpDataType.Postings, McpRightKind.Read,
                It.Is<McpRecordContext>(r => r.AccountId == target.AccountId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Allowed);
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), McpDataType.Postings, McpRightKind.Read,
                It.Is<McpRecordContext>(r => r.ContactId == filteredReversedMember.ContactId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Denied);
        var handler = NewHandler(reversals.Object, evaluator);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.False(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("canReverse").GetBoolean());
        Assert.Equal(0, doc.RootElement.GetProperty("errors").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("relatedPostings").GetArrayLength());
        reversals.Verify(r => r.CanReverseAsync(target.Id, owner, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>The record context of a bank posting must carry the account anchor and the resolved account type.</summary>
    [Fact]
    public async Task InvokeAsync_BankPosting_ResolvesAccountTypeIntoRecordContext()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var target = NewBankPosting(accountId);
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var captured = new List<McpRecordContext>();
        var evaluator = EvaluatorWithVerdict(McpAccessVerdict.Allowed, captured);

        var accounts = new Mock<IAccountService>();
        accounts.Setup(a => a.GetAsync(accountId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Girokonto", AccountType.Savings, null, 0m, Guid.NewGuid(), null, SavingsPlanExpectation.None, true));
        var handler = NewHandler(reversals.Object, evaluator, accounts: accounts);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        var targetRecord = Assert.Single(captured);
        Assert.Equal(accountId, targetRecord.AccountId);
        Assert.Equal((short)AccountType.Savings, targetRecord.AccountTypeValue);
    }

    /// <summary>The record context of a contact posting must carry the contact anchor and the resolved contact category — even though the posting kind is not Bank.</summary>
    [Fact]
    public async Task InvokeAsync_ContactPosting_ResolvesContactCategoryIntoRecordContext()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var target = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contactId, null, null,
            new DateTime(2025, 1, 15), -100m, "contact", null, null, null, null);
        var reversals = ValidReversals(target.Id, owner, new[] { target });
        var captured = new List<McpRecordContext>();
        var evaluator = EvaluatorWithVerdict(McpAccessVerdict.Allowed, captured);

        var contacts = new Mock<IContactService>();
        contacts.Setup(c => c.GetAsync(contactId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(contactId, "Kontakt", ContactType.Person, categoryId, null, false, null));
        var handler = NewHandler(reversals.Object, evaluator, contacts: contacts);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        var targetRecord = Assert.Single(captured);
        Assert.Equal(contactId, targetRecord.ContactId);
        Assert.Equal(categoryId, targetRecord.ContactCategoryId);
    }

    /// <summary>The record context of security and savings-plan postings must carry the resolved category of each anchor.</summary>
    [Fact]
    public async Task InvokeAsync_SecurityAndSavingsPlanPostings_ResolveCategoriesIntoRecordContext()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var securityId = Guid.NewGuid();
        var savingsPlanId = Guid.NewGuid();
        var securityCategoryId = Guid.NewGuid();
        var savingsCategoryId = Guid.NewGuid();

        var target = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 1, 15), -100m, "buy", null, null, SecurityPostingSubType.Buy, 2m);
        target.SetGroup(groupId);
        var member = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, savingsPlanId, null,
            new DateTime(2025, 1, 15), 100m, "saving", null, null, null, null);
        member.SetGroup(groupId);
        var reversals = ValidReversals(target.Id, owner, new Posting[] { target, member });
        var captured = new List<McpRecordContext>();
        var evaluator = EvaluatorWithVerdict(McpAccessVerdict.Allowed, captured);

        var securities = new Mock<ISecurityService>();
        securities.Setup(s => s.GetAsync(securityId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityDto { Id = securityId, CategoryId = securityCategoryId });
        var savingsPlans = new Mock<ISavingsPlanService>();
        savingsPlans.Setup(s => s.GetAsync(savingsPlanId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SavingsPlanDto { Id = savingsPlanId, CategoryId = savingsCategoryId });
        var handler = NewHandler(reversals.Object, evaluator, savingsPlans: savingsPlans, securities: securities);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{target.Id}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        var securityRecord = Assert.Single(captured, r => r.SecurityId == securityId);
        Assert.Equal(securityCategoryId, securityRecord.SecurityCategoryId);
        var savingsRecord = Assert.Single(captured, r => r.SavingsPlanId == savingsPlanId);
        Assert.Equal(savingsCategoryId, savingsRecord.SavingsPlanCategoryId);
    }
}
