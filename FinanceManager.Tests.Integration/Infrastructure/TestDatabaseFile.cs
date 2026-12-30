using Microsoft.Data.Sqlite;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Sole owner of a unique temporary SQLite database file for file-backed integration tests.
/// The file deliberately survives the disposal of individual hosts so a test can restart the
/// application against the same database. Only this class deletes the database file and its
/// <c>-wal</c>/<c>-shm</c> companions, and only after the connection pool of exactly this
/// connection string has been cleared.
/// </summary>
public sealed class TestDatabaseFile : IDisposable
{
    /// <summary>
    /// Initializes a new instance with a unique, not yet existing temp file path.
    /// </summary>
    /// <param name="defaultTimeoutSeconds">SQLite busy timeout in seconds applied to every connection
    /// using <see cref="ConnectionString"/>. Defaults to 30 (the Microsoft.Data.Sqlite default).
    /// Lock-contention tests pass a small value so the bounded retry of the application exhausts
    /// within the test-controlled locking window instead of multiplying the full 30-second wait
    /// per attempt.</param>
    public TestDatabaseFile(int defaultTimeoutSeconds = 30)
    {
        DatabasePath = Path.Combine(Path.GetTempPath(), $"fm-testdb-{Guid.NewGuid():N}.db");
        DefaultTimeoutSeconds = defaultTimeoutSeconds;
    }

    /// <summary>
    /// SQLite busy timeout in seconds applied to connections using <see cref="ConnectionString"/>.
    /// </summary>
    public int DefaultTimeoutSeconds { get; }

    /// <summary>
    /// Absolute path of the database file. The file itself is created by the first SQLite
    /// connection that writes to it, not by this class.
    /// </summary>
    public string DatabasePath { get; }

    /// <summary>
    /// Connection string every consumer of this file must use, so the pool eviction in
    /// <see cref="Dispose"/> matches exactly the pooled connections of the tested hosts.
    /// </summary>
    public string ConnectionString => $"Data Source={DatabasePath};Default Timeout={DefaultTimeoutSeconds}";

    /// <summary>
    /// Whether the database file currently exists on disk.
    /// </summary>
    /// <remarks>Die Prüfung bezieht sich auf <c>DatabasePath</c> als Speicherort der Datenbankdatei. <![CDATA[<param name="DatabasePath">Pfad der Testdatenbankdatei.</param>]]></remarks>
    /// <value>True, wenn die Datenbankdatei derzeit auf dem Datenträger vorhanden ist.</value>
    public bool Exists => File.Exists(DatabasePath);

    /// <summary>
    /// Clears the connection pool of exactly this file's connection string and deletes the
    /// database file together with its <c>-wal</c> and <c>-shm</c> companions. Missing files
    /// are ignored; transient sharing violations are retried briefly because pooled SQLite
    /// handles can lag behind the pool eviction by a few milliseconds.
    /// </summary>
    public void Dispose()
    {
        try
        {
            SqliteConnection.ClearPool(new SqliteConnection(ConnectionString));
        }
        catch (SqliteException)
        {
            // Pool eviction must never prevent the cleanup attempt.
        }

        foreach (var path in new[] { DatabasePath, DatabasePath + "-wal", DatabasePath + "-shm" })
        {
            DeleteWithRetry(path);
        }
    }

    private static void DeleteWithRetry(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                File.Delete(path);
                return;
            }
            catch (IOException) when (attempt < 19)
            {
                Thread.Sleep(100);
            }
            catch (UnauthorizedAccessException) when (attempt < 19)
            {
                Thread.Sleep(100);
            }
        }
    }
}
