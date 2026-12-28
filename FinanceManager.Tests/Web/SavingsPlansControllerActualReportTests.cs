using FinanceManager.Application;
using FinanceManager.Application.Attachments;
using FinanceManager.Application.Common;
using FinanceManager.Application.Exceptions;
using FinanceManager.Application.Savings;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Web;

/// <summary>
/// HTTP error mapping tests of <see cref="SavingsPlansController.ReportActualBalanceAsync"/>.
/// </summary>
public sealed class SavingsPlansControllerActualReportTests
{
    private static readonly Guid UserId = new("11111111-0000-0000-0000-000000000002");

    private static SavingsPlansController CreateController(Mock<ISavingsPlanService> savingsPlans)
    {
        var current = new Mock<ICurrentUserService>();
        current.SetupGet(c => c.UserId).Returns(UserId);
        return new SavingsPlansController(
            savingsPlans.Object,
            Mock.Of<ISavingsPlanAccountLinkService>(),
            current.Object,
            Mock.Of<IAttachmentService>(),
            NullLogger<SavingsPlansController>.Instance,
            Mock.Of<IParentAssignmentService>(),
            Mock.Of<IStringLocalizer<FinanceManager.Web.Controllers.Controller>>());
    }

    /// <summary>
    /// A retryable database concurrency conflict maps to 409 Conflict with a stable machine-readable
    /// ProblemDetails contract instead of the non-retryable invalid-operation branch or a 500 response.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_ShouldReturnRetryableConflictProblem_WhenDatabaseConcurrencyConflictOccurs()
    {
        // Arrange
        var savingsPlans = new Mock<ISavingsPlanService>();
        savingsPlans
            .Setup(s => s.ReportActualBalanceAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DatabaseConcurrencyConflictException(
                "The report conflicted with concurrent database work.",
                new InvalidOperationException("provider detail")));
        var controller = CreateController(savingsPlans);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                TraceIdentifier = "trace-savings-concurrency"
            }
        };

        // Act
        var result = await controller.ReportActualBalanceAsync(
            Guid.NewGuid(),
            new SavingsPlanActualReportRequest(50m),
            TestContext.Current.CancellationToken);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal("Err_ConcurrencyConflict", problem.Extensions["code"]);
        Assert.Equal(true, problem.Extensions["retryable"]);
        Assert.Equal("trace-savings-concurrency", problem.Extensions["traceId"]);
    }
}
