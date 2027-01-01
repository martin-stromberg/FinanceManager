using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Seeds the security-posting shapes needed by the Issue #740 (reversal semantics in the security
/// analysis chain) E2E tests directly into the SQLite database backing the running E2E server: the
/// production-shaped reversal-capable group (extracted from <c>PostingReversalPlaywrightTests</c>, now
/// with a selectable booking date, an optional price and the security id in its result), plus a faulty
/// buy/reversal/rebooking correction chain, a dividend-with-tax group (optionally reversed), a sell, a
/// defective (unlinked) reversal pair and a preliminary buy awaiting replacement by a real statement.
/// </summary>
public sealed class SecurityReversalSeedHelper
{
    /// <summary>Default booking date used by <see cref="SeedSecurityReversalGroupAsync"/>, matching the value <c>PostingReversalPlaywrightTests</c> used before extraction.</summary>
    /// <value>May 1st, 2025.</value>
    public static readonly DateTime DefaultBookingDate = new(2025, 5, 1);

    private readonly string _databasePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityReversalSeedHelper"/> class.
    /// </summary>
    /// <param name="databasePath">Path to the SQLite database file used by the E2E test server.</param>
    public SecurityReversalSeedHelper(string databasePath)
    {
        _databasePath = databasePath;
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_databasePath}")
            .Options;
        return new AppDbContext(options);
    }

    /// <summary>
    /// Generates a syntactically plausible German IBAN-like string that is unique per call.
    /// </summary>
    /// <remarks>
    /// This intentionally duplicates <c>FinanceManager.Tests.Integration.Infrastructure.IbanTestHelper.NewUniqueIban()</c>.
    /// That helper lives in <c>FinanceManager.Tests.Integration</c>; referencing it from here would make
    /// <c>FinanceManager.Tests.E2E</c> depend on the whole Integration test project for a single one-line
    /// IBAN generator, which is disproportionate (KISS/YAGNI). This is a deliberate, documented exception,
    /// not an oversight.
    /// </remarks>
    /// <returns>The generated IBAN-like string.</returns>
    private static string NewUniqueIban()
    {
        var digits = Math.Abs(Guid.NewGuid().GetHashCode()).ToString("D18").Substring(0, 18);
        return $"DE50{digits}";
    }

    /// <summary>
    /// Seeds a production-shaped security booking group for the user directly into the SQLite database:
    /// owner-carrying security, bank posting with account plus security/fee/tax postings with
    /// <c>accountId: null</c> in one shared group with signed amounts - the same shape
    /// <c>PostingReversalPlaywrightTests</c> seeded privately before this helper existed.
    /// </summary>
    /// <param name="ownerUserId">The user that owns the seeded contacts, accounts, securities and postings.</param>
    /// <returns>The IDs of the security posting, the shared posting group, the account of the bank posting and the security.</returns>
    public async Task<(Guid securityPostingId, Guid groupId, Guid accountId, Guid securityId)> SeedSecurityReversalGroupAsync(
        Guid ownerUserId)
    {
        var date = DefaultBookingDate;
        await using var db = CreateDbContext();

        var bankContact = new Contact(ownerUserId, $"E2E Bank {Guid.NewGuid():N}", ContactType.Bank, null);
        db.Contacts.Add(bankContact);
        var account = new Account(ownerUserId, AccountType.Giro, "E2E Reversal Account", null, bankContact.Id);
        db.Accounts.Add(account);
        var security = new Security(ownerUserId, "E2E Test ETF", $"DE{Guid.NewGuid():N}".Substring(0, 12), null, null, "EUR", null);
        db.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            date, -1050m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            date, -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        securityPosting.SetGroup(groupId);
        var feePosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            date, -30m, "Ordergebühr", null, null, SecurityPostingSubType.Fee);
        feePosting.SetGroup(groupId);
        var taxPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            date, -20m, "Kapitalertragsteuer", null, null, SecurityPostingSubType.Tax);
        taxPosting.SetGroup(groupId);
        db.Postings.AddRange(bankPosting, securityPosting, feePosting, taxPosting);

        account.AdjustBalance(bankPosting.Amount);
        var aggregateService = new PostingAggregateService(db);
        await aggregateService.UpsertForPostingAsync(bankPosting, CancellationToken.None);
        await aggregateService.UpsertForPostingAsync(securityPosting, CancellationToken.None);
        await aggregateService.UpsertForPostingAsync(feePosting, CancellationToken.None);
        await aggregateService.UpsertForPostingAsync(taxPosting, CancellationToken.None);

        await db.SaveChangesAsync();

        return (securityPosting.Id, groupId, account.Id, security.Id);
    }

    /// <summary>
    /// Seeds a faulty buy, its linked reversal and a corrected rebooking (all for a fresh security): the
    /// equivalence case of Issue #740 - after resolution, only the rebooking must remain active.
    /// </summary>
    /// <param name="ownerUserId">The user that owns the seeded security and postings.</param>
    /// <param name="bookingDate">Booking date shared by the faulty buy, its reversal and the rebooking (the reversal rule does not use the date as a pairing criterion).</param>
    /// <param name="quantity">Quantity of the faulty buy and the rebooking.</param>
    /// <param name="amount">Signed amount (negative for a buy) of the rebooking.</param>
    /// <param name="faultyAmount">Signed amount (negative for a buy) of the faulty buy and its reversal; defaults to <paramref name="amount"/> when omitted, letting callers seed a faulty buy at a different (wrong) price than the rebooking.</param>
    /// <returns>The ID of the seeded security.</returns>
    public async Task<Guid> SeedCorrectionChainAsync(Guid ownerUserId, DateTime bookingDate, decimal quantity = 10m, decimal amount = -1000m, decimal? faultyAmount = null)
    {
        var effectiveFaultyAmount = faultyAmount ?? amount;
        await using var db = CreateDbContext();
        var security = new Security(ownerUserId, "E2E Correction ETF", $"DE{Guid.NewGuid():N}".Substring(0, 12), null, null, "EUR", null);
        db.Securities.Add(security);

        var faultyBuy = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            bookingDate, effectiveFaultyAmount, "Fehlkauf", null, null, SecurityPostingSubType.Buy, quantity);
        faultyBuy.SetGroup(Guid.NewGuid());

        var reversal = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            bookingDate, -effectiveFaultyAmount, null, null, null, SecurityPostingSubType.Buy, -quantity);
        reversal.SetGroup(Guid.NewGuid());
        faultyBuy.SetReversedBy(reversal, ownerUserId);
        reversal.SetReversalFor(faultyBuy);

        var rebooking = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            bookingDate, amount, "Neubuchung", null, null, SecurityPostingSubType.Buy, quantity);
        rebooking.SetGroup(Guid.NewGuid());

        db.Postings.AddRange(faultyBuy, reversal, rebooking);
        await db.SaveChangesAsync();

        return security.Id;
    }

    /// <summary>
    /// Seeds a dividend-with-tax group for a security (creating one when <paramref name="securityId"/> is
    /// <c>null</c>), optionally reversed through linked pairs for both the dividend and the tax
    /// individually - mirroring <c>PostingReversalService</c>, which reverses every posting of a group on
    /// its own - so a fully reversed group is eliminated cleanly instead of surfacing as a
    /// <c>GroupPartiallyReversed</c> inconsistency.
    /// </summary>
    /// <param name="ownerUserId">The user that owns the seeded postings (and the security, if newly created).</param>
    /// <param name="bookingDate">Booking date of the dividend and tax postings.</param>
    /// <param name="securityId">Existing security id to attach the group to, or <c>null</c> to create a fresh security.</param>
    /// <param name="dividendAmount">Positive gross dividend amount.</param>
    /// <param name="taxAmount">Positive tax magnitude deducted from the dividend.</param>
    /// <param name="reversed">Whether the dividend and tax postings are immediately reversed through linked pairs.</param>
    /// <returns>The ID of the security the group was attached to.</returns>
    public async Task<Guid> SeedDividendWithTaxAsync(
        Guid ownerUserId, DateTime bookingDate, Guid? securityId = null, decimal dividendAmount = 100m, decimal taxAmount = 25m, bool reversed = false)
    {
        await using var db = CreateDbContext();

        Guid effectiveSecurityId;
        if (securityId.HasValue)
        {
            effectiveSecurityId = securityId.Value;
        }
        else
        {
            var security = new Security(ownerUserId, "E2E Dividend ETF", $"DE{Guid.NewGuid():N}".Substring(0, 12), null, null, "EUR", null);
            db.Securities.Add(security);
            effectiveSecurityId = security.Id;
        }

        var groupId = Guid.NewGuid();
        var dividend = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, effectiveSecurityId,
            bookingDate, dividendAmount, "Dividende", null, null, SecurityPostingSubType.Dividend);
        dividend.SetGroup(groupId);
        var tax = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, effectiveSecurityId,
            bookingDate, -taxAmount, "Kapitalertragsteuer", null, null, SecurityPostingSubType.Tax);
        tax.SetGroup(groupId);
        db.Postings.AddRange(dividend, tax);

        if (reversed)
        {
            var sharedReversalGroupId = Guid.NewGuid();

            var dividendReversal = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, effectiveSecurityId,
                bookingDate, -dividendAmount, null, null, null, SecurityPostingSubType.Dividend);
            dividendReversal.SetGroup(sharedReversalGroupId);
            dividend.SetReversedBy(dividendReversal, ownerUserId);
            dividendReversal.SetReversalFor(dividend);

            var taxReversal = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, effectiveSecurityId,
                bookingDate, taxAmount, null, null, null, SecurityPostingSubType.Tax);
            taxReversal.SetGroup(sharedReversalGroupId);
            tax.SetReversedBy(taxReversal, ownerUserId);
            taxReversal.SetReversalFor(tax);

            db.Postings.AddRange(dividendReversal, taxReversal);
        }

        await db.SaveChangesAsync();
        return effectiveSecurityId;
    }

    /// <summary>
    /// Seeds a plain sell posting for an existing security, e.g. following a correction chain seeded by
    /// <see cref="SeedCorrectionChainAsync"/>.
    /// </summary>
    /// <param name="securityId">Identifier of the existing security being sold.</param>
    /// <param name="bookingDate">Booking date of the sell.</param>
    /// <param name="quantity">Positive quantity magnitude sold (stored as a negative sell quantity).</param>
    /// <param name="amount">Positive sale proceeds.</param>
    public async Task SeedSellAsync(Guid securityId, DateTime bookingDate, decimal quantity = 5m, decimal amount = 550m)
    {
        await using var db = CreateDbContext();
        var sell = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            bookingDate, amount, "Verkauf", null, null, SecurityPostingSubType.Sell, -quantity);
        sell.SetGroup(Guid.NewGuid());
        db.Postings.Add(sell);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Seeds a defective, fully unlinked reversal pair for a fresh security (a buy and a negative-quantity
    /// buy with no reference to each other at all) - an opposite-amount pair without any reversal link:
    /// the pair cannot be cleanly matched, so no position remains and both postings surface as a reported
    /// inconsistency instead of a silent elimination.
    /// </summary>
    /// <param name="ownerUserId">The user that owns the seeded security and postings.</param>
    /// <param name="bookingDate">Booking date shared by both postings.</param>
    /// <param name="quantity">Quantity magnitude of the buy and its unlinked counter-posting.</param>
    /// <param name="amount">Signed amount (negative) of the buy; the unlinked counter-posting gets the exact negation.</param>
    /// <returns>The ID of the seeded security.</returns>
    public async Task<Guid> SeedDefectivePairAsync(Guid ownerUserId, DateTime bookingDate, decimal quantity = 60m, decimal amount = -600m)
    {
        await using var db = CreateDbContext();
        var security = new Security(ownerUserId, "E2E Defective ETF", $"DE{Guid.NewGuid():N}".Substring(0, 12), null, null, "EUR", null);
        db.Securities.Add(security);

        var buy = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            bookingDate, amount, "Kauf", null, null, SecurityPostingSubType.Buy, quantity);
        buy.SetGroup(Guid.NewGuid());

        var unlinkedReversal = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            bookingDate, -amount, null, null, null, SecurityPostingSubType.Buy, -quantity);
        unlinkedReversal.SetGroup(Guid.NewGuid());

        db.Postings.AddRange(buy, unlinkedReversal);
        await db.SaveChangesAsync();

        return security.Id;
    }

    /// <summary>
    /// Seeds a preliminary buy (bank posting plus security buy, both <c>IsPreliminary = true</c>) on a
    /// fresh account with a real IBAN, so a real bank statement can later be booked for the same account
    /// through the actual upload/booking HTTP path and trigger <c>ReversePreliminaryPostingsAsync</c>.
    /// </summary>
    /// <param name="ownerUserId">The user that owns the seeded account, security and postings.</param>
    /// <param name="bookingDate">Booking date of the preliminary buy.</param>
    /// <param name="quantity">Quantity of the preliminary buy.</param>
    /// <param name="amount">Signed amount (negative) of the preliminary buy, shared by the bank and security posting.</param>
    /// <returns>The account id, security id, account IBAN and bank contact id, needed to book the real replacement statement.</returns>
    public async Task<(Guid accountId, Guid securityId, string iban, Guid bankContactId)> SeedPreliminaryBuyAsync(
        Guid ownerUserId, DateTime bookingDate, decimal quantity = 5m, decimal amount = -500m)
    {
        await using var db = CreateDbContext();
        var iban = NewUniqueIban();

        var bankContact = new Contact(ownerUserId, $"E2E Preliminary Bank {Guid.NewGuid():N}", ContactType.Bank, null);
        db.Contacts.Add(bankContact);
        var account = new Account(ownerUserId, AccountType.Giro, "E2E Preliminary Account", iban, bankContact.Id);
        db.Accounts.Add(account);
        var security = new Security(ownerUserId, "E2E Preliminary ETF", $"DE{Guid.NewGuid():N}".Substring(0, 12), null, null, "EUR", null);
        db.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            bookingDate, amount, "Preliminary ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId).SetIsPreliminary(true);
        var buyPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            bookingDate, amount, "Preliminary ETF Kauf", null, null, SecurityPostingSubType.Buy, quantity);
        buyPosting.SetGroup(groupId).SetIsPreliminary(true);
        db.Postings.AddRange(bankPosting, buyPosting);

        account.AdjustBalance(bankPosting.Amount);
        var aggregateService = new PostingAggregateService(db);
        await aggregateService.UpsertForPostingAsync(bankPosting, CancellationToken.None);
        await aggregateService.UpsertForPostingAsync(buyPosting, CancellationToken.None);

        await db.SaveChangesAsync();

        return (account.Id, security.Id, iban, bankContact.Id);
    }
}
