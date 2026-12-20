using FinanceManager.Domain.Postings;

namespace FinanceManager.Tests.Postings;

/// <summary>
/// Covers the reference invariant of the <see cref="Posting"/> entity: at least one of the four
/// target references (<see cref="Posting.AccountId"/>, <see cref="Posting.ContactId"/>,
/// <see cref="Posting.SavingsPlanId"/>, <see cref="Posting.SecurityId"/>) must be set.
/// The guard lives in the full constructor that all overloads delegate to.
/// </summary>
public sealed class PostingReferenceInvariantTests
{
    /// <summary>
    /// Creating a posting without any target reference throws an <see cref="ArgumentException"/>
    /// on the main constructor path and on the delegating overloads.
    /// </summary>
    [Fact]
    public void Constructor_Throws_WhenAllReferencesAreNull()
    {
        var bookingDate = new DateTime(2025, 1, 15);

        var actMain = () => new Posting(
            sourceId: Guid.NewGuid(),
            kind: PostingKind.Bank,
            accountId: null,
            contactId: null,
            savingsPlanId: null,
            securityId: null,
            bookingDate: bookingDate,
            valutaDate: bookingDate,
            amount: 100m,
            subject: null,
            recipientName: null,
            description: null,
            securitySubType: null,
            quantity: null);
        Assert.ThrowsAny<ArgumentException>(actMain);

        var actBasic = () => new Posting(Guid.NewGuid(), PostingKind.Bank, null, null, null, null, bookingDate, 100m);
        Assert.ThrowsAny<ArgumentException>(actBasic);

        var actDetailed = () => new Posting(Guid.NewGuid(), PostingKind.Bank, null, null, null, null, bookingDate, 100m, null, null, null, null);
        Assert.ThrowsAny<ArgumentException>(actDetailed);

        var actWithQuantity = () => new Posting(Guid.NewGuid(), PostingKind.Bank, null, null, null, null, bookingDate, 100m, null, null, null, null, 1m);
        Assert.ThrowsAny<ArgumentException>(actWithQuantity);

        var actWithValuta = () => new Posting(Guid.NewGuid(), PostingKind.Bank, null, null, null, null, bookingDate, bookingDate, 100m, null, null, null, null);
        Assert.ThrowsAny<ArgumentException>(actWithValuta);
    }

    /// <summary>
    /// Creating a posting succeeds when exactly one of the four target references is set.
    /// </summary>
    /// <param name="accountId">The account id to set, or <c>null</c>.</param>
    /// <param name="contactId">The contact id to set, or <c>null</c>.</param>
    /// <param name="savingsPlanId">The savings plan id to set, or <c>null</c>.</param>
    /// <param name="securityId">The security id to set, or <c>null</c>.</param>
    [Theory]
    [MemberData(nameof(SingleReferenceCases))]
    public void Constructor_Succeeds_WhenExactlyOneReferenceSet(Guid? accountId, Guid? contactId, Guid? savingsPlanId, Guid? securityId)
    {
        var posting = new Posting(
            sourceId: Guid.NewGuid(),
            kind: PostingKind.Bank,
            accountId: accountId,
            contactId: contactId,
            savingsPlanId: savingsPlanId,
            securityId: securityId,
            bookingDate: new DateTime(2025, 1, 15),
            amount: 100m);

        Assert.Equal(accountId, posting.AccountId);
        Assert.Equal(contactId, posting.ContactId);
        Assert.Equal(savingsPlanId, posting.SavingsPlanId);
        Assert.Equal(securityId, posting.SecurityId);
    }

    /// <summary>
    /// The four combinations in which exactly one target reference carries a value.
    /// </summary>
    /// <returns>Rows of <c>accountId</c>, <c>contactId</c>, <c>savingsPlanId</c>, <c>securityId</c> with exactly one non-null value.</returns>
    public static IEnumerable<object?[]> SingleReferenceCases()
    {
        yield return new object?[] { Guid.Parse("680775c7-3976-442b-87bb-a3b969f86cb6"), null, null, null };
        yield return new object?[] { null, Guid.Parse("8d816a22-113f-4cbb-9a96-7dbf3bb9052f"), null, null };
        yield return new object?[] { null, null, Guid.Parse("a2ccd95a-2373-4438-9932-820238fb7e7d"), null };
        yield return new object?[] { null, null, null, Guid.Parse("107a92d4-3537-4fbb-95ab-dc484aa2c990") };
    }

    /// <summary>
    /// Creating a posting with several or all four target references set is allowed;
    /// the invariant is "at least one", not "exactly one".
    /// </summary>
    [Fact]
    public void Constructor_Succeeds_WhenMultipleReferencesSet()
    {
        var accountId = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var savingsPlanId = Guid.NewGuid();
        var securityId = Guid.NewGuid();

        var allReferences = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, contactId, savingsPlanId, securityId, new DateTime(2025, 1, 15), 100m);
        Assert.Equal(accountId, allReferences.AccountId);
        Assert.Equal(contactId, allReferences.ContactId);
        Assert.Equal(savingsPlanId, allReferences.SavingsPlanId);
        Assert.Equal(securityId, allReferences.SecurityId);

        var twoReferences = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, contactId, null, null, new DateTime(2025, 1, 15), 50m);
        Assert.Equal(accountId, twoReferences.AccountId);
        Assert.Equal(contactId, twoReferences.ContactId);
        Assert.Null(twoReferences.SavingsPlanId);
        Assert.Null(twoReferences.SecurityId);
    }
}
