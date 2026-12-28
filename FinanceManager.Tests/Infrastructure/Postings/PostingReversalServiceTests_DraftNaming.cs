using FinanceManager.Application.Aggregates;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Postings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.InMemory.Infrastructure.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Focused tests for the user-visible name and description of the statement draft created by a posting reversal.
/// </summary>
public sealed class PostingReversalServiceTests_DraftNaming
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    private static PostingReversalService CreateService(AppDbContext context)
        => new(context, Mock.Of<IPostingAggregateService>(), NullLogger<PostingReversalService>.Instance);

    private static Account CreateAccount()
        => new(OwnerId, AccountType.Giro, "Test Account", null, Guid.NewGuid());

    private static Posting CreateBankPosting(Guid accountId, string? subject, string? recipientName)
    {
        var posting = new Posting(
            sourceId: Guid.NewGuid(),
            kind: PostingKind.Bank,
            accountId: accountId,
            contactId: null,
            savingsPlanId: null,
            securityId: null,
            bookingDate: new DateTime(2025, 1, 15),
            amount: 100m,
            subject: subject,
            recipientName: recipientName,
            description: null,
            securitySubType: null);
        posting.SetGroup(Guid.NewGuid());
        return posting;
    }

    private static async Task<FinanceManager.Domain.Statements.StatementDraft> ReverseAndLoadDraftAsync(
        AppDbContext context,
        Posting posting)
    {
        var service = CreateService(context);
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);
        return await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstAsync(d => d.Id == result.StatementDraftId, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The reversal draft uses the booking date and subject as a readable display name instead of the posting id.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldUseSubjectInReversalDraftName_WhenOriginalPostingHasSubject()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount();
        context.Accounts.Add(account);
        var posting = CreateBankPosting(account.Id, "Gehalt Januar", "Arbeitgeber GmbH");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var draft = await ReverseAndLoadDraftAsync(context, posting);

        // Assert
        Assert.Equal("Storno 2025-01-15 - Gehalt Januar", draft.OriginalFileName);
        Assert.Equal("Stornierung vom 2025-01-15: Gehalt Januar", draft.Description);
        Assert.DoesNotContain(posting.Id.ToString(), draft.OriginalFileName, StringComparison.Ordinal);
        Assert.DoesNotContain(posting.Id.ToString(), draft.Description, StringComparison.Ordinal);
    }

    /// <summary>
    /// The recipient is the readable fallback when the original posting has no subject.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldUseRecipientInReversalDraftName_WhenSubjectIsMissing()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount();
        context.Accounts.Add(account);
        var posting = CreateBankPosting(account.Id, null, "Empfänger GmbH");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var draft = await ReverseAndLoadDraftAsync(context, posting);

        // Assert
        Assert.Equal("Storno 2025-01-15 - Empfänger GmbH", draft.OriginalFileName);
        Assert.Equal("Stornierung vom 2025-01-15: Empfänger GmbH", draft.Description);
    }

    /// <summary>
    /// A posting without subject or recipient still receives a dated, understandable reversal draft name without a GUID.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldUseGenericDatedReversalDraftName_WhenNoBusinessTextExists()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount();
        context.Accounts.Add(account);
        var posting = CreateBankPosting(account.Id, null, null);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var draft = await ReverseAndLoadDraftAsync(context, posting);

        // Assert
        Assert.Equal("Storno vom 2025-01-15", draft.OriginalFileName);
        Assert.Equal("Stornierung der Buchung vom 2025-01-15", draft.Description);
        Assert.DoesNotContain(posting.Id.ToString(), draft.OriginalFileName, StringComparison.Ordinal);
        Assert.DoesNotContain(posting.Id.ToString(), draft.Description, StringComparison.Ordinal);
    }

    /// <summary>
    /// Very long business text is truncated to the persistent file-name limit instead of breaking draft creation.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldTruncateReversalDraftName_WhenBusinessTextExceedsFileNameLimit()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount();
        context.Accounts.Add(account);
        var posting = CreateBankPosting(account.Id, new string('x', 400), null);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var draft = await ReverseAndLoadDraftAsync(context, posting);

        // Assert
        Assert.Equal(255, draft.OriginalFileName.Length);
        Assert.StartsWith("Storno 2025-01-15 - ", draft.OriginalFileName, StringComparison.Ordinal);
    }
}
