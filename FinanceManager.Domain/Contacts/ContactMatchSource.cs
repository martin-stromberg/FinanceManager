using FinanceManager.Shared.Dtos.Contacts;

namespace FinanceManager.Domain.Contacts;

/// <summary>
/// Owner-agnostic, already owner-filtered input of a contact for the pure <see cref="ContactMatcher"/>.
/// </summary>
public sealed class ContactMatchSource
{
    /// <summary>
    /// Maps contact entities to match sources, resolving the alias patterns per contact through
    /// the given selector (<c>null</c> when the contact owns no aliases).
    /// </summary>
    /// <param name="contacts">Already owner-filtered contacts.</param>
    /// <param name="aliasSelector">Resolves the alias patterns of a contact; may return <c>null</c>.</param>
    /// <returns>The match sources in input order.</returns>
    public static List<ContactMatchSource> CreateMany(
        IEnumerable<Contact> contacts,
        Func<Contact, IReadOnlyList<string>?> aliasSelector)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(aliasSelector);
        return contacts
            .Select(c => new ContactMatchSource(c.Id, c.Name, c.Type, c.IsPaymentIntermediary, aliasSelector(c)))
            .ToList();
    }

    /// <summary>
    /// Maps contact DTOs to match sources, resolving the alias patterns per contact through
    /// the given selector (<c>null</c> when the contact owns no aliases).
    /// </summary>
    /// <param name="contacts">Already owner-filtered contact DTOs.</param>
    /// <param name="aliasSelector">Resolves the alias patterns of a contact; may return <c>null</c>.</param>
    /// <returns>The match sources in input order.</returns>
    public static List<ContactMatchSource> CreateMany(
        IEnumerable<ContactDto> contacts,
        Func<ContactDto, IReadOnlyList<string>?> aliasSelector)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(aliasSelector);
        return contacts
            .Select(c => new ContactMatchSource(c.Id, c.Name, c.Type, c.IsPaymentIntermediary, aliasSelector(c)))
            .ToList();
    }

    /// <summary>
    /// Creates a new match source.
    /// </summary>
    /// <param name="contactId">Contact identifier.</param>
    /// <param name="name">Display name of the contact.</param>
    /// <param name="type">Contact type.</param>
    /// <param name="isPaymentIntermediary">Whether the contact is a payment intermediary.</param>
    /// <param name="aliasPatterns">Alias wildcard patterns of the contact.</param>
    public ContactMatchSource(Guid contactId, string name, ContactType type, bool isPaymentIntermediary, IReadOnlyList<string>? aliasPatterns = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ContactId = contactId;
        Name = name;
        Type = type;
        IsPaymentIntermediary = isPaymentIntermediary;
        AliasPatterns = aliasPatterns ?? Array.Empty<string>();
    }

    /// <summary>Contact identifier.</summary>
    public Guid ContactId { get; }

    /// <summary>Display name of the contact.</summary>
    public string Name { get; }

    /// <summary>Contact type.</summary>
    public ContactType Type { get; }

    /// <summary>Whether the contact is a payment intermediary.</summary>
    public bool IsPaymentIntermediary { get; }

    /// <summary>Alias wildcard patterns of the contact.</summary>
    public IReadOnlyList<string> AliasPatterns { get; }
}
