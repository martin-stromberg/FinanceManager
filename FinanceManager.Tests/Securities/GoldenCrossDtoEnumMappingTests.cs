using FinanceManager.Application.Securities.GoldenCross;
using FinanceManager.Domain.Securities;
using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Tests.Securities;

/// <summary>
/// Guards the int-based enum mapping used by <c>GoldenCrossService</c>: every domain enum member
/// must exist in the corresponding API DTO enum with the same numeric value and name.
/// </summary>
public sealed class GoldenCrossDtoEnumMappingTests
{
    /// <summary>Domain and DTO entry scenario enums are kept in lockstep.</summary>
    /// <param name="domain">Domain enum value.</param>
    /// <param name="expected">Expected DTO enum value.</param>
    [Theory]
    [InlineData(GoldenCrossEntryScenario.Early, GoldenCrossEntryScenarioDto.Early)]
    [InlineData(GoldenCrossEntryScenario.Average, GoldenCrossEntryScenarioDto.Average)]
    [InlineData(GoldenCrossEntryScenario.Late, GoldenCrossEntryScenarioDto.Late)]
    public void EntryScenario_MapsToSameNamedDtoValue(GoldenCrossEntryScenario domain, GoldenCrossEntryScenarioDto expected)
    {
        Assert.Equal(expected, ((GoldenCrossEntryScenarioDto)(int)domain));
    }

    /// <summary>Domain and DTO window status enums are kept in lockstep.</summary>
    /// <param name="domain">Domain enum value.</param>
    /// <param name="expected">Expected DTO enum value.</param>
    [Theory]
    [InlineData(GoldenCrossWindowStatus.Upcoming, GoldenCrossWindowStatusDto.Upcoming)]
    [InlineData(GoldenCrossWindowStatus.Open, GoldenCrossWindowStatusDto.Open)]
    [InlineData(GoldenCrossWindowStatus.Closed, GoldenCrossWindowStatusDto.Closed)]
    public void WindowStatus_MapsToSameNamedDtoValue(GoldenCrossWindowStatus domain, GoldenCrossWindowStatusDto expected)
    {
        Assert.Equal(expected, ((GoldenCrossWindowStatusDto)(int)domain));
    }

    /// <summary>Domain and DTO retest status enums are kept in lockstep.</summary>
    /// <param name="domain">Domain enum value.</param>
    /// <param name="expected">Expected DTO enum value.</param>
    [Theory]
    [InlineData(GoldenCrossRetestStatus.None, GoldenCrossRetestStatusDto.None)]
    [InlineData(GoldenCrossRetestStatus.InProgress, GoldenCrossRetestStatusDto.InProgress)]
    [InlineData(GoldenCrossRetestStatus.Successful, GoldenCrossRetestStatusDto.Successful)]
    [InlineData(GoldenCrossRetestStatus.Failed, GoldenCrossRetestStatusDto.Failed)]
    public void RetestStatus_MapsToSameNamedDtoValue(GoldenCrossRetestStatus domain, GoldenCrossRetestStatusDto expected)
    {
        Assert.Equal(expected, ((GoldenCrossRetestStatusDto)(int)domain));
    }

    /// <summary>Domain and DTO line enums are kept in lockstep.</summary>
    /// <param name="domain">Domain enum value.</param>
    /// <param name="expected">Expected DTO enum value.</param>
    [Theory]
    [InlineData(GoldenCrossLine.Short, GoldenCrossLineDto.Short)]
    [InlineData(GoldenCrossLine.Long, GoldenCrossLineDto.Long)]
    public void Line_MapsToSameNamedDtoValue(GoldenCrossLine domain, GoldenCrossLineDto expected)
    {
        Assert.Equal(expected, ((GoldenCrossLineDto)(int)domain));
    }

    /// <summary>Domain and DTO trend structure enums are kept in lockstep.</summary>
    /// <param name="domain">Domain enum value.</param>
    /// <param name="expected">Expected DTO enum value.</param>
    [Theory]
    [InlineData(GoldenCrossTrendStructure.Unknown, GoldenCrossTrendStructureDto.Unknown)]
    [InlineData(GoldenCrossTrendStructure.StableUptrend, GoldenCrossTrendStructureDto.StableUptrend)]
    [InlineData(GoldenCrossTrendStructure.WeakUptrend, GoldenCrossTrendStructureDto.WeakUptrend)]
    [InlineData(GoldenCrossTrendStructure.Sideways, GoldenCrossTrendStructureDto.Sideways)]
    public void TrendStructure_MapsToSameNamedDtoValue(GoldenCrossTrendStructure domain, GoldenCrossTrendStructureDto expected)
    {
        Assert.Equal(expected, ((GoldenCrossTrendStructureDto)(int)domain));
    }

    /// <summary>Domain and DTO phase enums are kept in lockstep.</summary>
    /// <param name="domain">Domain enum value.</param>
    /// <param name="expected">Expected DTO enum value.</param>
    [Theory]
    [InlineData(GoldenCrossPhase.InsufficientData, GoldenCrossPhaseDto.InsufficientData)]
    [InlineData(GoldenCrossPhase.Far, GoldenCrossPhaseDto.Far)]
    [InlineData(GoldenCrossPhase.Approaching, GoldenCrossPhaseDto.Approaching)]
    [InlineData(GoldenCrossPhase.Crossed, GoldenCrossPhaseDto.Crossed)]
    public void Phase_MapsToSameNamedDtoValue(GoldenCrossPhase domain, GoldenCrossPhaseDto expected)
    {
        Assert.Equal(expected, ((GoldenCrossPhaseDto)(int)domain));
    }

    /// <summary>Each domain enum has exactly as many members as its DTO counterpart.</summary>
    [Fact]
    public void DomainAndDtoEnums_HaveMatchingMemberCounts()
    {
        Assert.Equal(Enum.GetValues<GoldenCrossEntryScenarioDto>().Length, (Enum.GetValues<GoldenCrossEntryScenario>()).Count());
        Assert.Equal(Enum.GetValues<GoldenCrossWindowStatusDto>().Length, (Enum.GetValues<GoldenCrossWindowStatus>()).Count());
        Assert.Equal(Enum.GetValues<GoldenCrossRetestStatusDto>().Length, (Enum.GetValues<GoldenCrossRetestStatus>()).Count());
        Assert.Equal(Enum.GetValues<GoldenCrossLineDto>().Length, (Enum.GetValues<GoldenCrossLine>()).Count());
        Assert.Equal(Enum.GetValues<GoldenCrossTrendStructureDto>().Length, (Enum.GetValues<GoldenCrossTrendStructure>()).Count());
        Assert.Equal(Enum.GetValues<GoldenCrossPhaseDto>().Length, (Enum.GetValues<GoldenCrossPhase>()).Count());
    }
}
