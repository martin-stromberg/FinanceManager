using FinanceManager.Application.Accounts;
using FinanceManager.Application.Contacts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Savings;
using FinanceManager.Application.Securities;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;

namespace FinanceManager.Web.Mcp;

/// <summary>
/// Shared record-level (datensatzscharf) scope guard of the posting reversal tools
/// (<c>fm_posting_reverse</c>, <c>fm_posting_reversal_check</c>). Builds the fully resolved
/// <see cref="McpRecordContext"/> of a posting — every reference anchor the posting carries
/// (account, contact, savings plan, security) plus the fachlich bindenden classification
/// values resolved through the owner-scoped master-data services, exactly like
/// <c>FmPostingsQueryHandler.ApplyRecordFilterAsync</c> (account type of the bank anchor,
/// contact/savings-plan/security category of the respective anchor) — and evaluates the
/// full stage 0–3 permission check via <see cref="IMcpScopeEvaluator.CheckRecordAccessAsync"/>.
/// </summary>
/// <remarks>
/// A reversal always mutates the whole posting group, so every group member must be checked
/// with the exercised right: a negative or undecidable verdict on any member forbids the
/// operation. Classification lookups are cached per request scope to avoid repeated service
/// calls for shared anchors. Unresolvable anchors yield a missing classification value —
/// filtered scope rows never match unclassified records (fail-closed).
/// </remarks>
public sealed class McpPostingRecordScopeGuard
{
    private readonly IMcpScopeEvaluator _scopeEvaluator;
    private readonly IAccountService _accounts;
    private readonly IContactService _contacts;
    private readonly ISavingsPlanService _savingsPlans;
    private readonly ISecurityService _securities;

    private readonly Dictionary<Guid, short?> _accountTypes = new();
    private readonly Dictionary<Guid, Guid?> _contactCategories = new();
    private readonly Dictionary<Guid, Guid?> _savingsPlanCategories = new();
    private readonly Dictionary<Guid, Guid?> _securityCategories = new();

    /// <summary>Creates the guard.</summary>
    /// <param name="scopeEvaluator">The scope evaluator running the stage 0–3 record check.</param>
    /// <param name="accounts">Account service used for account-type resolution.</param>
    /// <param name="contacts">Contact service used for contact-category resolution.</param>
    /// <param name="savingsPlans">Savings plan service used for savings-plan-category resolution.</param>
    /// <param name="securities">Security service used for security-category resolution.</param>
    public McpPostingRecordScopeGuard(
        IMcpScopeEvaluator scopeEvaluator,
        IAccountService accounts,
        IContactService contacts,
        ISavingsPlanService savingsPlans,
        ISecurityService securities)
    {
        _scopeEvaluator = scopeEvaluator;
        _accounts = accounts;
        _contacts = contacts;
        _savingsPlans = savingsPlans;
        _securities = securities;
    }

    /// <summary>
    /// Evaluates the record-level scope verdict (stages 0–3) of one posting for the given right.
    /// </summary>
    /// <param name="access">The MCP access.</param>
    /// <param name="right">The exercised right (Lesen for the check tool, Löschung for the reversal).</param>
    /// <param name="posting">The posting record.</param>
    /// <param name="ownerUserId">The access owner used for the owner-scoped classification lookups.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The evaluation verdict.</returns>
    public async Task<McpAccessVerdict> CheckPostingAsync(
        McpAccess access, McpRightKind right, Posting posting, Guid ownerUserId, CancellationToken ct)
    {
        var record = await BuildRecordContextAsync(posting, ownerUserId, ct);
        return await _scopeEvaluator.CheckRecordAccessAsync(access, McpDataType.Postings, right, record, ct);
    }

    /// <summary>
    /// Builds the fully resolved record context of one posting: all reference anchors plus the
    /// classification values of every anchor dimension the posting carries.
    /// </summary>
    /// <param name="posting">The posting record.</param>
    /// <param name="ownerUserId">The access owner used for the owner-scoped classification lookups.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The resolved record context.</returns>
    public async Task<McpRecordContext> BuildRecordContextAsync(Posting posting, Guid ownerUserId, CancellationToken ct)
    {
        short? accountTypeValue = null;
        Guid? contactCategoryId = null;
        Guid? savingsPlanCategoryId = null;
        Guid? securityCategoryId = null;

        if (posting.AccountId.HasValue)
        {
            accountTypeValue = await ResolveAsync(_accountTypes, posting.AccountId.Value,
                async id => (short?)(await _accounts.GetAsync(id, ownerUserId, ct))?.Type);
        }
        if (posting.ContactId.HasValue)
        {
            contactCategoryId = await ResolveAsync(_contactCategories, posting.ContactId.Value,
                async id => (await _contacts.GetAsync(id, ownerUserId, ct))?.CategoryId);
        }
        if (posting.SavingsPlanId.HasValue)
        {
            savingsPlanCategoryId = await ResolveAsync(_savingsPlanCategories, posting.SavingsPlanId.Value,
                async id => (await _savingsPlans.GetAsync(id, ownerUserId, ct))?.CategoryId);
        }
        if (posting.SecurityId.HasValue)
        {
            securityCategoryId = await ResolveAsync(_securityCategories, posting.SecurityId.Value,
                async id => (await _securities.GetAsync(id, ownerUserId, ct))?.CategoryId);
        }

        return new McpRecordContext
        {
            AccountId = posting.AccountId,
            ContactId = posting.ContactId,
            SavingsPlanId = posting.SavingsPlanId,
            SecurityId = posting.SecurityId,
            AccountTypeValue = accountTypeValue,
            ContactCategoryId = contactCategoryId,
            SavingsPlanCategoryId = savingsPlanCategoryId,
            SecurityCategoryId = securityCategoryId
        };
    }

    private static async Task<T?> ResolveAsync<T>(Dictionary<Guid, T?> cache, Guid key, Func<Guid, Task<T?>> resolver)
    {
        if (!cache.TryGetValue(key, out var value))
        {
            value = await resolver(key);
            cache[key] = value;
        }
        return value;
    }
}
