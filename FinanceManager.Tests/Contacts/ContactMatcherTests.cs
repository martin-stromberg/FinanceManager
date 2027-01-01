using FinanceManager.Domain.Contacts;
using FinanceManager.Shared.Dtos.Contacts;

namespace FinanceManager.Tests.Contacts;

/// <summary>
/// Unit tests of the central pure <see cref="ContactMatcher"/> covering the candidate
/// collection, the normalization modes and the two-phase assignment decision.
/// </summary>
public sealed class ContactMatcherTests
{
    private static ContactMatchSource Source(string name, ContactType type = ContactType.Organization, bool intermediary = false, params string[] aliases)
        => new(Guid.NewGuid(), name, type, intermediary, aliases);

    /// <summary>
    /// Verifies: FindCandidates TwoNameMatches ReturnsDistinctSortedCandidates.
    /// </summary>
    [Fact]
    public void FindCandidates_TwoNameMatches_ReturnsDistinctSortedCandidates()
    {
        var otto = Source("Otto.de");
        var westlotto = Source("Westlotto");
        // both contained in the recipient text ("otto" is a substring of "westlotto" matching context)
        var result = ContactMatcher.FindCandidates(new[] { westlotto, otto }, "Ueberweisung an Westlotto und Otto.de", ContactMatchNormalizationMode.Recipient);

        Assert.Equal(2, result.Count);
        Assert.Equal("Otto.de", result[0].Name);
        Assert.Equal("Westlotto", result[1].Name);
        Assert.True(result[0].ContactId != result[1].ContactId);
    }

    /// <summary>
    /// Verifies: FindCandidates SameContactViaNameAndAlias CountsOnce.
    /// </summary>
    [Fact]
    public void FindCandidates_SameContactViaNameAndAlias_CountsOnce()
    {
        var otto = Source("Otto.de", aliases: new[] { "*otto*" });
        var result = ContactMatcher.FindCandidates(new[] { otto }, "zahlung an otto.de", ContactMatchNormalizationMode.Recipient);

        Assert.Single(result);
        Assert.True(result[0].MatchedByName);
        Assert.True(result[0].MatchedByAlias);
    }

    /// <summary>
    /// Verifies: FindCandidates ConflictingAliasPatterns ReturnsAllOwners.
    /// </summary>
    [Fact]
    public void FindCandidates_ConflictingAliasPatterns_ReturnsAllOwners()
    {
        var a = Source("Kontakt A", aliases: new[] { "*amazon*" });
        var b = Source("Kontakt B", aliases: new[] { "amazon*" });
        var result = ContactMatcher.FindCandidates(new[] { a, b }, "amazon zahlung", ContactMatchNormalizationMode.Recipient);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.ContactId == a.ContactId);
        Assert.Contains(result, c => c.ContactId == b.ContactId);
    }

    /// <summary>
    /// Verifies: FindCandidates BlankInputOrPattern ReturnsNoMatch.
    /// </summary>
    [Fact]
    public void FindCandidates_BlankInputOrPattern_ReturnsNoMatch()
    {
        var catchAll = Source("CatchAll", aliases: new[] { "*" });
        var blankName = Source("   ");
        var blankPattern = Source("Kontakt", aliases: new[] { "   " });

        Assert.Empty(ContactMatcher.FindCandidates(new[] { catchAll }, "", ContactMatchNormalizationMode.Recipient));
        Assert.Empty(ContactMatcher.FindCandidates(new[] { catchAll }, "   ", ContactMatchNormalizationMode.Recipient));
        Assert.Empty(ContactMatcher.FindCandidates(new[] { catchAll }, null, ContactMatchNormalizationMode.Recipient));
        // whitespace-only contact names never produce a contains hit
        Assert.Empty(ContactMatcher.FindCandidates(new[] { blankName }, "irgendein text", ContactMatchNormalizationMode.Recipient));
        // whitespace-only alias patterns are ignored
        Assert.Empty(ContactMatcher.FindCandidates(new[] { blankPattern }, "irgendein text", ContactMatchNormalizationMode.Recipient));
    }

    /// <summary>
    /// Verifies: FindCandidates RecipientMode NormalizesUmlauts.
    /// </summary>
    [Fact]
    public void FindCandidates_RecipientMode_NormalizesUmlauts()
    {
        var mueller = Source("Mueller GmbH");
        // umlaut search text matches ASCII-transcribed contact name and vice versa
        var hit1 = ContactMatcher.FindCandidates(new[] { mueller }, "zahlung an müller gmbh", ContactMatchNormalizationMode.Recipient);
        Assert.Single(hit1);
        var scharf = Source("Großhandel");
        var hit2 = ContactMatcher.FindCandidates(new[] { scharf }, "grosshandel rechnung", ContactMatchNormalizationMode.Recipient);
        Assert.Single(hit2);
        // case insensitivity and trailing whitespace
        var hit3 = ContactMatcher.FindCandidates(new[] { mueller }, "MUELLER GMBH   ", ContactMatchNormalizationMode.Recipient);
        Assert.Single(hit3);
    }

    /// <summary>
    /// Verifies: FindCandidates SubjectMode DoesNotNormalizeUmlautsInSearchText.
    /// </summary>
    [Fact]
    public void FindCandidates_SubjectMode_DoesNotNormalizeUmlautsInSearchText()
    {
        // The contact name is umlaut-normalized for comparison; the subject search text is not.
        // An umlaut-bearing subject therefore does NOT match the ASCII-transcribed contact name.
        var mueller = Source("Mueller GmbH");
        var noHit = ContactMatcher.FindCandidates(new[] { mueller }, "müller gmbh rechnung", ContactMatchNormalizationMode.PaymentSubject);
        Assert.Empty(noHit);

        // an exactly matching umlaut-bearing alias still matches (patterns are never umlaut-normalized)
        var aliased = Source("Kontakt X", aliases: new[] { "müller*" });
        var aliasHit = ContactMatcher.FindCandidates(new[] { aliased }, "müller gmbh", ContactMatchNormalizationMode.PaymentSubject);
        Assert.Single(aliasHit);
    }

    /// <summary>
    /// Verifies: the whitespace-free second pass finds the hit the verbatim pass cannot
    /// (pattern has no spaces, text does).
    /// </summary>
    [Fact]
    public void FindCandidates_AliasWhitespaceSecondPass_MatchesWhenVerbatimPassFails()
    {
        var c = Source("Kontakt", aliases: new[] { "amazonmarketplace" });
        var result = ContactMatcher.FindCandidates(new[] { c }, "amazon marketplace", ContactMatchNormalizationMode.Recipient);
        Assert.Single(result);
    }

    /// <summary>
    /// Verifies: anchored semantics — an exact pattern matches the whole text.
    /// </summary>
    [Fact]
    public void FindCandidates_AnchoredPattern_MatchesWholeText()
    {
        var anchored = Source("Kontakt2", aliases: new[] { "amazon" });
        Assert.Single(ContactMatcher.FindCandidates(new[] { anchored }, "amazon", ContactMatchNormalizationMode.Recipient));
    }

    /// <summary>
    /// Verifies: anchored semantics — a pattern embedded in surrounding text does not match.
    /// </summary>
    [Fact]
    public void FindCandidates_AnchoredPattern_DoesNotMatchEmbeddedText()
    {
        var anchored = Source("Kontakt2", aliases: new[] { "amazon" });
        Assert.Empty(ContactMatcher.FindCandidates(new[] { anchored }, "xamazonx", ContactMatchNormalizationMode.Recipient));
    }

    /// <summary>
    /// Verifies: the ? wildcard matches exactly one character.
    /// </summary>
    [Fact]
    public void FindCandidates_QuestionMarkWildcard_MatchesExactlyOneCharacter()
    {
        var q = Source("Kontakt3", aliases: new[] { "ab?c" });
        Assert.Single(ContactMatcher.FindCandidates(new[] { q }, "abxc", ContactMatchNormalizationMode.Recipient));
        Assert.Empty(ContactMatcher.FindCandidates(new[] { q }, "abxxxc", ContactMatchNormalizationMode.Recipient));
    }

    /// <summary>
    /// Verifies: regex characters in alias patterns are treated as literals.
    /// </summary>
    [Fact]
    public void FindCandidates_RegexCharactersInPattern_AreLiteral()
    {
        var dot = Source("Kontakt4", aliases: new[] { "a.c" });
        Assert.Empty(ContactMatcher.FindCandidates(new[] { dot }, "axc", ContactMatchNormalizationMode.Recipient));
        Assert.Single(ContactMatcher.FindCandidates(new[] { dot }, "a.c", ContactMatchNormalizationMode.Recipient));
    }

    /// <summary>
    /// Verifies: FindCandidates VerbatimHitSuppressesWhitespaceOnlyHits — a contact matching solely
    /// through the whitespace-free alias variant never competes with a verbatim hit of another
    /// contact (historical pass order of the former pipeline).
    /// </summary>
    [Fact]
    public void FindCandidates_VerbatimHitSuppressesWhitespaceOnlyHits()
    {
        var verbatim = Source("Verbatim Kontakt", aliases: new[] { "amazon marketplace" });
        var whitespaceOnly = Source("Whitespace Kontakt", aliases: new[] { "amazonmarketplace" });

        // contact A matches verbatim; contact B would only match the whitespace-free variant.
        // The whitespace-free pass must not run because a verbatim hit exists.
        var result = ContactMatcher.FindCandidates(
            new[] { whitespaceOnly, verbatim }, "amazon marketplace", ContactMatchNormalizationMode.Recipient);

        Assert.Single(result);
        Assert.Equal(verbatim.ContactId, result[0].ContactId);

        // a verbatim NAME hit likewise suppresses the whitespace-free alias pass
        var named = Source("Amazon Marketplace");
        var byName = ContactMatcher.FindCandidates(
            new[] { whitespaceOnly, named }, "amazon marketplace", ContactMatchNormalizationMode.Recipient);
        Assert.Single(byName);
        Assert.Equal(named.ContactId, byName[0].ContactId);

        // without any verbatim hit the whitespace-free pass still finds the contact
        var fallback = ContactMatcher.FindCandidates(
            new[] { whitespaceOnly }, "amazon marketplace", ContactMatchNormalizationMode.Recipient);
        Assert.Single(fallback);
        Assert.Equal(whitespaceOnly.ContactId, fallback[0].ContactId);
    }

    /// <summary>
    /// Verifies: ResolveAssignment VerbatimHitPlusWhitespaceOnlyHit StaysUnambiguous — the pipeline
    /// decision for the historical deterministic case remains a unique assignment.
    /// </summary>
    [Fact]
    public void ResolveAssignment_VerbatimHitPlusWhitespaceOnlyHit_StaysUnambiguous()
    {
        var verbatim = Source("Verbatim Kontakt", aliases: new[] { "*amazon marketplace*" });
        var whitespaceOnly = Source("Whitespace Kontakt", aliases: new[] { "*amazonmarketplace*" });

        var decision = ContactMatcher.ResolveAssignment(
            new[] { whitespaceOnly, verbatim }, "amazon marketplace zahlung", string.Empty, null, Guid.NewGuid());

        Assert.Equal(ContactAssignmentMatchKind.NameOrAlias, decision.Kind);
        Assert.Equal(verbatim.ContactId, decision.ContactId);
    }

    /// <summary>
    /// Verifies: ResolveAssignment AmbiguousRecipient DoesNotEvaluateSubject.
    /// </summary>
    [Fact]
    public void ResolveAssignment_AmbiguousRecipient_DoesNotEvaluateSubject()
    {
        var a = Source("Otto.de");
        var b = Source("Westlotto");
        var subjectContact = Source("Endkunde");
        var decision = ContactMatcher.ResolveAssignment(
            new[] { a, b, subjectContact }, "westlotto otto.de zahlung", "endkunde", null, Guid.NewGuid());

        Assert.Equal(ContactAssignmentMatchKind.AmbiguousRecipient, decision.Kind);
        Assert.Null(decision.ContactId);
        Assert.Equal(2, decision.AmbiguityCandidates.Count);
        Assert.DoesNotContain(decision.AmbiguityCandidates, c => c.ContactId == subjectContact.ContactId);
    }

    /// <summary>
    /// Verifies: a unique subject hit behind a payment intermediary yields the accounted
    /// assignment of the end contact.
    /// </summary>
    [Fact]
    public void ResolveAssignment_UniqueSubjectHitBehindIntermediary_AssignsEndContactWithAccounting()
    {
        var paypal = Source("PayPal", ContactType.Organization, intermediary: true);
        var endA = Source("Endkunde A");

        var unique = ContactMatcher.ResolveAssignment(new[] { paypal, endA }, "paypal zahlung", "endkunde a rechnung", null, Guid.NewGuid());

        Assert.Equal(ContactAssignmentMatchKind.PaymentIntermediarySubject, unique.Kind);
        Assert.Equal(endA.ContactId, unique.ContactId);
        Assert.False(unique.AssignWithoutAccounting);
        Assert.False(unique.IsCostNeutral);
    }

    /// <summary>
    /// Verifies: without a subject hit the intermediary itself is assigned without accounting.
    /// </summary>
    [Fact]
    public void ResolveAssignment_NoSubjectHitBehindIntermediary_AssignsIntermediaryWithoutAccounting()
    {
        var paypal = Source("PayPal", ContactType.Organization, intermediary: true);
        var endA = Source("Endkunde A");

        var fallback = ContactMatcher.ResolveAssignment(new[] { paypal, endA }, "paypal zahlung", "unbekannt", null, Guid.NewGuid());

        Assert.Equal(ContactAssignmentMatchKind.PaymentIntermediaryFallback, fallback.Kind);
        Assert.Equal(paypal.ContactId, fallback.ContactId);
        Assert.True(fallback.AssignWithoutAccounting);
    }

    /// <summary>
    /// Verifies: an ambiguous subject behind a payment intermediary yields no assignment at all
    /// (not even the intermediary).
    /// </summary>
    [Fact]
    public void ResolveAssignment_AmbiguousSubjectBehindIntermediary_NoAssignment()
    {
        var paypal = Source("PayPal", ContactType.Organization, intermediary: true);
        var endA = Source("Endkunde A");
        var endB = Source("Endkunde B");

        var ambiguous = ContactMatcher.ResolveAssignment(new[] { paypal, endA, endB }, "paypal zahlung", "endkunde a endkunde b", null, Guid.NewGuid());

        Assert.Equal(ContactAssignmentMatchKind.AmbiguousPaymentIntermediarySubject, ambiguous.Kind);
        Assert.Null(ambiguous.ContactId);
        Assert.Equal(2, ambiguous.AmbiguityCandidates.Count);
        Assert.DoesNotContain(ambiguous.AmbiguityCandidates, c => c.ContactId == paypal.ContactId);
    }

    /// <summary>
    /// Verifies: a subject hit that is itself an intermediary is assigned without accounting.
    /// </summary>
    [Fact]
    public void ResolveAssignment_SubjectHitIsItselfIntermediary_AssignedWithoutAccounting()
    {
        var paypal = Source("PayPal", ContactType.Organization, intermediary: true);
        var paypal2 = Source("PayPal2", ContactType.Organization, intermediary: true, aliases: new[] { "*endshop*" });

        var intermediaryHit = ContactMatcher.ResolveAssignment(new[] { paypal, paypal2 }, "paypal zahlung", "endshop bestellung", null, Guid.NewGuid());

        Assert.Equal(ContactAssignmentMatchKind.PaymentIntermediarySubject, intermediaryHit.Kind);
        Assert.Equal(paypal2.ContactId, intermediaryHit.ContactId);
        Assert.True(intermediaryHit.AssignWithoutAccounting);
    }

    /// <summary>
    /// Verifies: a direct hit on the self contact is cost neutral.
    /// </summary>
    [Fact]
    public void ResolveAssignment_DirectSelfHit_IsCostNeutral()
    {
        var self = Source("Eigener Name", ContactType.Self);
        var bank = Source("Hausbank", ContactType.Bank);

        var selfHit = ContactMatcher.ResolveAssignment(new[] { self, bank }, "eigener name umbuchung", "", bank.ContactId, self.ContactId);

        Assert.Equal(ContactAssignmentMatchKind.NameOrAlias, selfHit.Kind);
        Assert.Equal(self.ContactId, selfHit.ContactId);
        Assert.True(selfHit.IsCostNeutral);
    }

    /// <summary>
    /// Verifies: a foreign bank hit is redirected to the self contact, cost neutral.
    /// </summary>
    [Fact]
    public void ResolveAssignment_ForeignBankHit_RedirectsToSelfCostNeutral()
    {
        var self = Source("Eigener Name", ContactType.Self);
        var bank = Source("Hausbank", ContactType.Bank);
        var foreignBank = Source("Fremdbank", ContactType.Bank);

        var foreign = ContactMatcher.ResolveAssignment(new[] { self, bank, foreignBank }, "fremdbank ueberweisung", "", bank.ContactId, self.ContactId);

        Assert.Equal(ContactAssignmentMatchKind.ForeignBankToSelf, foreign.Kind);
        Assert.Equal(self.ContactId, foreign.ContactId);
        Assert.True(foreign.IsCostNeutral);
    }

    /// <summary>
    /// Verifies: an empty recipient falls back to the bank contact of the account.
    /// </summary>
    [Fact]
    public void ResolveAssignment_EmptyRecipient_FallsBackToBankContact()
    {
        var self = Source("Eigener Name", ContactType.Self);
        var bank = Source("Hausbank", ContactType.Bank);

        var fallback = ContactMatcher.ResolveAssignment(new[] { self, bank }, "", "", bank.ContactId, self.ContactId);

        Assert.Equal(ContactAssignmentMatchKind.EmptyRecipientBankFallback, fallback.Kind);
        Assert.Equal(bank.ContactId, fallback.ContactId);
        Assert.False(fallback.IsCostNeutral);
    }

    /// <summary>
    /// Verifies: ResolveAssignment NoBankContactOnAccount NoFallbackAndNoForeignBankRedirect.
    /// </summary>
    [Fact]
    public void ResolveAssignment_NoBankContactOnAccount_NoFallbackAndNoForeignBankRedirect()
    {
        var self = Source("Eigener Name", ContactType.Self);
        var foreignBank = Source("Fremdbank", ContactType.Bank);

        // no bank contact on the account: empty recipient produces no fallback
        var noFallback = ContactMatcher.ResolveAssignment(new[] { self, foreignBank }, "", "", null, self.ContactId);
        Assert.Equal(ContactAssignmentMatchKind.None, noFallback.Kind);

        // no bank contact on the account: a bank hit is assigned directly instead of redirected
        var direct = ContactMatcher.ResolveAssignment(new[] { self, foreignBank }, "fremdbank ueberweisung", "", null, self.ContactId);
        Assert.Equal(ContactAssignmentMatchKind.NameOrAlias, direct.Kind);
        Assert.Equal(foreignBank.ContactId, direct.ContactId);
        Assert.False(direct.IsCostNeutral);
    }
}
