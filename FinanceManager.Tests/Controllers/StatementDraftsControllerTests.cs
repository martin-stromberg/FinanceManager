using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Application.Attachments;
using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Attachments;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Infrastructure.Statements.Parsers;
using FinanceManager.Shared.Dtos.Common;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Globalization;
using System.Text;
using FinanceManager.Tests.TestHelpers;

namespace FinanceManager.Tests.Controllers;

/// <summary>
/// Tests for <see cref="StatementDraftsController"/> against a real SQLite-backed <see cref="AppDbContext"/>,
/// covering statement upload/parsing, draft entry lookups (including split-sum aggregation across an
/// upload group of files that belong to the same statement), booking conflict handling, and the mass-import
/// batch endpoint.
/// </summary>
public sealed class StatementDraftsControllerTests
{
    private static (StatementDraftsController controller, AppDbContext db, Guid userId) Create(IMassImportOrchestrator? massImportOrchestrator = null, FinanceManager.Web.Infrastructure.MassImport.MassImportOptions? massImportOptions = null)
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var owner = new FinanceManager.Domain.Users.User("owner", "hash", true);
        db.Users.Add(owner);
        db.SaveChanges();
        var ownerContact = new Contact(owner.Id, "Ich", ContactType.Self, null, null);
        db.Contacts.Add(ownerContact);
        db.SaveChanges();

        var current = new TestCurrentUserService { UserId = owner.Id };
        var services = new ServiceCollection();
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddSingleton(db);
        services.AddLogging();
        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.AddScoped<IStatementFileParser, ING_CSV_StatementFileParser>();
        services.AddScoped<IStatementFileParser, ING_PDF_StatementFileParser>();
        services.AddScoped<IStatementFileParser, Barclays_PDF_StatementFileParser>();
        services.AddScoped<IStatementFileParser, Wuestenrot_StatementFileParser>();
        services.AddScoped<IStatementFileParser, Backup_JSON_StatementFileParser>();
        services.AddScoped<IStatementFile, Barclays_PDF_StatementFile>();
        services.AddScoped<IStatementFile, ING_PDF_StatementFile>();
        services.AddScoped<IStatementFile, ING_Csv_StatementFile>();
        services.AddScoped<IStatementFile, Wuestenrot_PDF_StatementFile>();
        services.AddScoped<IStatementFileFactory>(sp => new StatementFileFactory(sp));

        var sp = services.BuildServiceProvider();
        db = sp.GetRequiredService<AppDbContext>();

        var accountService = new StubAccountService();
        var draftService = new StatementDraftService(db, new PostingAggregateService(db), accountService, sp.GetRequiredService<IStatementFileFactory>(), sp.GetServices<IStatementFileParser>(), NullLogger<StatementDraftService>.Instance, null);
        var logger = sp.GetRequiredService<ILogger<StatementDraftsController>>();
        var taskManager = new DummyBackgroundTaskManager();
        var attachment = sp.GetRequiredService<IAttachmentService>();
        var localizer = sp.GetRequiredService<IStringLocalizer<FinanceManager.Web.Controllers.Controller>>();
        var exportService = new FinanceManager.Infrastructure.Reports.StatementDraftExportService(db, NullLogger<FinanceManager.Infrastructure.Reports.StatementDraftExportService>.Instance);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();

        var controller = new StatementDraftsController(draftService, current, logger, localizer, taskManager, attachment, exportService, config, null, massImportOrchestrator,
            massImportOptions == null ? null : Microsoft.Extensions.Options.Options.Create(massImportOptions));
        return (controller, db, current.UserId);
    }

    private sealed class DummyBackgroundTaskManager : IBackgroundTaskManager
    {
        private readonly List<BackgroundTaskInfo> _tasks = new();
        public BackgroundTaskInfo Enqueue(BackgroundTaskType type, Guid userId, object? payload = null, bool allowDuplicate = false)
        {
            var info = new BackgroundTaskInfo(Guid.NewGuid(), type, userId, DateTime.UtcNow, BackgroundTaskStatus.Queued, 0, 0, "Queued", 0, 0, null, null, null, null, null, null, null);
            _tasks.Add(info);
            return info;
        }
        public IReadOnlyList<BackgroundTaskInfo> GetAll() => _tasks;
        public BackgroundTaskInfo? Get(Guid id) => _tasks.FirstOrDefault(t => t.Id == id);
        public bool TryCancel(Guid id) => false;
        public bool TryRemoveQueued(Guid id) => false;
        public bool TryDequeueNext(out Guid id) { id = Guid.Empty; return false; }
        public void UpdateTaskInfo(BackgroundTaskInfo info) { }
        public SemaphoreSlim Semaphore => new(1, 1);
    }

    private sealed class TestCurrentUserService : FinanceManager.Application.ICurrentUserService
    {
        public Guid UserId { get; internal set; } = Guid.NewGuid();
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
        public string? PreferredLanguage => null;
    }


    /// <summary>
    /// Verifies that uploading a recognized statement file (a Backup-format JSON export here) is parsed and
    /// persisted as a new <see cref="FinanceManager.Domain.Statements.StatementDraft"/>.
    /// </summary>
    [Fact]
    public async Task UploadAsync_ShouldCreateDraft()
    {
        var (controller, db, user) = Create();
        var account = new Account(user, AccountType.Giro, "A", null, Guid.NewGuid());
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var bytes = Encoding.UTF8.GetBytes($"{{\"Type\":\"Backup\",\"Version\":2}}\n{{ \"BankAccounts\": [{{ \"IBAN\": \"{account.Iban}\"}}], \"BankAccountLedgerEntries\": [], \"BankAccountJournalLines\": [{{\"Id\": 1,\"PostingDate\": \"2017-07-15T00:00:00\",\"ValutaDate\": \"2017-07-15T00:00:00\",\"PostingDescription\": \"Lastschrift\",\"SourceName\": \"GEZ\",\"Description\": \"GEZ Gebuehr\",\"CurrencyCode\": \"EUR\",\"Amount\": -97.95,\"CreatedAt\": \"2017-07-16T12:33:42.000041\"}}] }}");
        var formFile = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "file.csv")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/csv"
        };

        var result = await controller.UploadAsync(formFile, TestContext.Current.CancellationToken);
        Assert.IsType<OkObjectResult>(result);
    }

    /// <summary>
    /// Verifies that adding an entry to a draft id that does not exist returns 404 rather than creating an
    /// orphaned entry.
    /// </summary>
    [Fact]
    public async Task AddEntry_ShouldReturnNotFound_ForUnknownDraft()
    {
        var (controller, _, _) = Create();
        var response = await controller.AddEntryAsync(Guid.NewGuid(), new StatementDraftAddEntryRequest(DateTime.UtcNow.Date, 10m, "X"), TestContext.Current.CancellationToken);
        Assert.IsType<NotFoundResult>(response);
    }

    /// <summary>
    /// Verifies that committing a draft id that does not exist returns 404.
    /// </summary>
    [Fact]
    public async Task Commit_ShouldReturnNotFound_WhenDraftMissing()
    {
        var (controller, _, _) = Create();
        var response = await controller.CommitAsync(Guid.NewGuid(), new StatementDraftCommitRequest(Guid.NewGuid(), ImportFormat.Csv), TestContext.Current.CancellationToken);
        Assert.IsType<NotFoundResult>(response);
    }

    /// <summary>
    /// Verifies that when a parent entry is split across multiple statement files that were uploaded together
    /// (an "upload group" — e.g. a multi-page PDF split into several drafts), the reported <c>SplitSum</c> and
    /// <c>Difference</c> are computed across all entries in the whole group, not just the one draft explicitly
    /// linked via <c>SetEntrySplitDraftAsync</c>.
    /// </summary>
    [Fact]
    public async Task GetEntryAsync_ShouldReturnSplitSumAcrossUploadGroup()
    {
        var (controller, db, user) = Create();
        // Parent draft (no upload group, no account required for this test)
        var parent = new FinanceManager.Domain.Statements.StatementDraft(user, "parent.pdf", null, null);
        db.StatementDrafts.Add(parent);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Intermediary contact for parent entry
        var intermediary = new Contact(user, "PayService", ContactType.Organization, null, null, isPaymentIntermediary: true);
        db.Contacts.Add(intermediary);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var parentEntry = parent.AddEntry(DateTime.Today, 300m, "Root", intermediary.Name, DateTime.Today, "EUR", null, false);
        parentEntry.MarkAccounted(intermediary.Id);
        db.Entry(parentEntry).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Child drafts in SAME upload group (group of split parts)
        var groupId = Guid.NewGuid();
        var child1 = new FinanceManager.Domain.Statements.StatementDraft(user, "c1.pdf", null, null); child1.SetUploadGroup(groupId); db.StatementDrafts.Add(child1);
        var child2 = new FinanceManager.Domain.Statements.StatementDraft(user, "c2.pdf", null, null); child2.SetUploadGroup(groupId); db.StatementDrafts.Add(child2);
        var child3 = new FinanceManager.Domain.Statements.StatementDraft(user, "c3.pdf", null, null); child3.SetUploadGroup(groupId); db.StatementDrafts.Add(child3);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Recipient contacts
        var cA = new Contact(user, "Alice", ContactType.Person, null, null);
        var cB = new Contact(user, "Bob", ContactType.Person, null, null);
        var cC = new Contact(user, "Carol", ContactType.Person, null, null);
        db.Contacts.AddRange(cA, cB, cC);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Entries in child drafts: 120 + 80 + 100 = 300
        var e1 = child1.AddEntry(DateTime.Today, 120m, "A", cA.Name, DateTime.Today, "EUR", null, false); e1.MarkAccounted(cA.Id); db.Entry(e1).State = EntityState.Added;
        var e2 = child2.AddEntry(DateTime.Today, 80m, "B", cB.Name, DateTime.Today, "EUR", null, false); e2.MarkAccounted(cB.Id); db.Entry(e2).State = EntityState.Added;
        var e3 = child3.AddEntry(DateTime.Today, 100m, "C", cC.Name, DateTime.Today, "EUR", null, false); e3.MarkAccounted(cC.Id); db.Entry(e3).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Link only ONE child draft (child2) via controller endpoint
        var linkResult = await controller.SetEntrySplitDraftAsync(parent.Id, parentEntry.Id, new StatementDraftSetSplitDraftRequest(child2.Id), CancellationToken.None);
        Assert.IsType<OkObjectResult>(linkResult);
        var okLink = (OkObjectResult)linkResult;
        var splitSumProp = okLink.Value!.GetType().GetProperty("SplitSum")!.GetValue(okLink.Value);
        var diffProp = okLink.Value!.GetType().GetProperty("Difference")!.GetValue(okLink.Value);
        Assert.Equal(300m, Convert.ToDecimal(splitSumProp));
        Assert.Equal(0m, Convert.ToDecimal(diffProp));

        // Now query entry again and verify SplitSum uses full upload group
        var getResult = await controller.GetEntryAsync(parent.Id, parentEntry.Id, CancellationToken.None);
        Assert.IsType<OkObjectResult>(getResult);
        var okGet = (OkObjectResult)getResult;
        var splitSumGet = okGet.Value!.GetType().GetProperty("SplitSum")!.GetValue(okGet.Value);
        var diffGet = okGet.Value!.GetType().GetProperty("Difference")!.GetValue(okGet.Value);
        Assert.Equal(300m, Convert.ToDecimal(splitSumGet));
        Assert.Equal(0m, Convert.ToDecimal(diffGet));
    }

    /// <summary>
    /// The entry-detail response marks entries whose containing draft is assigned as another entry's split,
    /// so the card can disable direct booking with an explanation.
    /// </summary>
    [Fact]
    public async Task GetEntryAsync_ShouldReturnIsSplitDraft_WhenContainingDraftIsAssignedAsSplit()
    {
        var (controller, db, user) = Create();
        var parent = new FinanceManager.Domain.Statements.StatementDraft(user, "parent.csv", null, null);
        var child = new FinanceManager.Domain.Statements.StatementDraft(user, "child.csv", null, null);
        db.StatementDrafts.AddRange(parent, child);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var parentEntry = parent.AddEntry(DateTime.Today, 30m, "Split Root", null, DateTime.Today, "EUR", null, false);
        var childEntry = child.AddEntry(DateTime.Today, 30m, "Child", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        db.Entry(childEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(child.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var actionResult = await controller.GetEntryAsync(child.Id, childEntry.Id, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var dto = Assert.IsType<StatementDraftEntryDetailDto>(ok.Value);
        Assert.True(dto.IsSplitDraft);
    }

    /// <summary>
    /// Verifies the conflict problem contract for in-progress draft booking requests.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldReturn409ProblemDetails_WithCodeRetryableAndTraceId_WhenBookingIsInProgress()
    {
        var (controller, db, user) = Create();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                TraceIdentifier = "trace-book-in-progress"
            }
        };

        var bank = new Contact(user, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bank);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var account = new Account(user, AccountType.Giro, "A", "DE00", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var draft = new FinanceManager.Domain.Statements.StatementDraft(user, "in-progress.csv", null, null);
        draft.SetDetectedAccount(account.Id);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        db.StatementDraftBookingGuards.Add(new StatementDraftBookingGuard(
            user,
            draft.Id,
            Guid.NewGuid(),
            DateTime.UtcNow,
            DateTime.UtcNow.AddMinutes(2)));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var actionResult = await controller.BookAsync(draft.Id, false, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("BOOKING_IN_PROGRESS", problem.Extensions["code"]);
        Assert.Equal(true, problem.Extensions["retryable"]);
        Assert.Equal("trace-book-in-progress", problem.Extensions["traceId"]);
    }

    /// <summary>
    /// Verifies the conflict problem contract for re-triggering an already booked entry.
    /// </summary>
    [Fact]
    public async Task BookEntryAsync_ShouldReturn409ProblemDetails_WithCodeRetryableAndTraceId_WhenEntryWasAlreadyBooked()
    {
        var (controller, db, user) = Create();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                TraceIdentifier = "trace-entry-already-booked"
            }
        };

        var bank = new Contact(user, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bank);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var account = new Account(user, AccountType.Giro, "A", "DE01", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var draft = new FinanceManager.Domain.Statements.StatementDraft(user, "entry-booking.csv", null, null);
        draft.SetDetectedAccount(account.Id);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var recipient = new Contact(user, "Recipient", ContactType.Organization, null, null, false);
        db.Contacts.Add(recipient);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var entryToBook = draft.AddEntry(DateTime.Today, 15m, "Entry A", recipient.Name, DateTime.Today, "EUR", null, false);
        var remainingEntry = draft.AddEntry(DateTime.Today, 5m, "Entry B", recipient.Name, DateTime.Today, "EUR", null, false);
        entryToBook.MarkAccounted(recipient.Id);
        remainingEntry.MarkAccounted(recipient.Id);
        db.Entry(entryToBook).State = EntityState.Added;
        db.Entry(remainingEntry).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var firstResult = await controller.BookEntryAsync(draft.Id, entryToBook.Id, false, CancellationToken.None);
        Assert.IsType<OkObjectResult>(firstResult);

        var secondResult = await controller.BookEntryAsync(draft.Id, entryToBook.Id, false, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(secondResult);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("BOOKING_ALREADY_PROCESSED", problem.Extensions["code"]);
        Assert.Equal(false, problem.Extensions["retryable"]);
        Assert.Equal("trace-entry-already-booked", problem.Extensions["traceId"]);
    }

    /// <summary>
    /// A direct booking attempt for a split child is an ordinary validation error with HTTP 400,
    /// not a concurrency-style 409 problem response.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldReturnBadRequest_WhenSplitChildIsBookedDirectly()
    {
        var (controller, db, user) = Create();

        var parentBank = new Contact(user, "Parent Bank", ContactType.Bank, null, null);
        var cardBank = new Contact(user, "Card Bank", ContactType.Bank, null, null);
        db.Contacts.AddRange(parentBank, cardBank);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var parentAccount = new Account(user, AccountType.Giro, "Giro", "DE00", parentBank.Id);
        var creditAccount = new Account(user, AccountType.CreditCard, "Card", "DE01", cardBank.Id);
        db.Accounts.AddRange(parentAccount, creditAccount);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var parent = new FinanceManager.Domain.Statements.StatementDraft(user, "parent.csv", null, null);
        parent.SetDetectedAccount(parentAccount.Id);
        var child = new FinanceManager.Domain.Statements.StatementDraft(user, "child.csv", null, null);
        child.SetDetectedAccount(creditAccount.Id);
        db.StatementDrafts.AddRange(parent, child);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var recipient = new Contact(user, "Recipient", ContactType.Person, null, null);
        db.Contacts.Add(recipient);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var parentEntry = parent.AddEntry(DateTime.Today, 30m, "Split Root", null, DateTime.Today, "EUR", null, false);
        var childEntry = child.AddEntry(DateTime.Today, 30m, "Child", recipient.Name, DateTime.Today, "EUR", null, false);
        childEntry.MarkAccounted(recipient.Id);
        db.Entry(parentEntry).State = EntityState.Added;
        db.Entry(childEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(child.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var actionResult = await controller.BookAsync(child.Id, false, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult);
        var booking = Assert.IsType<BookingResult>(badRequest.Value);
        Assert.Equal("BOOKING_SPLIT_CHILD_DIRECT", booking.ErrorCode);
        Assert.False(booking.Success);
        Assert.Contains(booking.Validation.Messages, m => m.Code == "BOOKING_SPLIT_CHILD_DIRECT" && m.Severity == "Error");
    }


    /// <summary>
    /// A missing upload file is rejected with the real culture-specific controller resource instead of the
    /// former untranslated fallback text.
    /// </summary>
    /// <param name="culture">The UI culture active during the upload.</param>
    /// <param name="expectedMessage">The expected localized error message for that culture.</param>
    [Theory]
    [InlineData("de-DE", "Eine nicht leere Kontoauszugsdatei ist erforderlich.")]
    [InlineData("en-US", "A non-empty statement file is required.")]
    public async Task UploadAsync_MissingFile_ReturnsLocalizedInvalidFileError(string culture, string expectedMessage)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try
        {
            var (controller, _, _) = Create();

            var action = await controller.UploadAsync(null, CancellationToken.None);

            var badRequest = Assert.IsType<BadRequestObjectResult>(action);
            var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
            Assert.Equal("Err_Invalid_File", error.code);
            Assert.Equal(expectedMessage, error.message);
            Assert.NotEqual("File required", error.message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    /// <summary>
    /// Verifies that submitting a mass-import batch with an empty file list is rejected with 400 and the
    /// <c>Err_Invalid_File</c> error code, before any orchestration is attempted.
    /// </summary>
    [Fact]
    public async Task ProcessMassImportAsync_ShouldReturnBadRequest_WhenRequestHasNoFiles()
    {
        var (controller, _, _) = Create();

        var action = await controller.ProcessMassImportAsync(new MassImportBatchRequestDto(), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(action);
        var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
        Assert.Equal("Err_Invalid_File", error.code);
    }

    /// <summary>
    /// Verifies that when the controller is constructed without an <see cref="IMassImportOrchestrator"/>
    /// (the feature's optional dependency is unresolved), a mass-import request fails with 500 instead of a
    /// null-reference exception, since this configuration gap should be diagnosable rather than crash opaquely.
    /// </summary>
    [Fact]
    public async Task ProcessMassImportAsync_ShouldReturnInternalServerError_WhenOrchestratorIsMissing()
    {
        var (controller, _, _) = Create();
        var request = new MassImportBatchRequestDto
        {
            Files = new[]
            {
                new MassImportFileUploadDto
                {
                    FileId = Guid.NewGuid(),
                    FileName = "prices.csv",
                    Content = [1, 2, 3]
                }
            }
        };

        var action = await controller.ProcessMassImportAsync(request, CancellationToken.None);

        var error = Assert.IsType<ObjectResult>(action);
        Assert.Equal(StatusCodes.Status500InternalServerError, error.StatusCode);
    }

    /// <summary>
    /// Verifies that a mass-import batch exceeding the configured file-count limit is rejected
    /// with 400 and the <c>Err_MassImport_TooManyFiles</c> error code.
    /// </summary>
    [Fact]
    public async Task ProcessMassImportAsync_ShouldReturnBadRequest_WhenTooManyFiles()
    {
        var options = new FinanceManager.Web.Infrastructure.MassImport.MassImportOptions { MaxFiles = 1 };
        var (controller, _, _) = Create(massImportOrchestrator: new Mock<IMassImportOrchestrator>().Object, massImportOptions: options);
        var request = new MassImportBatchRequestDto
        {
            Files = new[]
            {
                new MassImportFileUploadDto { FileId = Guid.NewGuid(), FileName = "a.csv", Content = [1] },
                new MassImportFileUploadDto { FileId = Guid.NewGuid(), FileName = "b.csv", Content = [2] }
            }
        };

        var action = await controller.ProcessMassImportAsync(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(action);
        var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
        Assert.Equal("Err_MassImport_TooManyFiles", error.code);
    }

    /// <summary>
    /// Verifies that a mass-import batch containing a file above the configured per-file size
    /// limit is rejected with 400 and the <c>Err_MassImport_FileTooLarge</c> error code.
    /// </summary>
    [Fact]
    public async Task ProcessMassImportAsync_ShouldReturnBadRequest_WhenFileTooLarge()
    {
        var options = new FinanceManager.Web.Infrastructure.MassImport.MassImportOptions { MaxBytesPerFile = 4 };
        var (controller, _, _) = Create(massImportOrchestrator: new Mock<IMassImportOrchestrator>().Object, massImportOptions: options);
        var request = new MassImportBatchRequestDto
        {
            Files = new[]
            {
                new MassImportFileUploadDto { FileId = Guid.NewGuid(), FileName = "a.csv", Content = [1, 2, 3, 4, 5] }
            }
        };

        var action = await controller.ProcessMassImportAsync(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(action);
        var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
        Assert.Equal("Err_MassImport_FileTooLarge", error.code);
    }

    /// <summary>
    /// Verifies that a mass-import batch whose summed content bytes exceed the configured total
    /// limit is rejected with 400 and the <c>Err_MassImport_BatchTooLarge</c> error code.
    /// </summary>
    [Fact]
    public async Task ProcessMassImportAsync_ShouldReturnBadRequest_WhenBatchTooLarge()
    {
        var options = new FinanceManager.Web.Infrastructure.MassImport.MassImportOptions { MaxTotalContentBytes = 8 };
        var (controller, _, _) = Create(massImportOrchestrator: new Mock<IMassImportOrchestrator>().Object, massImportOptions: options);
        var request = new MassImportBatchRequestDto
        {
            Files = new[]
            {
                new MassImportFileUploadDto { FileId = Guid.NewGuid(), FileName = "a.csv", Content = [1, 2, 3, 4, 5] },
                new MassImportFileUploadDto { FileId = Guid.NewGuid(), FileName = "b.csv", Content = [6, 7, 8, 9] }
            }
        };

        var action = await controller.ProcessMassImportAsync(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(action);
        var error = Assert.IsType<ApiErrorDto>(badRequest.Value);
        Assert.Equal("Err_MassImport_BatchTooLarge", error.code);
    }

    /// <summary>
    /// Verifies that a mass-import request is forwarded to the <see cref="IMassImportOrchestrator"/> together
    /// with the current user's id and the request's trace identifier, so the orchestrator's async processing
    /// can be correlated back to the originating request and user.
    /// </summary>
    [Fact]
    public async Task ProcessMassImportAsync_ShouldDelegateToOrchestrator_WithCurrentUserAndTraceId()
    {
        var expected = new MassImportBatchResultDto
        {
            BatchId = Guid.NewGuid(),
            DialogRequired = true,
            RequiresConfirmation = true,
            Files = []
        };
        var orchestrator = new Mock<IMassImportOrchestrator>();
        var request = new MassImportBatchRequestDto
        {
            DialogPolicy = MassImportDialogPolicy.AlwaysConfirm,
            Files = new[]
            {
                new MassImportFileUploadDto
                {
                    FileId = Guid.NewGuid(),
                    FileName = "prices.csv",
                    Content = "sep=;\nZeit;Test Security\n01.07.2026 00:00:00;10,00\n"u8.ToArray()
                }
            }
        };
        var (controller, _, userId) = Create(orchestrator.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                TraceIdentifier = "trace-mass-import"
            }
        };

        orchestrator
            .Setup(x => x.ProcessAsync(userId, request, "trace-mass-import", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var action = await controller.ProcessMassImportAsync(request, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action);
        Assert.Same(expected, ok.Value);
        orchestrator.Verify(
            x => x.ProcessAsync(userId, request, "trace-mass-import", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifies that exporting a draft as CSV returns a streaming file result whose download name follows the
    /// <c>StatementDraft_{Name}_{timestamp}.csv</c> pattern and whose streamed body contains the CSV header and
    /// the seeded entry values.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ShouldReturnCsvFile_WithEntries()
    {
        var (controller, db, user) = Create();
        var draft = new FinanceManager.Domain.Statements.StatementDraft(user, "export.csv", null, "My Export");
        draft.AddEntry(new DateTime(2026, 1, 5), -42.5m, "Alpha", "Shop A", new DateTime(2026, 1, 6), "EUR", null, false);
        draft.AddEntry(new DateTime(2026, 1, 10), 17m, "Beta", null, null, null, null, false);
        db.StatementDrafts.Add(draft);
        db.StatementDraftEntries.AddRange(draft.Entries);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await controller.ExportAsync(draft.Id, new StatementDraftExportRequest("csv"), TestContext.Current.CancellationToken);

        var csv = Assert.IsType<FinanceManager.Web.Infrastructure.StreamCallbackResult>(result);
        Assert.StartsWith("StatementDraft_My_Export_", csv.FileDownloadName);
        Assert.EndsWith(".csv", csv.FileDownloadName);

        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        await csv.ExecuteResultAsync(new ActionContext(http, new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()));
        http.Response.Body.Position = 0;
        var text = await new StreamReader(http.Response.Body, Encoding.UTF8).ReadToEndAsync(TestContext.Current.CancellationToken);

        Assert.Contains("EntryNumber;BookingDate;ValutaDate;Amount;Currency;Subject;RecipientName;Description", text);
        Assert.Contains("\"Alpha\"", text);
        Assert.Contains("\"Beta\"", text);
        Assert.Contains("-42.5", text);
    }

    /// <summary>
    /// Verifies that exporting a draft as XLSX returns a file result with the spreadsheet content type and an
    /// <c>.xlsx</c> download name.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ShouldReturnXlsxFile()
    {
        var (controller, db, user) = Create();
        var draft = new FinanceManager.Domain.Statements.StatementDraft(user, "export.csv", null, "Xlsx Draft");
        draft.AddEntry(new DateTime(2026, 1, 5), -10m, "Alpha", null, null, null, null, false);
        db.StatementDrafts.Add(draft);
        db.StatementDraftEntries.AddRange(draft.Entries);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await controller.ExportAsync(draft.Id, new StatementDraftExportRequest("xlsx"), TestContext.Current.CancellationToken);

        var file = Assert.IsType<FileStreamResult>(result);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
        Assert.StartsWith("StatementDraft_Xlsx_Draft_", file.FileDownloadName);
        Assert.EndsWith(".xlsx", file.FileDownloadName);
    }

    /// <summary>
    /// Verifies that the export endpoint returns 404 for a draft id that does not exist.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ShouldReturnNotFound_ForUnknownDraft()
    {
        var (controller, _, _) = Create();

        var unknown = await controller.ExportAsync(Guid.NewGuid(), new StatementDraftExportRequest("csv"), TestContext.Current.CancellationToken);
        Assert.IsType<NotFoundResult>(unknown);
    }

    /// <summary>
    /// Verifies that the export endpoint returns 404 for a draft owned by a different user, keeping drafts
    /// invisible across user boundaries.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ShouldReturnNotFound_ForForeignDraft()
    {
        var (controller, db, _) = Create();

        var other = new FinanceManager.Domain.Users.User("other", "hash", true);
        db.Users.Add(other);
        var foreignDraft = new FinanceManager.Domain.Statements.StatementDraft(other.Id, "foreign.csv", null, null);
        foreignDraft.AddEntry(new DateTime(2026, 1, 5), -10m, "Alpha", null, null, null, null, false);
        db.StatementDrafts.Add(foreignDraft);
        db.StatementDraftEntries.AddRange(foreignDraft.Entries);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var foreign = await controller.ExportAsync(foreignDraft.Id, new StatementDraftExportRequest("csv"), TestContext.Current.CancellationToken);
        Assert.IsType<NotFoundResult>(foreign);
    }

    /// <summary>
    /// Verifies that an unsupported <c>format</c> query value is rejected with a 400 problem response instead
    /// of silently falling back to a default format.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ShouldReturnBadRequest_ForInvalidFormat()
    {
        var (controller, db, user) = Create();
        var draft = new FinanceManager.Domain.Statements.StatementDraft(user, "export.csv", null, null);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await controller.ExportAsync(draft.Id, new StatementDraftExportRequest("bogus"), TestContext.Current.CancellationToken);

        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
    }
}
