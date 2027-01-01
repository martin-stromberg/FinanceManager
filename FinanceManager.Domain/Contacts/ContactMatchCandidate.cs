namespace FinanceManager.Domain.Contacts;

/// <summary>
/// Deduplicated contact candidate with internal match metadata.
/// </summary>
public sealed class ContactMatchCandidate
{
    /// <summary>
    /// Creates a new candidate.
    /// </summary>
    /// <param name="contactId">Contact identifier.</param>
    /// <param name="name">Display name of the contact.</param>
    public ContactMatchCandidate(Guid contactId, string name)
    {
        ContactId = contactId;
        Name = name;
    }

    /// <summary>Contact identifier.</summary>
    public Guid ContactId { get; }

    /// <summary>Display name of the contact.</summary>
    public string Name { get; }

    /// <summary>Whether the candidate matched via the contact name.</summary>
    public bool MatchedByName { get; internal set; }

    /// <summary>Whether the candidate matched via an alias pattern.</summary>
    public bool MatchedByAlias { get; internal set; }

    /// <summary>The alias patterns that matched.</summary>
    public List<string> MatchedPatterns { get; } = [];
}
