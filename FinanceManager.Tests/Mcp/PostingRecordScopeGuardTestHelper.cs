using FinanceManager.Application.Accounts;
using FinanceManager.Application.Contacts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Savings;
using FinanceManager.Application.Securities;
using FinanceManager.Domain.Mcp;
using FinanceManager.Web.Mcp;
using Moq;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Test factory for <see cref="McpPostingRecordScopeGuard"/> instances whose evaluator mock
/// allows every record — for handler tests that do not exercise the record-scope dimension.
/// </summary>
internal static class PostingRecordScopeGuardTestHelper
{
    /// <summary>Creates a guard that allows every posting record.</summary>
    /// <returns>The configured guard.</returns>
    public static McpPostingRecordScopeGuard AllowAll()
    {
        var evaluator = new Mock<IMcpScopeEvaluator>();
        evaluator.Setup(e => e.CheckRecordAccessAsync(
                It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(),
                It.IsAny<McpRecordContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(McpAccessVerdict.Allowed);
        return new McpPostingRecordScopeGuard(
            evaluator.Object,
            Mock.Of<IAccountService>(),
            Mock.Of<IContactService>(),
            Mock.Of<ISavingsPlanService>(),
            Mock.Of<ISecurityService>());
    }
}
