using FinanceManager.Application.Accounts;
using FinanceManager.Application.Contacts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Application.Savings;
using FinanceManager.Application.Securities;
using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Web.Mcp;
using FinanceManager.Web.Mcp.Tools;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Tests the access-classification contract of <see cref="FmPostingReversalCheckHandler"/>:
/// machine-readable validation kinds decide whether existence information is collapsed.
/// </summary>
public sealed class FmPostingReversalCheckHandlerTests_AccessClassification : McpToolTestBase
{
    private static FmPostingReversalCheckHandler NewHandler(IPostingReversalService reversals)
    {
        var evaluator = new Mock<IMcpScopeEvaluator>();
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(),
                It.IsAny<McpRecordContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Allowed);
        var guard = new McpPostingRecordScopeGuard(
            evaluator.Object,
            Mock.Of<IAccountService>(),
            Mock.Of<IContactService>(),
            Mock.Of<ISavingsPlanService>(),
            Mock.Of<ISecurityService>());
        return new FmPostingReversalCheckHandler(reversals, guard);
    }

    /// <summary>Access and fail-closed owner-resolution failures hide posting existence even when the human-readable text is rephrased.</summary>
    /// <param name="kind">The error kind the validation service reports for the reversal target.</param>
    [Theory]
    [InlineData(ReversalValidationErrorKind.NotFound)]
    [InlineData(ReversalValidationErrorKind.NotAuthorized)]
    [InlineData(ReversalValidationErrorKind.OwnerNotResolvable)]
    [InlineData(ReversalValidationErrorKind.InconsistentOwners)]
    public async Task InvokeAsync_AccessFailureKindWithoutLegacyText_CollapsesToNotFound(ReversalValidationErrorKind kind)
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = new FinanceManager.Domain.Postings.Posting(
            Guid.NewGuid(), FinanceManager.Shared.Dtos.Postings.PostingKind.Bank, Guid.NewGuid(), null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        var postingId = target.Id;
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new[] { "Die Buchungsgruppe kann nicht vollständig geprüft werden." })
            {
                ErrorKinds = new[] { kind }
            });
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { target });
        var handler = NewHandler(reversals.Object);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.False(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("canReverse").GetBoolean());
        Assert.Equal(0, doc.RootElement.GetProperty("errors").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("relatedPostings").GetArrayLength());
    }

    /// <summary>A validation failure after successful authorization remains visible with its fachliche error text.</summary>
    [Fact]
    public async Task InvokeAsync_NoBankDraftSourceForOwner_ReturnsUsefulValidationError()
    {
        // Arrange
        var owner = Guid.NewGuid();
        var target = new FinanceManager.Domain.Postings.Posting(
            Guid.NewGuid(), FinanceManager.Shared.Dtos.Postings.PostingKind.Bank, Guid.NewGuid(), null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        var postingId = target.Id;
        const string error = "Die Buchungsgruppe enthält keine Bankbuchung als Stornogrundlage.";
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new[] { error })
            {
                ErrorKinds = new[] { ReversalValidationErrorKind.NoBankDraftSource }
            });
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { target });
        var handler = NewHandler(reversals.Object);

        // Act
        using var doc = Serialize(await handler.InvokeAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.True(doc.RootElement.GetProperty("found").GetBoolean());
        Assert.False(doc.RootElement.GetProperty("canReverse").GetBoolean());
        Assert.Equal(error, doc.RootElement.GetProperty("errors")[0].GetString());
    }
}
