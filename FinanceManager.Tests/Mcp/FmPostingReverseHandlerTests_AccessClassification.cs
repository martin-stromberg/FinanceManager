using FinanceManager.Application.Mcp;
using FinanceManager.Application.Postings;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Web.Mcp;
using FinanceManager.Web.Mcp.Tools;
using Moq;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Tests the fail-closed access classification of <see cref="FmPostingReverseHandler"/>:
/// owner-resolution failures that make the posting group's ownership unverifiable must
/// collapse to <c>Err_TargetGone</c> without leaking internal integrity details — consistent
/// with <see cref="FmPostingReversalCheckHandler"/>.
/// </summary>
public sealed class FmPostingReverseHandlerTests_AccessClassification : McpToolTestBase
{
    private const string InternalDetail = "Interne Integritätsdetails der Buchungsgruppe: gemischte Besitzer, gelöschte Referenzen";

    private static Mock<IPostingReversalService> ReversalsFailingWith(Guid postingId, Guid owner, ReversalValidationErrorKind kind)
    {
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new[] { InternalDetail })
            {
                ErrorKinds = new[] { kind }
            });
        // The record-level scope gate runs before the validation and must pass here — the tests
        // exercise the validation classification of records the caller may fully see.
        var groupPosting = new FinanceManager.Domain.Postings.Posting(Guid.NewGuid(), FinanceManager.Shared.Dtos.Postings.PostingKind.Bank,
            Guid.NewGuid(), null, null, null, new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { groupPosting });
        return reversals;
    }

    /// <summary>The enqueue-time validation must classify unverifiable ownership as Err_TargetGone and must not forward internal service details.</summary>
    /// <param name="kind">The unverifiable-ownership error kind the validation service reports.</param>
    [Theory]
    [InlineData(ReversalValidationErrorKind.OwnerNotResolvable)]
    [InlineData(ReversalValidationErrorKind.InconsistentOwners)]
    public async Task ValidateRequest_UnverifiableOwnershipKind_ThrowsTargetGoneWithoutDetails(ReversalValidationErrorKind kind)
    {
        // Arrange
        var owner = Guid.NewGuid();
        var postingId = Guid.NewGuid();
        var reversals = ReversalsFailingWith(postingId, owner, kind);
        var handler = new FmPostingReverseHandler(reversals.Object, Mock.Of<IMcpAuditWriter>(), PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.ValidateRequestAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), NewCallContext(NewAccessContext(owner).Object), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        Assert.DoesNotContain(InternalDetail, ex.Message);
    }

    /// <summary>The execution-time validation must classify unverifiable ownership as Err_TargetGone and must not forward internal service details.</summary>
    /// <param name="kind">The unverifiable-ownership error kind the validation service reports.</param>
    [Theory]
    [InlineData(ReversalValidationErrorKind.OwnerNotResolvable)]
    [InlineData(ReversalValidationErrorKind.InconsistentOwners)]
    public async Task InvokeAsync_UnverifiableOwnershipKindAtExecution_ThrowsTargetGoneWithoutDetails(ReversalValidationErrorKind kind)
    {
        // Arrange
        var owner = Guid.NewGuid();
        var postingId = Guid.NewGuid();
        var reversals = ReversalsFailingWith(postingId, owner, kind);
        var handler = new FmPostingReverseHandler(reversals.Object, Mock.Of<IMcpAuditWriter>(), PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), NewCallContext(NewAccessContext(owner).Object, McpToolExecutionMode.ApprovedExecution), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        Assert.DoesNotContain(InternalDetail, ex.Message);
    }
}
