using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Statements;

/// <summary>Exercises the server-side assignment candidate query against SQLite.</summary>
public sealed class StatementDraftAssignmentTests
{
    /// <summary>Filters accounts, owners and already linked drafts, preserving all results beyond old limits.</summary>
    [Fact]
    public async Task GetAssignmentCandidatesAsync_ShouldReturnEligibleDrafts_WhenAccountsDiffer()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        var owner = new User("owner", "hash", true);
        var other = new User("other", "hash", true);
        db.Users.AddRange(owner, other);
        var bank = new Contact(owner.Id, "Bank", ContactType.Bank, null, null);
        var otherBank = new Contact(other.Id, "Other bank", ContactType.Bank, null, null);
        db.Contacts.AddRange(bank, otherBank);
        var accounts = new[]
        {
            new Account(owner.Id, AccountType.CreditCard, "Card", null, bank.Id),
            new Account(owner.Id, AccountType.Giro, "Giro", null, bank.Id),
            new Account(owner.Id, AccountType.Savings, "Savings", null, bank.Id),
            new Account(other.Id, AccountType.CreditCard, "Foreign", null, otherBank.Id)
        };
        db.Accounts.AddRange(accounts);
        var parent = new StatementDraft(owner.Id, "parent", null, null);
        var card = new StatementDraft(owner.Id, "card", null, null);
        card.SetDetectedAccount(accounts[0].Id);
        var giro = new StatementDraft(owner.Id, "giro", null, null);
        giro.SetDetectedAccount(accounts[1].Id);
        var savings = new StatementDraft(owner.Id, "savings", null, null);
        savings.SetDetectedAccount(accounts[2].Id);
        var foreignAccount = new StatementDraft(owner.Id, "foreign-account", null, null);
        foreignAccount.SetDetectedAccount(accounts[3].Id);
        var booked = new StatementDraft(owner.Id, "booked", null, null);
        booked.MarkCommitted();
        var foreign = new StatementDraft(other.Id, "foreign", null, null);
        db.StatementDrafts.AddRange(parent, card, giro, savings, foreignAccount, booked, foreign);
        var free = Enumerable.Range(0, 205).Select(i => new StatementDraft(owner.Id, $"free-{i:D3}", null, null)).ToArray();
        db.StatementDrafts.AddRange(free);
        parent.AddEntry(DateTime.Today, 1m, "linked", null, null, "EUR", null, false).AssignSplitDraft(card.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = new StatementDraftService(db, new PostingAggregateService(db), Mock.Of<IAccountService>(), Mock.Of<IStatementFileFactory>(), null, NullLogger<StatementDraftService>.Instance, null);

        var candidates = await sut.GetAssignmentCandidatesAsync(parent.Id, owner.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(candidates);
        Assert.Equal(205, candidates.Count);
        // The linked card draft must no longer appear as a candidate; unlinked drafts still do.
        Assert.DoesNotContain(candidates, d => d.DraftId == card.Id);
        Assert.All(free, draft => Assert.Contains(candidates, d => d.DraftId == draft.Id));
        Assert.DoesNotContain(candidates, d => new[] { parent.Id, giro.Id, savings.Id, foreignAccount.Id, booked.Id, foreign.Id }.Contains(d.DraftId));
        Assert.Null(await sut.GetAssignmentCandidatesAsync(foreign.Id, owner.Id, TestContext.Current.CancellationToken));
        Assert.Null(await sut.GetAssignmentCandidatesAsync(Guid.NewGuid(), owner.Id, TestContext.Current.CancellationToken));
    }
    /// <summary>Historical references are checked before contact-dependent validation, including indirect members.</summary>
    /// <param name="shape">The reference shape of the historical assignment graph.</param>
    /// <param name="type">The account type assigned to the associated child draft.</param>
    [Theory]
    [InlineData("direct", AccountType.Giro)]
    [InlineData("nested", AccountType.Savings)]
    [InlineData("nested-valid", AccountType.CreditCard)]
    [InlineData("nested-accountless", AccountType.CreditCard)]
    [InlineData("group-valid", AccountType.CreditCard)]
    [InlineData("group-accountless", AccountType.CreditCard)]
    [InlineData("group", AccountType.Giro)]
    [InlineData("foreign", AccountType.CreditCard)]
    [InlineData("cycle", AccountType.CreditCard)]
    [InlineData("valid", AccountType.CreditCard)]
    [InlineData("accountless", AccountType.Giro)]
    public async Task ValidateAndBook_ShouldEnforceHistoricalAccountRule_WhenReferencesExist(string shape, AccountType type)
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        var owner = new User("owner", "hash", true);
        var other = new User("other", "hash", true);
        db.Users.AddRange(owner, other);
        var bank = new Contact(owner.Id, "Bank", ContactType.Bank, null, null);
        var normal = new Contact(owner.Id, "Merchant", ContactType.Organization, null, null);
        db.Contacts.AddRange(bank, normal, new Contact(owner.Id, "Self", ContactType.Self, null, null));
        var parentAccount = new Account(owner.Id, AccountType.Giro, "Parent", null, bank.Id);
        var childAccount = new Account(shape == "foreign" ? other.Id : owner.Id, type, "Child", null, bank.Id);
        db.Accounts.AddRange(parentAccount, childAccount);
        var parent = new StatementDraft(owner.Id, "parent", null, null);
        parent.SetDetectedAccount(parentAccount.Id);
        var child = new StatementDraft(owner.Id, "child", null, null);
        var target = child;
        db.StatementDrafts.AddRange(parent, child);
        var line = parent.AddEntry(DateTime.Today, 10m, "settlement", null, null, "EUR", null, false);
        line.MarkAccounted(normal.Id);
        line.AssignSplitDraft(child.Id);
        if (shape.StartsWith("nested", StringComparison.Ordinal) || shape.StartsWith("group", StringComparison.Ordinal))
        {
            target = new StatementDraft(owner.Id, "indirect", null, null);
            db.StatementDrafts.Add(target);
            if (shape.StartsWith("group", StringComparison.Ordinal))
            {
                var group = Guid.NewGuid();
                child.SetUploadGroup(group);
                target.SetUploadGroup(group);
            }
            else
            {
                var nested = child.AddEntry(DateTime.Today, 10m, "nested", null, null, "EUR", null, false);
                nested.MarkAccounted(normal.Id);
                nested.AssignSplitDraft(target.Id);
            }
        }
        if (!shape.Contains("accountless", StringComparison.Ordinal)) { target.SetDetectedAccount(childAccount.Id); }
        var leaf = target.AddEntry(DateTime.Today, 10m, "purchase", null, null, "EUR", null, false);
        leaf.MarkAccounted(normal.Id);
        if (shape == "cycle") { leaf.AssignSplitDraft(parent.Id); }
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = new StatementDraftService(db, new PostingAggregateService(db), Mock.Of<IAccountService>(), Mock.Of<IStatementFileFactory>(), null, NullLogger<StatementDraftService>.Instance, null);

        var validation = await sut.ValidateAsync(parent.Id, null, owner.Id, TestContext.Current.CancellationToken);

        if (shape.Contains("valid", StringComparison.Ordinal) || shape.Contains("accountless", StringComparison.Ordinal))
        {
            Assert.DoesNotContain(validation.Messages, m => m.Code == "SPLIT_DRAFT_HAS_ACCOUNT");
            Assert.True(validation.IsValid);
            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.SetAccountAsync(child.Id, owner.Id, parentAccount.Id, TestContext.Current.CancellationToken));
            var success = await sut.BookAsync(parent.Id, null, owner.Id, true, TestContext.Current.CancellationToken);
            Assert.True(success.Success);
            return;
        }
        Assert.Contains(validation.Messages, m => m.Code == (shape == "cycle" ? "SPLIT_CYCLE_DETECTED" : "SPLIT_DRAFT_HAS_ACCOUNT") && m.Severity == "Error");
        foreach (var forceWarnings in new[] { false, true })
        {
            var booked = await sut.BookAsync(parent.Id, null, owner.Id, forceWarnings, TestContext.Current.CancellationToken);
            Assert.False(booked.Success);
        }
        Assert.Empty(await db.Postings.ToListAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Checks each amount when historical entries share the same child.</summary>
    [Fact]
    public async Task ValidateAndBook_ShouldRejectSecondAmount_WhenHistoricalEntriesShareChild()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        // Model legacy restored data predating the unique split-reference index.
        await db.Database.ExecuteSqlRawAsync("DROP INDEX IX_StatementDraftEntries_SplitDraftId", TestContext.Current.CancellationToken);
        var owner = new User("owner", "hash", true);
        db.Users.Add(owner);
        var bank = new Contact(owner.Id, "Bank", ContactType.Bank, null, null);
        var intermediary = new Contact(owner.Id, "Settlement", ContactType.Organization, null, null, true);
        var merchant = new Contact(owner.Id, "Merchant", ContactType.Organization, null, null);
        db.Contacts.AddRange(bank, intermediary, merchant, new Contact(owner.Id, "Self", ContactType.Self, null, null));
        var account = new Account(owner.Id, AccountType.Giro, "Parent", null, bank.Id);
        db.Accounts.Add(account);
        var parent = new StatementDraft(owner.Id, "parent", null, null);
        parent.SetDetectedAccount(account.Id);
        var child = new StatementDraft(owner.Id, "child", null, null);
        db.StatementDrafts.AddRange(parent, child);
        foreach (var amount in new[] { 10m, 20m })
        {
            var entry = parent.AddEntry(DateTime.Today, amount, "settlement", null, null, "EUR", null, false);
            entry.MarkAccounted(intermediary.Id);
            entry.AssignSplitDraft(child.Id);
        }
        child.AddEntry(DateTime.Today, 10m, "purchase", null, null, "EUR", null, false).MarkAccounted(merchant.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sut = new StatementDraftService(db, new PostingAggregateService(db), Mock.Of<IAccountService>(), Mock.Of<IStatementFileFactory>(), null, NullLogger<StatementDraftService>.Instance, null);

        var validation = await sut.ValidateAsync(parent.Id, null, owner.Id, TestContext.Current.CancellationToken);

        Assert.Contains(validation.Messages, m => m.Code == "SPLIT_AMOUNT_MISMATCH" && m.Severity == "Error");
        foreach (var forceWarnings in new[] { false, true })
        {
            Assert.False((await sut.BookAsync(parent.Id, null, owner.Id, forceWarnings, TestContext.Current.CancellationToken)).Success);
        }
        Assert.Empty(await db.Postings.ToListAsync(TestContext.Current.CancellationToken));
    }
}
