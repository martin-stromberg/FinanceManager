using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Architecture;

/// <summary>
/// Static regression guard for the SQLite lock-contention fix of the account integrity monitor:
/// scan transactions must be opened explicitly as deferred. Microsoft.Data.Sqlite otherwise uses
/// <c>BEGIN IMMEDIATE</c>, which reserves the database writer slot for the full duration of a
/// purely reading scan and reproduced the booking latency regression of the performance measurement.
/// The guard is intentionally source-based because the precise transaction mode is not observable
/// through EF Core's abstraction.
/// </summary>
public sealed class AccountIntegrityDeferredTransactionGuardTests
{
    private static readonly Regex DeferredTransactionCall = new(
        @"BeginTransaction\s*\(\s*deferred\s*:\s*true\s*\)",
        RegexOptions.Compiled);

    /// <summary>
    /// Verifies that the integrity check contains exactly one explicit deferred transaction opening.
    /// </summary>
    [Fact]
    public void IntegrityCheck_ShouldOpenScanTransactionsAsDeferred()
    {
        var repoRoot = GetRepoRoot();
        var sourcePath = Path.Combine(
            repoRoot,
            "FinanceManager.Infrastructure",
            "Accounts",
            "AccountIntegrityCheckService.cs");

        Assert.True(File.Exists(sourcePath), $"The guarded source file must exist at {sourcePath}.");
        var content = File.ReadAllText(sourcePath);

        Assert.Equal(1, DeferredTransactionCall.Matches(content).Count);
    }

    /// <summary>
    /// Verifies that the read-only reconciliation verification scan also opens its per-account
    /// transaction explicitly as deferred. EF Core's <c>BeginTransactionAsync</c> starts as
    /// BEGIN IMMEDIATE in Microsoft.Data.Sqlite and therefore reserves the writer slot for the
    /// whole pure-read scan — the exact lock class this guard family exists to prevent. The write
    /// transactions of the correction pass are not affected by this guard.
    /// </summary>
    [Fact]
    public void ReconciliationVerification_ShouldOpenScanTransactionsAsDeferred()
    {
        var repoRoot = GetRepoRoot();
        var sourcePath = Path.Combine(
            repoRoot,
            "FinanceManager.Infrastructure",
            "Accounts",
            "AccountReconciliationService.cs");

        Assert.True(File.Exists(sourcePath), $"The guarded source file must exist at {sourcePath}.");
        var content = File.ReadAllText(sourcePath);

        // exactly two pure read-scan transactions: the verification pass scan and the optimistic
        // correction scan; both must be deferred. Write transactions (correction apply, finalize,
        // bootstrap) are not part of this count.
        Assert.Equal(2, DeferredTransactionCall.Matches(content).Count);

        var verifyBody = ExtractMethodBody(content, "VerificationResult> VerifyAsync(Guid");
        Assert.DoesNotContain("BeginTransactionAsync(ct)", verifyBody);
        Assert.Contains("BeginTransaction(deferred: true)", verifyBody);

        var correctionScanBody = ExtractMethodBody(content, "Task<AccountScan?> ScanAccountForCorrectionAsync(Guid");
        Assert.DoesNotContain("BeginTransactionAsync(ct)", correctionScanBody);
        Assert.Contains("BeginTransaction(deferred: true)", correctionScanBody);
    }

    /// <summary>
    /// Verifies that the baseline capture scan — the scan-intensive first production phase after an
    /// upgrade, normally overlapping the booking operation — also opens its per-account transaction
    /// explicitly as deferred. The scan is shared by the capture (<c>CaptureAccountAsync</c> factory
    /// mode) and the exactly-once target resolution; both persist their scan-derived evidence in a
    /// short guarded write transaction, which is not part of this guard. The shared-connection mode
    /// (aggregate rebuild, backup restore) intentionally keeps the scan inside the caller-owned
    /// write transaction because the connection cannot host a second transaction — it is exempt
    /// here because the caller already holds the writer slot for the whole enclosing operation.
    /// </summary>
    [Fact]
    public void BaselineCapture_ShouldOpenScanTransactionsAsDeferred()
    {
        var repoRoot = GetRepoRoot();
        var sourcePath = Path.Combine(
            repoRoot,
            "FinanceManager.Infrastructure",
            "Accounts",
            "AccountReconciliationBaselineService.cs");

        Assert.True(File.Exists(sourcePath), $"The guarded source file must exist at {sourcePath}.");
        var content = File.ReadAllText(sourcePath);

        // exactly one pure read-scan transaction: the capture/target-resolution scan. Write
        // transactions (capture persist, target resolve, bootstrap) are not part of this count.
        Assert.Equal(1, DeferredTransactionCall.Matches(content).Count);

        var scanBody = ExtractMethodBody(content, "Task<CaptureScan?> ScanAccountForCaptureAsync(Guid");
        Assert.DoesNotContain("BeginTransactionAsync(ct)", scanBody);
        Assert.Contains("BeginTransaction(deferred: true)", scanBody);

        // the optimistic capture path must persist through the guarded short write transaction
        // rather than scanning inside BEGIN IMMEDIATE: the factory-mode capture method itself
        // must not open a write transaction around the scan.
        var captureBody = ExtractMethodBody(content, "Task<CaptureOutcome> CaptureAccountAsync(Guid");
        Assert.DoesNotContain("BeginTransactionAsync", captureBody);
        Assert.Contains("ScanAccountForCaptureAsync", captureBody);
        Assert.Contains("TryPersistCaptureAsync", captureBody);
    }

    /// <summary>
    /// Extracts the body of the first method whose declaration contains the supplied signature
    /// needle, using simple brace counting. Sufficient for a source guard, not a general C# parser.
    /// </summary>
    /// <param name="content">Quelltext, aus dem der Methodenrumpf extrahiert wird.</param>
    /// <param name="methodName">Signaturfragment der gesuchten Methode.</param>
    /// <returns>Den extrahierten Methodenrumpf einschließlich seiner geschweiften Klammern.</returns>
    private static string ExtractMethodBody(string content, string methodName)
    {
        var signatureIndex = content.IndexOf(methodName, StringComparison.Ordinal);
        Assert.True(signatureIndex >= 0, $"The method {methodName} must exist in the guarded source.");
        var openBrace = content.IndexOf('{', signatureIndex);
        Assert.True(openBrace >= 0, $"The method {methodName} must have a body.");
        var depth = 0;
        for (var index = openBrace; index < content.Length; index++)
        {
            if (content[index] == '{')
            {
                depth++;
            }
            else if (content[index] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return content.Substring(openBrace, index - openBrace + 1);
                }
            }
        }

        throw new InvalidOperationException($"Unbalanced braces in method {methodName}.");
    }

    /// <summary>
    /// Self-test of the whitespace-tolerant guard pattern.
    /// </summary>
    [Fact]
    public void GuardPattern_ShouldMatchDeferredCall_AndRejectDefaultCall()
    {
        Assert.Matches(DeferredTransactionCall, "connection.BeginTransaction(deferred: true);");
        Assert.Matches(DeferredTransactionCall, "connection.BeginTransaction( deferred : true );");
        Assert.DoesNotMatch(DeferredTransactionCall, "connection.BeginTransaction();");
        Assert.DoesNotMatch(DeferredTransactionCall, "connection.BeginTransaction(deferred: false);");
    }

    private static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 4; i++)
        {
            dir = dir.Parent ?? throw new InvalidOperationException("Unable to resolve repository root.");
        }

        return dir.FullName;
    }
}
