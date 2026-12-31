using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Savings;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace FinanceManager.Web.Services
{
    /// <summary>
    /// Service that provides query methods for retrieving postings filtered by contact, account, savings plan or security.
    /// The implementation projects EF entities into <see cref="PostingServiceDto"/> instances and applies paging, search and date filters.
    /// </summary>
    public class PostingsQueryService : IPostingsQueryService
    {
        private readonly AppDbContext _db;

        /// <summary>
        /// Initializes a new instance of the <see cref="PostingsQueryService"/> class.
        /// </summary>
        /// <param name="db">The application database context used for queries.</param>
        public PostingsQueryService(AppDbContext db) { _db = db; }

        /// <summary>
        /// Tries to parse a user-supplied date string using common formats.
        /// </summary>
        /// <param name="input">Input string to parse.</param>
        /// <returns>The parsed <see cref="DateTime"/> (date portion only) when parsing succeeded; otherwise <c>null</c>.</returns>
        private static DateTime? TryParseDate(string input)
        {
            string[] formats = { "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd" };
            if (DateTime.TryParseExact(input, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) { return dt.Date; }
            if (DateTime.TryParse(input, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt)) { return dt.Date; }
            return null;
        }

        /// <summary>
        /// Tries to parse a user-supplied amount string and normalizes it to an absolute decimal value.
        /// Accepts values containing spaces and the euro sign.
        /// </summary>
        /// <param name="input">Input amount string.</param>
        /// <returns>The parsed absolute decimal value when parsing succeeded; otherwise <c>null</c>.</returns>
        private static decimal? TryParseAmount(string input)
        {
            var norm = input.Replace(" ", string.Empty).Replace("€", string.Empty);
            if (decimal.TryParse(norm, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.CurrentCulture, out var dec)) { return Math.Abs(dec); }
            if (decimal.TryParse(norm, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.InvariantCulture, out dec)) { return Math.Abs(dec); }
            return null;
        }

        /// <summary>
        /// Retrieves a paged list of postings for the specified contact applying optional search and date filters.
        /// </summary>
        /// <param name="contactId">Identifier of the contact.</param>
        /// <param name="skip">Number of items to skip for paging.</param>
        /// <param name="take">Number of items to take for paging (clamped internally).</param>
        /// <param name="q">Optional search term which may match subject, recipient, description or be interpreted as a date or amount.</param>
        /// <param name="from">Optional inclusive start date filter.</param>
        /// <param name="to">Optional inclusive end date filter.</param>
        /// <param name="currentUserId">Id of the current user used to validate ownership.</param>
        /// <param name="ct">Cancellation token used to cancel the operation.</param>
        /// <returns>A task that resolves to a read-only list of <see cref="PostingServiceDto"/> results. Returns an empty list when the context is not owned by the current user.</returns>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the provided <paramref name="ct"/>.</exception>
        public async Task<IReadOnlyList<PostingServiceDto>> GetContactPostingsAsync(Guid contactId, int skip, int take, string? q, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            take = Math.Clamp(take, 1, 250);
            bool owned = await _db.Contacts.AsNoTracking().AnyAsync(c => c.Id == contactId && c.OwnerUserId == currentUserId, ct);
            if (!owned) return Array.Empty<PostingServiceDto>();

            var joined = BuildContactQuery(contactId, q, from, to);

            var ordered = joined.OrderByDescending(x => x.P.ValutaDate).ThenByDescending(x => x.P.BookingDate).ThenByDescending(x => x.P.Id).Skip(skip).Take(take);

            // Define an intermediate projection type to avoid EF translation issues with enum casts
            var queryProjected = from x in ordered
                                 join lp in _db.Postings.AsNoTracking() on x.P.LinkedPostingId equals lp.Id into lpJoin
                                 from lpOpt in lpJoin.DefaultIfEmpty()
                                 join bp in _db.Postings.AsNoTracking().Where(b => b.Kind == PostingKind.Bank) on x.P.GroupId equals bp.GroupId into bpJoin
                                 from bpOpt in bpJoin.DefaultIfEmpty()
                                 join bpAcc in _db.Accounts.AsNoTracking() on bpOpt.AccountId equals bpAcc.Id into bpAccJoin
                                 from bpAccOpt in bpAccJoin.DefaultIfEmpty()
                                 join lpBp in _db.Postings.AsNoTracking().Where(b => b.Kind == PostingKind.Bank) on lpOpt.GroupId equals lpBp.GroupId into lpBpJoin
                                 from lpBpOpt in lpBpJoin.DefaultIfEmpty()
                                 join lpBpAcc in _db.Accounts.AsNoTracking() on lpBpOpt.AccountId equals lpBpAcc.Id into lpBpAccJoin
                                 from lpBpAccOpt in lpBpAccJoin.DefaultIfEmpty()
                                     // contact fallback for main bank account
                                 join cont in _db.Contacts.AsNoTracking() on bpAccOpt.BankContactId equals cont.Id into contJoin
                                 from contOpt in contJoin.DefaultIfEmpty()
                                     // contact fallback for linked posting's bank account
                                 join lpCont in _db.Contacts.AsNoTracking() on lpBpAccOpt.BankContactId equals lpCont.Id into lpContJoin
                                 from lpContOpt in lpContJoin.DefaultIfEmpty()
                                 select new
                                 {
                                     Id = x.P.Id,
                                     BookingDate = x.P.BookingDate,
                                     ValutaDate = x.P.ValutaDate,
                                     Amount = x.P.Amount,
                                     Kind = x.P.Kind,
                                     AccountId = x.P.AccountId,
                                     ContactId = x.P.ContactId,
                                     SavingsPlanId = x.P.SavingsPlanId,
                                     SecurityId = x.P.SecurityId,
                                     SourceId = x.P.SourceId,
                                     Subject = x.Subject,
                                     Recipient = x.P.RecipientName ?? x.Recipient,
                                     Description = x.P.Description ?? x.Description,
                                     SecuritySubType = x.P.SecuritySubType,
                                     Quantity = x.P.Quantity,
                                     GroupId = x.P.GroupId,
                                     LinkedPostingId = x.P.LinkedPostingId,
                                     LinkedPostingKind = lpOpt != null ? lpOpt.Kind : (PostingKind?)null,
                                     LinkedPostingAccountId = lpBpAccOpt != null ? lpBpAccOpt.Id : lpOpt != null ? lpOpt.AccountId : (Guid?)null,
                                     // raw symbol sources (do not compute fallback here)
                                     LinkedPostingAccountSymbolFromAccount = lpBpAccOpt != null ? lpBpAccOpt.SymbolAttachmentId : (Guid?)null,
                                     LinkedPostingAccountSymbolFromContact = lpContOpt != null ? lpContOpt.SymbolAttachmentId : (Guid?)null,
                                     LinkedPostingAccountName = lpBpAccOpt != null ? lpBpAccOpt.Name : null,
                                     BankPostingAccountId = bpOpt != null ? bpOpt.AccountId : (Guid?)null,
                                     BankPostingAccountSymbolFromAccount = bpAccOpt != null ? bpAccOpt.SymbolAttachmentId : (Guid?)null,
                                     BankPostingAccountSymbolFromContact = contOpt != null ? contOpt.SymbolAttachmentId : (Guid?)null,
                                     BankPostingAccountName = bpAccOpt != null ? bpAccOpt.Name : null,
                                     IsReversed = x.P.IsReversed,
                                     IsReversal = x.P.IsReversal,
                                     ReversedByPostingId = x.P.ReversedByPostingId,
                                     ReversalForPostingId = x.P.ReversalForPostingId,
                                     IsPreliminary = x.P.IsPreliminary,
                                     PostingType = x.P.PostingType
                                 };

            var rows = await queryProjected.ToListAsync(ct);

            var result = rows.Select(r =>
            {
                // pick symbol fallback in-memory to avoid EF translation problems
                Guid? linkedSymbol = r.LinkedPostingAccountSymbolFromAccount ?? r.LinkedPostingAccountSymbolFromContact;
                Guid? bankSymbol = r.BankPostingAccountSymbolFromAccount ?? r.BankPostingAccountSymbolFromContact;

                return new PostingServiceDto(
                    r.Id,
                    r.BookingDate,
                    r.ValutaDate,
                    r.Amount,
                    r.Kind,
                    r.AccountId,
                    r.ContactId,
                    r.SavingsPlanId,
                    r.SecurityId,
                    r.SourceId,
                    r.Subject,
                    r.Recipient,
                    r.Description,
                    r.SecuritySubType,
                    r.Quantity,
                    r.GroupId,
                    r.LinkedPostingId,
                    r.LinkedPostingKind,
                    r.LinkedPostingAccountId,
                    linkedSymbol,
                    r.LinkedPostingAccountName,
                    r.BankPostingAccountId,
                    bankSymbol,
                    r.BankPostingAccountName,
                    r.IsReversed,
                    r.IsReversal,
                    r.ReversedByPostingId,
                    r.ReversalForPostingId,
                    r.IsPreliminary,
                    PostingType: r.PostingType)
                {
                };
            }).ToList();

            return result;
        }

        /// <summary>
        /// Retrieves a paged list of postings for the specified account applying optional search and date filters.
        /// </summary>
        /// <param name="accountId">Identifier of the account.</param>
        /// <param name="skip">Number of items to skip for paging.</param>
        /// <param name="take">Number of items to take for paging (clamped internally).</param>
        /// <param name="q">Optional search term which may match subject, recipient, description or be interpreted as a date or amount.</param>
        /// <param name="from">Optional inclusive start date filter.</param>
        /// <param name="to">Optional inclusive end date filter.</param>
        /// <param name="currentUserId">Id of the current user used to validate ownership.</param>
        /// <param name="ct">Cancellation token used to cancel the operation.</param>
        /// <returns>A task that resolves to a read-only list of <see cref="PostingServiceDto"/> results. Returns an empty list when the context is not owned by the current user.</returns>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the provided <paramref name="ct"/>.</exception>
        public async Task<IReadOnlyList<PostingServiceDto>> GetAccountPostingsAsync(Guid accountId, int skip, int take, string? q, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            take = Math.Clamp(take, 1, 250);
            bool owned = await _db.Accounts.AsNoTracking().AnyAsync(a => a.Id == accountId && a.OwnerUserId == currentUserId, ct);
            if (!owned) return Array.Empty<PostingServiceDto>();

            var joined = BuildAccountQuery(accountId, q, from, to);

            var ordered = joined.OrderByDescending(x => x.P.ValutaDate).ThenByDescending(x => x.P.BookingDate).ThenByDescending(x => x.P.Id).Skip(skip).Take(take);

            var rows = await ordered.ToListAsync(ct);

            var result = rows.Select(r =>
            {
                Guid? bankSymbol = r.AccountSymbolFromAccount ?? r.AccountSymbolFromContact;
                return new PostingServiceDto(
                    r.P.Id,
                    r.P.BookingDate,
                    r.P.ValutaDate,
                    r.P.Amount,
                    r.P.Kind,
                    r.P.AccountId,
                    r.P.ContactId,
                    r.P.SavingsPlanId,
                    r.P.SecurityId,
                    r.P.SourceId,
                    r.Subject,
                    r.Recipient,
                    r.Description,
                    r.P.SecuritySubType,
                    r.P.Quantity,
                    r.P.GroupId,
                    (Guid?)null,
                    null,
                    (Guid?)null,
                    (Guid?)null,
                    (string?)null,
                    r.P.AccountId,
                    bankSymbol,
                    r.AccountName,
                    r.P.IsReversed,
                    r.P.IsReversal,
                    r.P.ReversedByPostingId,
                    r.P.ReversalForPostingId,
                    r.P.IsPreliminary,
                    PostingType: r.P.PostingType);
            }).ToList();

            return result;
        }

        /// <summary>
        /// Retrieves a paged list of postings for the specified savings plan applying optional search and date filters.
        /// </summary>
        /// <param name="planId">Identifier of the savings plan.</param>
        /// <param name="skip">Number of items to skip for paging.</param>
        /// <param name="take">Number of items to take for paging (clamped internally).</param>
        /// <param name="q">Optional search term which may match subject, recipient, description or be interpreted as a date or amount.</param>
        /// <param name="from">Optional inclusive start date filter.</param>
        /// <param name="to">Optional inclusive end date filter.</param>
        /// <param name="currentUserId">Id of the current user used to validate ownership.</param>
        /// <param name="ct">Cancellation token used to cancel the operation.</param>
        /// <returns>A task that resolves to a read-only list of <see cref="PostingServiceDto"/> results. Returns an empty list when the context is not owned by the current user.</returns>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the provided <paramref name="ct"/>.</exception>
        public async Task<IReadOnlyList<PostingServiceDto>> GetSavingsPlanPostingsAsync(Guid planId, int skip, int take, string? q, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            take = Math.Clamp(take, 1, 250);
            bool owned = await _db.SavingsPlans.AsNoTracking().AnyAsync(s => s.Id == planId && s.OwnerUserId == currentUserId, ct);
            if (!owned) return Array.Empty<PostingServiceDto>();

            var joined = BuildSavingsPlanQuery(planId, q, from, to);

            var ordered = joined.OrderByDescending(x => x.P.ValutaDate).ThenByDescending(x => x.P.BookingDate).ThenByDescending(x => x.P.Id).Skip(skip).Take(take);

            var rows = await ordered.ToListAsync(ct);

            // Informal funding postings: plan postings of account-linked plans whose group holds a
            // bank posting on a non-linked account. Derived - nothing is persisted.
            var informalIds = await SavingsPlanLinkAnalysis.GetInformalPostingIdsAsync(
                _db,
                rows.Select(r => new SavingsPlanLinkAnalysis.PlanPostingRef(r.P.Id, planId, r.P.GroupId)).ToList(),
                ct);

            var result = rows.Select(r => new PostingServiceDto(
                r.P.Id,
                r.P.BookingDate,
                r.P.ValutaDate,
                r.P.Amount,
                r.P.Kind,
                r.P.AccountId,
                r.P.ContactId,
                r.P.SavingsPlanId,
                r.P.SecurityId,
                r.P.SourceId,
                r.Subject,
                r.Recipient,
                r.Description,
                r.P.SecuritySubType,
                r.P.Quantity,
                r.P.GroupId,
                (Guid?)null,
                null,
                (Guid?)null,
                (Guid?)null,
                (string?)null,
                (Guid?)null,
                (Guid?)null,
                (string?)null,
                r.P.IsReversed,
                r.P.IsReversal,
                r.P.ReversedByPostingId,
                r.P.ReversalForPostingId,
                r.P.IsPreliminary,
                informalIds.Contains(r.P.Id),
                r.P.SavingsPlanSubType,
                r.P.PostingType)).ToList();

            return result;
        }

        /// <summary>
        /// Retrieves a paged list of postings for the specified security applying optional date filters.
        /// </summary>
        /// <param name="securityId">Identifier of the security.</param>
        /// <param name="skip">Number of items to skip for paging.</param>
        /// <param name="take">Number of items to take for paging (clamped internally).</param>
        /// <param name="from">Optional inclusive start date filter.</param>
        /// <param name="to">Optional inclusive end date filter.</param>
        /// <param name="currentUserId">Id of the current user used to validate ownership.</param>
        /// <param name="ct">Cancellation token used to cancel the operation.</param>
        /// <returns>A task that resolves to a read-only list of <see cref="PostingServiceDto"/> results. Returns an empty list when the context is not owned by the current user.</returns>
        /// <exception cref="OperationCanceledException">Thrown when the operation is cancelled via the provided <paramref name="ct"/>.</exception>
        public async Task<IReadOnlyList<PostingServiceDto>> GetSecurityPostingsAsync(Guid securityId, int skip, int take, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            take = Math.Clamp(take, 1, 250);
            bool owned = await _db.Securities.AsNoTracking().AnyAsync(s => s.Id == securityId && s.OwnerUserId == currentUserId, ct);
            if (!owned) return Array.Empty<PostingServiceDto>();

            var joined = BuildSecurityQuery(securityId, from, to);

            var ordered = joined.OrderByDescending(x => x.P.ValutaDate).ThenByDescending(x => x.P.BookingDate).ThenByDescending(x => x.P.Id).Skip(skip).Take(take);

            var rows = await ordered.ToListAsync(ct);

            var result = rows.Select(r => new PostingServiceDto(
                r.P.Id,
                r.P.BookingDate,
                r.P.ValutaDate,
                r.P.Amount,
                r.P.Kind,
                r.P.AccountId,
                r.P.ContactId,
                r.P.SavingsPlanId,
                r.P.SecurityId,
                r.P.SourceId,
                r.Subject,
                r.Recipient,
                r.Description,
                r.P.SecuritySubType,
                r.P.Quantity,
                r.P.GroupId,
                (Guid?)null,
                null,
                (Guid?)null,
                (Guid?)null,
                (string?)null,
                (Guid?)null,
                (Guid?)null,
                (string?)null,
                r.P.IsReversed,
                r.P.IsReversal,
                r.P.ReversedByPostingId,
                r.P.ReversalForPostingId, r.P.IsPreliminary, PostingType: r.P.PostingType)).ToList();

            return result;
        }

        /// <inheritdoc />
        public async Task<int> CountContactPostingsAsync(Guid contactId, string? q, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            bool owned = await _db.Contacts.AsNoTracking().AnyAsync(c => c.Id == contactId && c.OwnerUserId == currentUserId, ct);
            if (!owned) { return 0; }
            return await BuildContactQuery(contactId, q, from, to).CountAsync(ct);
        }

        /// <inheritdoc />
        public async Task<int> CountAccountPostingsAsync(Guid accountId, string? q, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            bool owned = await _db.Accounts.AsNoTracking().AnyAsync(a => a.Id == accountId && a.OwnerUserId == currentUserId, ct);
            if (!owned) { return 0; }
            return await BuildAccountQuery(accountId, q, from, to).CountAsync(ct);
        }

        /// <inheritdoc />
        public async Task<int> CountSavingsPlanPostingsAsync(Guid planId, string? q, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            bool owned = await _db.SavingsPlans.AsNoTracking().AnyAsync(sp => sp.Id == planId && sp.OwnerUserId == currentUserId, ct);
            if (!owned) { return 0; }
            return await BuildSavingsPlanQuery(planId, q, from, to).CountAsync(ct);
        }

        /// <inheritdoc />
        public async Task<int> CountSecurityPostingsAsync(Guid securityId, DateTime? from, DateTime? to, Guid currentUserId, CancellationToken ct = default)
        {
            bool owned = await _db.Securities.AsNoTracking().AnyAsync(sec => sec.Id == securityId && sec.OwnerUserId == currentUserId, ct);
            if (!owned) { return 0; }
            return await BuildSecurityQuery(securityId, from, to).CountAsync(ct);
        }

        /// <summary>Builds the filtered contact-posting query (period and full-text filter) shared by the list and count methods — the MCP paging contract requires both to run on the identical SQL filter.</summary>
        /// <param name="contactId">Context id.</param>
        /// <param name="q">Optional search term.</param>
        /// <param name="from">Optional inclusive start date.</param>
        /// <param name="to">Optional inclusive end date.</param>
        /// <returns>The unpaged filtered query.</returns>
        private IQueryable<PostingTextRow> BuildContactQuery(Guid contactId, string? q, DateTime? from, DateTime? to)
        {
            var baseQuery = _db.Postings.AsNoTracking().Where(p => p.ContactId == contactId && p.Kind == PostingKind.Contact);

            if (from.HasValue)
            {
                var f = from.Value.Date; baseQuery = baseQuery.Where(p => p.BookingDate >= f);
            }
            if (to.HasValue)
            {
                var t = to.Value.Date.AddDays(1); baseQuery = baseQuery.Where(p => p.BookingDate < t);
            }

            var joined = from p in baseQuery
                         join se in _db.StatementEntries.AsNoTracking() on p.SourceId equals se.Id into seJoin
                         from seOpt in seJoin.DefaultIfEmpty()
                         select new PostingTextRow
                         {
                             P = p,
                             Subject = p.Subject ?? seOpt.Subject,
                             Recipient = p.RecipientName ?? seOpt.RecipientName,
                             Description = p.Description ?? seOpt.BookingDescription
                         };

            if (!string.IsNullOrWhiteSpace(q))
            {
                string term = q.Trim();
                string termLower = term.ToLowerInvariant();
                DateTime? dateFilter = TryParseDate(term);
                decimal? amountFilter = TryParseAmount(term);

                joined = joined.Where(x =>
                    (x.Subject != null && EF.Functions.Like(x.Subject.ToLower(), "%" + termLower + "%")) ||
                    (x.Recipient != null && EF.Functions.Like(x.Recipient.ToLower(), "%" + termLower + "%")) ||
                    (x.Description != null && EF.Functions.Like(x.Description.ToLower(), "%" + termLower + "%")) ||
                    (dateFilter != null && x.P.BookingDate >= dateFilter && x.P.BookingDate < dateFilter.Value.AddDays(1)) ||
                    (amountFilter != null && (x.P.Amount == amountFilter || x.P.Amount == -amountFilter))
                );
            }

            return joined;
        }

        /// <summary>Builds the filtered account-posting query (period and full-text filter) shared by the list and count methods — the MCP paging contract requires both to run on the identical SQL filter.</summary>
        /// <param name="accountId">Context id.</param>
        /// <param name="q">Optional search term.</param>
        /// <param name="from">Optional inclusive start date.</param>
        /// <param name="to">Optional inclusive end date.</param>
        /// <returns>The unpaged filtered query.</returns>
        private IQueryable<AccountPostingRow> BuildAccountQuery(Guid accountId, string? q, DateTime? from, DateTime? to)
        {
            var postings = _db.Postings.AsNoTracking().Where(p => p.AccountId == accountId && p.Kind == PostingKind.Bank);

            if (from.HasValue)
            {
                var f = from.Value.Date; postings = postings.Where(p => p.BookingDate >= f);
            }
            if (to.HasValue)
            {
                var t = to.Value.Date.AddDays(1); postings = postings.Where(p => p.BookingDate < t);
            }

            var joined = from p in postings
                         join se in _db.StatementEntries.AsNoTracking() on p.SourceId equals se.Id into seJoin
                         from seOpt in seJoin.DefaultIfEmpty()
                         join acc in _db.Accounts.AsNoTracking() on p.AccountId equals acc.Id into accJoin
                         from accOpt in accJoin.DefaultIfEmpty()
                         join cont in _db.Contacts.AsNoTracking() on accOpt.BankContactId equals cont.Id into contJoin
                         from contOpt in contJoin.DefaultIfEmpty()
                         select new AccountPostingRow
                         {
                             P = p,
                             Subject = p.Subject ?? seOpt.Subject,
                             Recipient = p.RecipientName ?? seOpt.RecipientName,
                             Description = p.Description ?? seOpt.BookingDescription,
                             AccountSymbolFromAccount = accOpt != null ? accOpt.SymbolAttachmentId : (Guid?)null,
                             AccountSymbolFromContact = contOpt != null ? contOpt.SymbolAttachmentId : (Guid?)null,
                             AccountName = accOpt != null ? accOpt.Name : null
                         };

            if (!string.IsNullOrWhiteSpace(q))
            {
                string term = q.Trim();
                string termLower = term.ToLowerInvariant();
                DateTime? dateFilter = TryParseDate(term);
                decimal? amountFilter = TryParseAmount(term);

                joined = joined.Where(x =>
                    (x.Subject != null && EF.Functions.Like(x.Subject.ToLower(), "%" + termLower + "%")) ||
                    (x.Recipient != null && EF.Functions.Like(x.Recipient.ToLower(), "%" + termLower + "%")) ||
                    (x.Description != null && EF.Functions.Like(x.Description.ToLower(), "%" + termLower + "%")) ||
                    (dateFilter != null && x.P.BookingDate >= dateFilter && x.P.BookingDate < dateFilter.Value.AddDays(1)) ||
                    (amountFilter != null && (x.P.Amount == amountFilter || x.P.Amount == -amountFilter))
                );
            }

            return joined;
        }

        /// <summary>Builds the filtered savings-plan-posting query (period and full-text filter) shared by the list and count methods — the MCP paging contract requires both to run on the identical SQL filter.</summary>
        /// <param name="planId">Context id.</param>
        /// <param name="q">Optional search term.</param>
        /// <param name="from">Optional inclusive start date.</param>
        /// <param name="to">Optional inclusive end date.</param>
        /// <returns>The unpaged filtered query.</returns>
        private IQueryable<PostingTextRow> BuildSavingsPlanQuery(Guid planId, string? q, DateTime? from, DateTime? to)
        {
            var query = _db.Postings.AsNoTracking().Where(p => p.SavingsPlanId == planId && p.Kind == PostingKind.SavingsPlan);

            if (from.HasValue)
            {
                var f = from.Value.Date; query = query.Where(p => p.BookingDate >= f);
            }
            if (to.HasValue)
            {
                var t = to.Value.Date.AddDays(1); query = query.Where(p => p.BookingDate < t);
            }

            var joined = from p in query
                         join se in _db.StatementEntries.AsNoTracking() on p.SourceId equals se.Id into seJoin
                         from seOpt in seJoin.DefaultIfEmpty()
                         select new PostingTextRow
                         {
                             P = p,
                             Subject = p.Subject ?? seOpt.Subject,
                             Recipient = p.RecipientName ?? seOpt.RecipientName,
                             Description = p.Description ?? seOpt.BookingDescription
                         };

            if (!string.IsNullOrWhiteSpace(q))
            {
                string term = q.Trim();
                string termLower = term.ToLowerInvariant();
                DateTime? dateFilter = TryParseDate(term);
                decimal? amountFilter = TryParseAmount(term);

                joined = joined.Where(x =>
                    (x.Subject != null && EF.Functions.Like(x.Subject.ToLower(), "%" + termLower + "%")) ||
                    (x.Recipient != null && EF.Functions.Like(x.Recipient.ToLower(), "%" + termLower + "%")) ||
                    (x.Description != null && EF.Functions.Like(x.Description.ToLower(), "%" + termLower + "%")) ||
                    (dateFilter != null && x.P.BookingDate >= dateFilter && x.P.BookingDate < dateFilter.Value.AddDays(1)) ||
                    (amountFilter != null && (x.P.Amount == amountFilter || x.P.Amount == -amountFilter))
                );
            }

            return joined;
        }

        /// <summary>Builds the filtered security-posting query (period filter) shared by the list and count methods — the MCP paging contract requires both to run on the identical SQL filter.</summary>
        /// <param name="securityId">Context id.</param>
        /// <param name="from">Optional inclusive start date.</param>
        /// <param name="to">Optional inclusive end date.</param>
        /// <returns>The unpaged filtered query.</returns>
        private IQueryable<PostingTextRow> BuildSecurityQuery(Guid securityId, DateTime? from, DateTime? to)
        {
            var query = _db.Postings.AsNoTracking().Where(p => p.SecurityId == securityId && p.Kind == PostingKind.Security);

            if (from.HasValue)
            {
                var f = from.Value.Date; query = query.Where(p => p.BookingDate >= f);
            }
            if (to.HasValue)
            {
                var t = to.Value.Date.AddDays(1); query = query.Where(p => p.BookingDate < t);
            }

            var joined = from p in query
                         join se in _db.StatementEntries.AsNoTracking() on p.SourceId equals se.Id into seJoin
                         from seOpt in seJoin.DefaultIfEmpty()
                         select new PostingTextRow
                         {
                             P = p,
                             Subject = p.Subject ?? seOpt.Subject,
                             Recipient = p.RecipientName ?? seOpt.RecipientName,
                             Description = p.Description ?? seOpt.BookingDescription
                         };

            return joined;
        }

        private sealed class PostingTextRow
        {
            public FinanceManager.Domain.Postings.Posting P { get; set; } = default!;
            public string? Subject { get; set; }
            public string? Recipient { get; set; }
            public string? Description { get; set; }
        }

        private sealed class AccountPostingRow
        {
            public FinanceManager.Domain.Postings.Posting P { get; set; } = default!;
            public string? Subject { get; set; }
            public string? Recipient { get; set; }
            public string? Description { get; set; }
            public Guid? AccountSymbolFromAccount { get; set; }
            public Guid? AccountSymbolFromContact { get; set; }
            public string? AccountName { get; set; }
        }
    }
}
