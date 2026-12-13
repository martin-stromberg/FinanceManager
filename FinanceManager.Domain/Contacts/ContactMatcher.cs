using System.Text.RegularExpressions;
using FinanceManager.Domain.Postings;

namespace FinanceManager.Domain.Contacts;

/// <summary>
/// Central, pure contact candidate resolution and uniqueness-based assignment decision
/// shared by the classification pipeline, the detail API and MCP tools.
/// The matcher is stateless, mutates nothing and preserves the exact historical
/// matching/normalization semantics of the former pipeline implementation.
/// </summary>
public static class ContactMatcher
{
    /// <summary>
    /// Normalizes a raw search text according to the given mode.
    /// </summary>
    /// <param name="rawText">Raw search text; may be <c>null</c>.</param>
    /// <param name="mode">Normalization mode.</param>
    /// <returns>The normalized search text (never <c>null</c>).</returns>
    public static string NormalizeSearchText(string? rawText, ContactMatchNormalizationMode mode)
    {
        var lowered = (rawText ?? string.Empty).ToLowerInvariant().TrimEnd();
        return mode == ContactMatchNormalizationMode.Recipient
            ? PostingTypeEvaluator.NormalizeUmlauts(lowered)
            : lowered;
    }

    /// <summary>
    /// Collects all distinct contact candidates whose umlaut-normalized name is contained in the
    /// search text or whose alias wildcard patterns match it. Name and verbatim alias hits are
    /// gathered jointly and deduplicated per contact. Preserving the historical pass order of the
    /// former pipeline, the whitespace-free alias variant is only evaluated when the verbatim pass
    /// produced no candidate at all — a contact matching solely through the whitespace-free variant
    /// therefore never competes with a verbatim hit of another contact. A blank search text
    /// produces no candidates.
    /// </summary>
    /// <param name="sources">Already owner-filtered contact inputs.</param>
    /// <param name="rawText">Raw search text; may be <c>null</c>.</param>
    /// <param name="mode">Normalization mode applied to the search text.</param>
    /// <returns>Deduplicated candidates sorted by name (ordinal ignore case), then id.</returns>
    public static IReadOnlyList<ContactMatchCandidate> FindCandidates(IEnumerable<ContactMatchSource> sources, string? rawText, ContactMatchNormalizationMode mode)
    {
        if (sources == null) throw new ArgumentNullException(nameof(sources));

        var searchText = NormalizeSearchText(rawText, mode);
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return Array.Empty<ContactMatchCandidate>();
        }

        var materialized = sources as IReadOnlyList<ContactMatchSource> ?? sources.ToList();

        var verbatim = CollectPass(materialized, searchText, whitespaceFree: false);
        if (verbatim.Count > 0)
        {
            return verbatim;
        }
        return CollectPass(materialized, searchText, whitespaceFree: true);
    }

    private static IReadOnlyList<ContactMatchCandidate> CollectPass(IReadOnlyList<ContactMatchSource> sources, string searchText, bool whitespaceFree)
    {
        var effectiveSearchText = whitespaceFree
            ? Regex.Replace(searchText, "\\s+", string.Empty)
            : searchText;

        var byContact = new Dictionary<Guid, ContactMatchCandidate>();
        foreach (var source in sources)
        {
            if (source.ContactId == Guid.Empty) { continue; }

            // Name hits belong to the verbatim pass only; the whitespace-free fallback is alias-specific.
            // The display name is normalized once into a non-null local so the non-null contract of
            // ContactMatchCandidate.Name is honored even for sources violating their own invariant.
            var displayName = source.Name ?? string.Empty;
            var normalizedName = PostingTypeEvaluator.NormalizeUmlauts(displayName);
            var nameMatches = !whitespaceFree
                && !string.IsNullOrWhiteSpace(normalizedName)
                && searchText.Contains(normalizedName, StringComparison.OrdinalIgnoreCase);

            var matchedPatterns = new List<string>();
            foreach (var rawPattern in source.AliasPatterns)
            {
                if (string.IsNullOrWhiteSpace(rawPattern)) { continue; }
                var pattern = rawPattern.ToLowerInvariant();
                var regexPattern = "^" + Regex.Escape(pattern)
                    .Replace("\\*", ".*")
                    .Replace("\\?", ".") + "$";
                if (Regex.IsMatch(effectiveSearchText, regexPattern, RegexOptions.IgnoreCase))
                {
                    matchedPatterns.Add(rawPattern);
                }
            }

            if (!nameMatches && matchedPatterns.Count == 0) { continue; }

            if (!byContact.TryGetValue(source.ContactId, out var candidate))
            {
                candidate = new ContactMatchCandidate(source.ContactId, displayName);
                byContact[source.ContactId] = candidate;
            }
            candidate.MatchedByName |= nameMatches;
            if (matchedPatterns.Count > 0)
            {
                candidate.MatchedByAlias = true;
                foreach (var p in matchedPatterns)
                {
                    if (!candidate.MatchedPatterns.Contains(p))
                    {
                        candidate.MatchedPatterns.Add(p);
                    }
                }
            }
        }

        return byContact.Values
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.ContactId)
            .ToList();
    }

    /// <summary>
    /// Applies the two-phase payment-intermediary logic and the bank/self special rules to produce
    /// a pure assignment decision. Multiple distinct candidates never produce an assignment.
    /// </summary>
    /// <param name="sources">Already owner-filtered contact inputs.</param>
    /// <param name="recipientName">Recipient name of the entry (matched in <see cref="ContactMatchNormalizationMode.Recipient"/> mode).</param>
    /// <param name="subject">Subject of the entry (matched in <see cref="ContactMatchNormalizationMode.PaymentSubject"/> mode).</param>
    /// <param name="bankContactId">Optional bank contact id of the detected account.</param>
    /// <param name="selfContactId">The owner's self contact id.</param>
    /// <returns>The pure decision; never <c>null</c>.</returns>
    public static ContactAssignmentDecision ResolveAssignment(
        IReadOnlyList<ContactMatchSource> sources,
        string? recipientName,
        string? subject,
        Guid? bankContactId,
        Guid selfContactId)
    {
        if (sources == null) throw new ArgumentNullException(nameof(sources));

        // Empty-recipient bank fallback is a separate account rule and takes precedence.
        if (string.IsNullOrWhiteSpace(recipientName) && bankContactId != null && bankContactId != Guid.Empty)
        {
            return new ContactAssignmentDecision
            {
                Kind = ContactAssignmentMatchKind.EmptyRecipientBankFallback,
                ContactId = bankContactId.Value
            };
        }

        var recipientCandidates = FindCandidates(sources, recipientName, ContactMatchNormalizationMode.Recipient);
        if (recipientCandidates.Count == 0)
        {
            return new ContactAssignmentDecision { Kind = ContactAssignmentMatchKind.None };
        }
        if (recipientCandidates.Count > 1)
        {
            return new ContactAssignmentDecision
            {
                Kind = ContactAssignmentMatchKind.AmbiguousRecipient,
                AmbiguityCandidates = recipientCandidates
            };
        }

        var uniqueId = recipientCandidates[0].ContactId;
        var source = sources.FirstOrDefault(s => s.ContactId == uniqueId);
        if (source is null)
        {
            return new ContactAssignmentDecision { Kind = ContactAssignmentMatchKind.None };
        }

        if (source.IsPaymentIntermediary)
        {
            var subjectCandidates = FindCandidates(sources, subject, ContactMatchNormalizationMode.PaymentSubject);
            if (subjectCandidates.Count == 0)
            {
                return new ContactAssignmentDecision
                {
                    Kind = ContactAssignmentMatchKind.PaymentIntermediaryFallback,
                    ContactId = source.ContactId,
                    AssignWithoutAccounting = true
                };
            }
            if (subjectCandidates.Count > 1)
            {
                return new ContactAssignmentDecision
                {
                    Kind = ContactAssignmentMatchKind.AmbiguousPaymentIntermediarySubject,
                    AmbiguityCandidates = subjectCandidates
                };
            }

            var subjectSource = sources.FirstOrDefault(s => s.ContactId == subjectCandidates[0].ContactId);
            return new ContactAssignmentDecision
            {
                Kind = ContactAssignmentMatchKind.PaymentIntermediarySubject,
                ContactId = subjectCandidates[0].ContactId,
                // An end contact that is itself an intermediary is assigned without accounting;
                // no foreign-bank/self redirect and no cost-neutrality in this phase.
                AssignWithoutAccounting = subjectSource?.IsPaymentIntermediary == true
            };
        }

        if (source.Type == ContactType.Bank && bankContactId != null && bankContactId != Guid.Empty && source.ContactId != bankContactId.Value)
        {
            return new ContactAssignmentDecision
            {
                Kind = ContactAssignmentMatchKind.ForeignBankToSelf,
                ContactId = selfContactId,
                IsCostNeutral = true
            };
        }

        return new ContactAssignmentDecision
        {
            Kind = ContactAssignmentMatchKind.NameOrAlias,
            ContactId = source.ContactId,
            IsCostNeutral = source.ContactId == selfContactId
        };
    }
}
