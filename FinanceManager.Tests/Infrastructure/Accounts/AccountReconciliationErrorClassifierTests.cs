using FinanceManager.Application.Accounts;
using FinanceManager.Infrastructure.Accounts;
using Microsoft.Data.Sqlite;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Accounts;

/// <summary>
/// Tests of the technical error code classification of the reconciliation error classes E1 to E5.
/// The SQLite failures are produced genuinely against throwaway databases; no message text is
/// evaluated anywhere.
/// </summary>
public sealed class AccountReconciliationErrorClassifierTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), "fm-classifier-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Creates the temporary directory.
    /// </summary>
    public AccountReconciliationErrorClassifierTests()
    {
        Directory.CreateDirectory(_tempDir);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            Directory.Delete(_tempDir, true);
        }
        catch
        {
            // best effort cleanup of the throwaway directory
        }
    }

    /// <summary>
    /// A non-SQLite failure is classified as unexpected.
    /// </summary>
    [Fact]
    public void Classify_ShouldReturnUnexpected_WhenExceptionIsNotSqlite()
    {
        var code = AccountReconciliationErrorClassifier.Classify(new InvalidOperationException("boom"));
        Assert.Equal(AccountReconciliationErrorCodes.Unexpected, code);
    }

    /// <summary>
    /// A null argument is rejected.
    /// </summary>
    [Fact]
    public void Classify_ShouldThrow_WhenExceptionIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => AccountReconciliationErrorClassifier.Classify(null!));
    }

    /// <summary>
    /// Genuine lock contention in the chain is classified as the transient lock error (E1).
    /// </summary>
    [Fact]
    public void Classify_ShouldReturnDatabaseLocked_WhenDatabaseIsBusy()
    {
        var contention = ProduceBusyException();
        Assert.Equal(5, contention.SqliteErrorCode);

        var wrapped = new Microsoft.EntityFrameworkCore.DbUpdateException("wrapped", contention);
        Assert.Equal(AccountReconciliationErrorCodes.DatabaseLocked, AccountReconciliationErrorClassifier.Classify(wrapped));
        Assert.Equal(AccountReconciliationErrorCodes.DatabaseLocked, AccountReconciliationErrorClassifier.Classify(contention));
    }

    /// <summary>
    /// A file that is no database at all is classified as database damage (E5).
    /// </summary>
    [Fact]
    public void Classify_ShouldReturnDatabaseDamaged_WhenFileIsNotADatabase()
    {
        var path = Path.Combine(_tempDir, "notadb.db");
        File.WriteAllText(path, "this is not a sqlite database file at all");
        using var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM sqlite_master";
        var exception = Assert.Throws<SqliteException>(() => command.ExecuteScalar());

        Assert.Equal(AccountReconciliationErrorCodes.DatabaseDamaged, AccountReconciliationErrorClassifier.Classify(exception));
    }

    /// <summary>
    /// A non-transient SQLite write failure is classified as a protocol write failure (E1 persistent).
    /// </summary>
    [Fact]
    public void Classify_ShouldReturnProtocolNotWritable_WhenConstraintIsViolated()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (var setup = connection.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE T (Id INTEGER PRIMARY KEY); INSERT INTO T VALUES (1);";
            setup.ExecuteNonQuery();
        }
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO T VALUES (1);";
        var exception = Assert.Throws<SqliteException>(() => command.ExecuteNonQuery());
        Assert.Equal(19, exception.SqliteErrorCode);

        Assert.Equal(AccountReconciliationErrorCodes.ProtocolNotWritable, AccountReconciliationErrorClassifier.Classify(exception));
    }

    private SqliteException ProduceBusyException()
    {
        var path = Path.Combine(_tempDir, "busy.db");
        var connectionString = $"Data Source={path}";
        using var first = new SqliteConnection(connectionString);
        first.Open();
        using (var setup = first.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE L (Id INTEGER PRIMARY KEY);";
            setup.ExecuteNonQuery();
        }
        using var second = new SqliteConnection(connectionString);
        second.Open();
        using var writeTx = second.BeginTransaction();
        using (var writer = second.CreateCommand())
        {
            writer.Transaction = writeTx;
            writer.CommandText = "INSERT INTO L VALUES (1);";
            writer.ExecuteNonQuery();
        }
        using var command = first.CreateCommand();
        command.CommandText = "INSERT INTO L VALUES (2);";
        command.CommandTimeout = 1;
        return Assert.Throws<SqliteException>(() => command.ExecuteNonQuery());
    }
}
