using System;
using System.Text.Json;
using FinanceManager.Shared.Dtos.Statements;
using Xunit;

namespace FinanceManager.Tests.Dtos;

/// <summary>
/// Backward-compatibility proof of the additive <see cref="StatementDraftEntryDto.IsContactManual"/>
/// transport: payloads without the new property (as produced before the extension) still deserialize
/// with the safe default <c>false</c>, and the property roundtrips through the camel-case JSON transport.
/// </summary>
public sealed class StatementDraftEntryDtoSerializationTests
{
    private static readonly JsonSerializerOptions CamelCase = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static StatementDraftEntryDto Entry(bool isContactManual)
        => new(Guid.NewGuid(), 1, new DateTime(2025, 12, 2), null, -19.99m, "EUR",
            "subject", "recipient", "description", false, false,
            StatementDraftEntryStatus.Open, Guid.NewGuid(), null, false, null, null, null, null, null, null,
            IsContactManual: isContactManual);

    /// <summary>
    /// A legacy payload without the isContactManual property deserializes with the default value false —
    /// pre-rollout assignments are never retroactively frozen as manual.
    /// </summary>
    [Fact]
    public void Deserialize_LegacyPayloadWithoutIsContactManual_DefaultsFalse()
    {
        var template = Entry(isContactManual: true);
        var json = JsonSerializer.Serialize(template, CamelCase);
        var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.TryGetProperty("isContactManual", out _));
        // remove the additive property to simulate the pre-extension payload
        var legacyJson = json.Replace(",\"isContactManual\":true", string.Empty);
        Assert.DoesNotContain("isContactManual", legacyJson);

        var dto = JsonSerializer.Deserialize<StatementDraftEntryDto>(legacyJson, CamelCase);

        Assert.NotNull(dto);
        Assert.False(dto!.IsContactManual);
        Assert.Equal(template.Id, dto.Id);
        Assert.Equal(template.ContactId, dto.ContactId);
    }

    /// <summary>
    /// The manual provenance survives a camel-case serialization roundtrip in both states.
    /// </summary>
    [Fact]
    public void Roundtrip_IsContactManual_Preserved()
    {
        foreach (var manual in new[] { true, false })
        {
            var original = Entry(manual);

            var json = JsonSerializer.Serialize(original, CamelCase);
            var dto = JsonSerializer.Deserialize<StatementDraftEntryDto>(json, CamelCase);

            Assert.NotNull(dto);
            Assert.Equal(manual, dto!.IsContactManual);
        }
    }
}
