using FinanceManager.Application.Aggregates;
using FinanceManager.Domain.Postings;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Aggregates;

/// <summary>
/// Service responsible for maintaining posting aggregates (pre-computed sums) used by reporting and KPI features.
/// Provides methods to upsert aggregates incrementally for a single posting and to rebuild all aggregates for a user.
/// </summary>
public sealed class PostingAggregateService : IPostingAggregateService
{
    private readonly AppDbContext _db;
    private readonly FinanceManager.Application.Accounts.IAccountReconciliationBaselineService _baselineService;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostingAggregateService"/> class.
    /// </summary>
    /// <param name="db">The application's <see cref="AppDbContext"/> used to persist aggregate rows.</param>
    /// <param name="baselineService">Optional baseline capture service. Productively the registered
    /// context-factory variant is injected; its capture runs on own short-lived connections before any
    /// write of the rebuild, so no self-blocking is possible. Only when no instance is injected (direct
    /// construction outside dependency injection) a shared-context capture service over the same context
    /// is created, so no unprotected rebuild path exists; that variant additionally tolerates joining an
    /// already open caller transaction, which a second connection could not do.</param>
    public PostingAggregateService(AppDbContext db, FinanceManager.Application.Accounts.IAccountReconciliationBaselineService? baselineService = null)
    {
        _db = db;
        _baselineService = baselineService ?? new FinanceManager.Infrastructure.Accounts.AccountReconciliationBaselineService(db, Microsoft.Extensions.Logging.Abstractions.NullLogger<FinanceManager.Infrastructure.Accounts.AccountReconciliationBaselineService>.Instance);
    }

    /// <summary>
    /// Determines the start date of the requested aggregate period that contains the provided date.
    /// </summary>
    /// <param name="date">The date for which the period start should be computed.</param>
    /// <param name="p">The aggregate period (Month/Quarter/HalfYear/Year).</param>
    /// <returns>The date representing the start of the period (time component set to midnight).</returns>
    internal static DateTime GetPeriodStart(DateTime date, AggregatePeriod p)
    {
        var d = date.Date;
        return p switch
        {
            AggregatePeriod.Month => new DateTime(d.Year, d.Month, 1),
            AggregatePeriod.Quarter => new DateTime(d.Year, ((d.Month - 1) / 3) * 3 + 1, 1),
            AggregatePeriod.HalfYear => new DateTime(d.Year, (d.Month <= 6 ? 1 : 7), 1),
            AggregatePeriod.Year => new DateTime(d.Year, 1, 1),
            _ => new DateTime(d.Year, d.Month, 1)
        };
    }

    /// <summary>
    /// Upserts (creates or updates) aggregate rows that are affected by the provided posting.
    /// The method updates aggregates for multiple periods (month, quarter, half-year, year) and for both booking and valuta dates.
    /// </summary>
    /// <param name="posting">The posting for which aggregates should be adjusted. Postings with <c>Amount == 0</c> are ignored.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the aggregates have been adjusted in memory. Changes are not automatically saved outside the calling transaction; callers are responsible for SaveChanges if needed.</returns>
    public Task UpsertForPostingAsync(Posting posting, CancellationToken ct)
    {
        return ApplyAmountDeltaAsync(posting, posting.Amount, ct);
    }

    /// <summary>
    /// Applies a positive or negative amount delta of an already existing posting to all relevant period
    /// aggregates (month, quarter, half-year, year) for both the booking and the effective valuta date.
    /// A zero delta is a no-op. Negative deltas reduce existing aggregates or create negative aggregate rows.
    /// The valuta fallback for <see cref="DateTime.MinValue"/> follows the established upsert semantics.
    /// This method does not call SaveChanges; the surrounding unit of work stays in charge of persistence.
    /// </summary>
    /// <param name="posting">The existing posting whose aggregates should be adjusted.</param>
    /// <param name="amountDelta">Signed amount delta to add to the aggregates (negative values reduce them).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the aggregates have been adjusted in memory.</returns>
    public async Task ApplyAmountDeltaAsync(Posting posting, decimal amountDelta, CancellationToken ct)
    {
        if (amountDelta == 0m) { return; }
        if (posting.ValutaDate == DateTime.MinValue)
            posting.SetValutaDate(posting.BookingDate);
        var periods = new[] { AggregatePeriod.Month, AggregatePeriod.Quarter, AggregatePeriod.HalfYear, AggregatePeriod.Year };
        foreach (var p in periods)
        {
            var bookingStart = GetPeriodStart(posting.BookingDate, p);
            var valutaStart = GetPeriodStart(posting.ValutaDate, p);

            async Task Upsert(Guid? accountId, Guid? contactId, Guid? savingsPlanId, Guid? securityId, SecurityPostingSubType? securitySubType, DateTime periodStart, AggregateDateKind dateKind)
            {
                var agg = _db.PostingAggregates.Local.FirstOrDefault(x => x.Kind == posting.Kind
                    && x.AccountId == accountId
                    && x.ContactId == contactId
                    && x.SavingsPlanId == savingsPlanId
                    && x.SecurityId == securityId
                    && x.SecuritySubType == securitySubType
                    && x.Period == p
                    && x.PeriodStart == periodStart
                    && x.DateKind == dateKind);

                if (agg == null)
                {
                    agg = await _db.PostingAggregates
                        .FirstOrDefaultAsync(x => x.Kind == posting.Kind
                            && x.AccountId == accountId
                            && x.ContactId == contactId
                            && x.SavingsPlanId == savingsPlanId
                            && x.SecurityId == securityId
                            && x.SecuritySubType == securitySubType
                            && x.Period == p
                            && x.PeriodStart == periodStart
                            && x.DateKind == dateKind, ct);
                }

                if (agg == null)
                {
                    agg = new PostingAggregate(posting.Kind, accountId, contactId, savingsPlanId, securityId, periodStart, p, securitySubType, dateKind);
                    _db.PostingAggregates.Add(agg);
                }
                agg.Add(amountDelta);
            }

            switch (posting.Kind)
            {
                case PostingKind.Bank:
                    await Upsert(posting.AccountId, null, null, null, null, bookingStart, AggregateDateKind.Booking);
                    await Upsert(posting.AccountId, null, null, null, null, valutaStart, AggregateDateKind.Valuta);
                    break;
                case PostingKind.Contact:
                    await Upsert(null, posting.ContactId, null, null, null, bookingStart, AggregateDateKind.Booking);
                    await Upsert(null, posting.ContactId, null, null, null, valutaStart, AggregateDateKind.Valuta);
                    break;
                case PostingKind.SavingsPlan:
                    await Upsert(null, null, posting.SavingsPlanId, null, null, bookingStart, AggregateDateKind.Booking);
                    await Upsert(null, null, posting.SavingsPlanId, null, null, valutaStart, AggregateDateKind.Valuta);
                    break;
                case PostingKind.Security:
                    await Upsert(null, null, null, posting.SecurityId, posting.SecuritySubType, bookingStart, AggregateDateKind.Booking);
                    await Upsert(null, null, null, posting.SecurityId, posting.SecuritySubType, valutaStart, AggregateDateKind.Valuta);
                    break;
                default:
                    break;
            }
        }
    }

    /// <summary>
    /// Rebuilds all posting aggregates for the specified user from scratch.
    /// The method deletes existing aggregates for the user's scope and re-creates aggregates based on current postings.
    /// Progress is reported via the provided callback.
    /// </summary>
    /// <param name="userId">The owner user identifier whose aggregates should be rebuilt.</param>
    /// <param name="progressCallback">Callback invoked with (processed, total) progress updates during batch insert operations.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the rebuild operation has finished.</returns>
    public async Task RebuildForUserAsync(Guid userId, Action<int, int> progressCallback, CancellationToken ct)
    {
        // 0) Ausgangswerte nachweisbar erfassen, bevor irgendein Wert veraendert wird (E1/E5: Abbruch vor dem Loeschen).
        // Vollstaendigkeit ist ein erzwingbarer Vertrag: solange auch nur ein vorhandenes Konto keinen
        // dauerhaft gespeicherten Protokolleintrag hat, darf der Rebuild nichts veraendern — er wuerde
        // sonst Ausgangswerte ohne jede gesicherte Evidenz ueberschreiben. Die Capture wiederholt
        // konfliktbehaftete Konten bereits in begrenzten Vollstaendigkeitsrunden innerhalb des Aufrufs;
        // was danach noch fehlt, ist anhaltende Schreiblast auf genau diesen Konten. Der Abbruch hier
        // ist sicher, weil noch keine Mutation des Rebuilds gelaufen ist; der Aufrufer wiederholt den
        // Rebuild, wenn die konkurrierenden Schreiben enden.
        var capture = await _baselineService.EnsureCapturedAsync(userId, ct).ConfigureAwait(false);
        if (capture.AccountsMissingCapture.Count > 0)
        {
            throw new FinanceManager.Application.Accounts.AccountBaselineCaptureIncompleteException(userId, capture.AccountsMissingCapture.Count, FinanceManager.Application.Accounts.AccountBaselineCaptureAbortStage.BeforeDataChanges);
        }
        var excludedAccountIds = capture.AccountsWithoutTarget.Count > 0
            ? new HashSet<Guid>(capture.AccountsWithoutTarget)
            : null;

        // 1) User-Scope bestimmen; Konten ohne berechenbaren Sollwert (E4) bleiben vollstaendig unveraendert
        var accountIds = await _db.Accounts.AsNoTracking().Where(a => a.OwnerUserId == userId).Select(a => a.Id).ToListAsync(ct);
        if (excludedAccountIds != null)
        {
            accountIds = accountIds.Where(id => !excludedAccountIds.Contains(id)).ToList();
        }
        var contactIds = await _db.Contacts.AsNoTracking().Where(c => c.OwnerUserId == userId).Select(c => c.Id).ToListAsync(ct);
        var savingsPlanIds = await _db.SavingsPlans.AsNoTracking().Where(s => s.OwnerUserId == userId).Select(s => s.Id).ToListAsync(ct);
        var securityIds = await _db.Securities.AsNoTracking().Where(s => s.OwnerUserId == userId).Select(s => s.Id).ToListAsync(ct);

        // 2) Bestehende Aggregatzeilen für diesen Scope set-basiert löschen (schnell)
        await _db.PostingAggregates
            .Where(p => (p.AccountId != null && accountIds.Contains(p.AccountId.Value))
                     || (p.ContactId != null && contactIds.Contains(p.ContactId.Value))
                     || (p.SavingsPlanId != null && savingsPlanIds.Contains(p.SavingsPlanId.Value))
                     || (p.SecurityId != null && securityIds.Contains(p.SecurityId.Value)))
            .ExecuteDeleteAsync(ct);

        // 3) Relevante Postings minimal laden (inkl. ValutaDate)
        var postings = await _db.Postings.AsNoTracking()
            .Where(p => (p.AccountId != null && accountIds.Contains(p.AccountId.Value))
                     || (p.ContactId != null && contactIds.Contains(p.ContactId.Value))
                     || (p.SavingsPlanId != null && savingsPlanIds.Contains(p.SavingsPlanId.Value))
                     || (p.SecurityId != null && securityIds.Contains(p.SecurityId.Value)))
            .Select(p => new { p.Kind, p.AccountId, p.ContactId, p.SavingsPlanId, p.SecurityId, p.BookingDate, p.ValutaDate, p.Amount, p.SecuritySubType })
            .ToListAsync(ct);

        // 4) In-Memory verdichten: Key = (Kind, DimensionIds, Period, PeriodStart, DateKind)
        var periods = new[] { AggregatePeriod.Month, AggregatePeriod.Quarter, AggregatePeriod.HalfYear, AggregatePeriod.Year };
        var sums = new Dictionary<(PostingKind kind, Guid? acc, Guid? con, Guid? sav, Guid? sec, SecurityPostingSubType? sub, AggregatePeriod period, DateTime start, AggregateDateKind dateKind), decimal>();

        foreach (var p in postings)
        {
            if (p.Amount == 0m) { continue; }

            foreach (var period in periods)
            {
                // booking
                var startBooking = GetPeriodStart(p.BookingDate, period);
                // valuta
                var startValuta = GetPeriodStart((p.ValutaDate == DateTime.MinValue) ? p.BookingDate : p.ValutaDate, period);

                (Guid? acc, Guid? con, Guid? sav, Guid? sec, SecurityPostingSubType? sub) dim = p.Kind switch
                {
                    PostingKind.Bank => (p.AccountId, null, null, null, null),
                    PostingKind.Contact => (null, p.ContactId, null, null, null),
                    PostingKind.SavingsPlan => (null, null, p.SavingsPlanId, null, null),
                    PostingKind.Security => (null, null, null, p.SecurityId, p.SecuritySubType),
                    _ => (null, null, null, null, null)
                };

                var keyBooking = (p.Kind, dim.acc, dim.con, dim.sav, dim.sec, dim.sub, period, startBooking, AggregateDateKind.Booking);
                sums.TryGetValue(keyBooking, out var currB);
                sums[keyBooking] = currB + p.Amount;

                // always produce valuta aggregates as well
                var keyValuta = (p.Kind, dim.acc, dim.con, dim.sav, dim.sec, dim.sub, period, startValuta, AggregateDateKind.Valuta);
                sums.TryGetValue(keyValuta, out var currV);
                sums[keyValuta] = currV + p.Amount;
            }
        }

        // 5) Aggregatzeilen in Batches einfügen
        var total = sums.Count;
        var processed = 0;
        const int batchSize = 500;
        var batch = new List<PostingAggregate>(batchSize);

        foreach (var kvp in sums)
        {
            processed++;
            var (kind, acc, con, sav, sec, sub, period, start, dateKind) = kvp.Key;
            var amount = kvp.Value;
            if (amount == 0m) { continue; }

            var agg = new PostingAggregate(kind, acc, con, sav, sec, start, period, sub, dateKind);
            agg.Add(amount);
            batch.Add(agg);

            if (batch.Count >= batchSize)
            {
                _db.PostingAggregates.AddRange(batch);
                await _db.SaveChangesAsync(ct);
                batch.Clear();
                progressCallback(processed, total);
            }
        }

        if (batch.Count > 0)
        {
            _db.PostingAggregates.AddRange(batch);
            await _db.SaveChangesAsync(ct);
        }

        progressCallback(total, total);

        // 6) Kontosalden (CurrentBalance) aus Bank-Postings neu berechnen
        var bankSums = await _db.Postings.AsNoTracking()
            .Where(p => p.Kind == PostingKind.Bank && p.AccountId != null && accountIds.Contains(p.AccountId.Value))
            .GroupBy(p => p.AccountId!.Value)
            .Select(g => new { AccountId = g.Key, Balance = g.Sum(x => x.Amount) })
            .ToListAsync(ct);
        var byAcc = bankSums.ToDictionary(x => x.AccountId, x => x.Balance);

        // E3: unlesbare Salden zuerst set-basiert auf den Sollwert setzen, bevor Konten materialisiert werden
        foreach (var unreadableAccountId in capture.AccountsWithUnreadableBalance)
        {
            if (excludedAccountIds != null && excludedAccountIds.Contains(unreadableAccountId))
            {
                continue;
            }
            var targetBalance = byAcc.TryGetValue(unreadableAccountId, out var tb) ? tb : 0m;
            await _db.Accounts.Where(a => a.Id == unreadableAccountId)
                .ExecuteUpdateAsync(u => u.SetProperty(a => a.CurrentBalance, targetBalance), ct)
                .ConfigureAwait(false);
        }

        var ownedAccounts = await _db.Accounts.Where(a => a.OwnerUserId == userId).ToListAsync(ct);
        foreach (var acc in ownedAccounts)
        {
            if (excludedAccountIds != null && excludedAccountIds.Contains(acc.Id))
            {
                continue;
            }
            var val = byAcc.TryGetValue(acc.Id, out var b) ? b : 0m;
            // set via domain method to keep ModifiedUtc in sync
            var delta = val - acc.CurrentBalance;
            if (delta != 0m)
            {
                acc.AdjustBalance(delta);
            }
        }
        await _db.SaveChangesAsync(ct);
    }
}
