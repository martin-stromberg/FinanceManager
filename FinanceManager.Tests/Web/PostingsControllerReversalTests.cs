using FinanceManager.Application;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Application.Postings;
using FinanceManager.Application.Reports;
using FinanceManager.Infrastructure;
using FinanceManager.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;

namespace FinanceManager.Tests.Web;

/// <summary>
/// HTTP status mapping tests for <see cref="PostingsController.ReversePosting"/>: the 409 Conflict
/// mapping must be type-based via <see cref="PostingAlreadyReversedException"/> and therefore
/// independent of the freely rephrasable human-readable message text.
/// </summary>
public sealed class PostingsControllerReversalTests
{
    private static readonly Guid UserId = new("11111111-0000-0000-0000-000000000001");

    private static PostingsController CreateController(Mock<IPostingReversalService> reversalService)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        var current = new Mock<ICurrentUserService>();
        current.SetupGet(c => c.UserId).Returns(UserId);
        return new PostingsController(
            db,
            current.Object,
            Mock.Of<FinanceManager.Web.Services.IPostingsQueryService>(),
            Mock.Of<IPostingExportService>(),
            new ConfigurationBuilder().Build(),
            Mock.Of<IPostingTimeSeriesService>(),
            reversalService.Object);
    }

    /// <summary>
    /// A <see cref="PostingAlreadyReversedException"/> maps to 409 Conflict even when its message
    /// text contains none of the formerly required English substrings — the mapping is type-based.
    /// </summary>
    [Fact]
    public async Task ReversePosting_WhenAlreadyReversedExceptionWithArbitraryText_Returns409()
    {
        // Arrange
        var reversalService = new Mock<IPostingReversalService>();
        reversalService
            .Setup(s => s.ReversePostingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PostingAlreadyReversedException("Völlig frei formulierter Konflikttext ohne die früheren Schlüsselwörter"));
        var controller = CreateController(reversalService);

        // Act
        var result = await controller.ReversePosting(Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);
    }

    /// <summary>
    /// A generic validation failure remains a 400 Bad Request.
    /// </summary>
    [Fact]
    public async Task ReversePosting_WhenGenericInvalidOperationException_Returns400()
    {
        // Arrange
        var reversalService = new Mock<IPostingReversalService>();
        reversalService
            .Setup(s => s.ReversePostingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Fachlicher Validierungsfehler"));
        var controller = CreateController(reversalService);

        // Act
        var result = await controller.ReversePosting(Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, objectResult.StatusCode);
    }

    /// <summary>
    /// A posting whose existence or ownership cannot be verified for the caller normalizes to
    /// 404 Not Found — indistinguishable from a missing posting, so the existence of foreign
    /// postings cannot be probed. No 403 semantic exists on this endpoint.
    /// </summary>
    [Fact]
    public async Task ReversePosting_WhenTargetNotVerifiable_Returns404()
    {
        // Arrange
        var reversalService = new Mock<IPostingReversalService>();
        reversalService
            .Setup(s => s.ReversePostingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PostingReversalTargetNotVerifiableException("user is not authorized / posting missing / not verifiable"));
        var controller = CreateController(reversalService);

        // Act
        var result = await controller.ReversePosting(Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, objectResult.StatusCode);
    }

    /// <summary>
    /// Existence- and ownership-classified validation outcomes (NotFound, NotAuthorized,
    /// OwnerNotResolvable, InconsistentOwners) collapse to one indistinguishable negative answer:
    /// neither the errors nor the error kinds may reveal whether the posting exists, is foreign or
    /// integrity-broken.
    /// </summary>
    /// <param name="kind">The existence- or ownership-classified error kind the validation service reports.</param>
    [Theory]
    [InlineData(ReversalValidationErrorKind.NotFound)]
    [InlineData(ReversalValidationErrorKind.NotAuthorized)]
    [InlineData(ReversalValidationErrorKind.OwnerNotResolvable)]
    [InlineData(ReversalValidationErrorKind.InconsistentOwners)]
    public async Task ValidateReversal_ExistenceClassifiedErrors_CollapseToUniformNegativeAnswer(ReversalValidationErrorKind kind)
    {
        // Arrange
        var reversalService = new Mock<IPostingReversalService>();
        reversalService
            .Setup(s => s.CanReverseAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new[] { $"distinguishing detail for {kind}" }) { ErrorKinds = new[] { kind } });
        var controller = CreateController(reversalService);

        // Act
        var result = await controller.ValidateReversal(Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<ReversalValidationDto>(ok.Value);
        Assert.False(dto.IsValid);
        Assert.Equal(new[] { ReversalValidationErrorKind.NotFound }, dto.ErrorKinds);
        Assert.DoesNotContain(dto.Errors, e => e.Contains(kind.ToString(), StringComparison.Ordinal));
    }

    /// <summary>
    /// Fachliche validation outcomes of a verifiably own posting (here: already reversed) keep their
    /// detailed errors and error kinds — the normalization only covers existence and ownership.
    /// </summary>
    [Fact]
    public async Task ValidateReversal_FachlicheErrors_StayDetailed()
    {
        // Arrange
        var reversalService = new Mock<IPostingReversalService>();
        reversalService
            .Setup(s => s.CanReverseAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new[] { "Posting was already reversed" }) { ErrorKinds = new[] { ReversalValidationErrorKind.AlreadyReversed } });
        var controller = CreateController(reversalService);

        // Act
        var result = await controller.ValidateReversal(Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<ReversalValidationDto>(ok.Value);
        Assert.False(dto.IsValid);
        Assert.Equal(new[] { ReversalValidationErrorKind.AlreadyReversed }, dto.ErrorKinds);
        Assert.Contains(dto.Errors, e => e.Contains("already reversed", StringComparison.Ordinal));
    }
}
