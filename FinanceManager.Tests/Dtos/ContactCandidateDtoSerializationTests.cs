using System;
using System.Text.Json;
using FinanceManager.Shared.Dtos.Contacts;
using Xunit;

namespace FinanceManager.Tests.Dtos;

/// <summary>
/// Backward-compatibility proof of the extended <see cref="ContactCandidateDto"/>: payloads without
/// the additive distinguishing properties (as produced before the extension) still deserialize,
/// and the new properties roundtrip through the camel-case JSON transport.
/// </summary>
public sealed class ContactCandidateDtoSerializationTests
{
    private static readonly JsonSerializerOptions CamelCase = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>
    /// A legacy payload with only id and name deserializes with the default values of the additive properties.
    /// </summary>
    [Fact]
    public void Deserialize_LegacyPayloadWithoutDetailFields_Succeeds()
    {
        var id = Guid.NewGuid();
        var json = $"{{\"contactId\":\"{id}\",\"name\":\"Otto\"}}";

        var dto = JsonSerializer.Deserialize<ContactCandidateDto>(json, CamelCase);

        Assert.NotNull(dto);
        Assert.Equal(id, dto!.ContactId);
        Assert.Equal("Otto", dto.Name);
        Assert.Null(dto.Type);
        Assert.Null(dto.CategoryName);
        Assert.Null(dto.Description);
        Assert.False(dto.MatchedByName);
        Assert.False(dto.MatchedByAlias);
        Assert.Null(dto.MatchedPatterns);
    }

    /// <summary>
    /// The full set of additive properties survives a camel-case serialization roundtrip.
    /// </summary>
    [Fact]
    public void Roundtrip_FullPayload_PreservesDetailFields()
    {
        var original = new ContactCandidateDto(
            Guid.NewGuid(),
            "Otto",
            ContactType.Organization,
            "Spiele",
            "Verein",
            true,
            true,
            new[] { "otto*", "verein?" });

        var json = JsonSerializer.Serialize(original, CamelCase);
        var dto = JsonSerializer.Deserialize<ContactCandidateDto>(json, CamelCase);

        Assert.NotNull(dto);
        Assert.Equal(original.ContactId, dto!.ContactId);
        Assert.Equal(ContactType.Organization, dto.Type);
        Assert.Equal("Spiele", dto.CategoryName);
        Assert.Equal("Verein", dto.Description);
        Assert.True(dto.MatchedByName);
        Assert.True(dto.MatchedByAlias);
        Assert.Equal(new[] { "otto*", "verein?" }, dto.MatchedPatterns);
    }
}
