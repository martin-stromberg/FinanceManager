using Bunit;
using Microsoft.AspNetCore.Components;
using FinanceManager.Shared.Dtos.Portfolio;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Web.Components.Pages.Portfolio;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using static FinanceManager.Tests.TestHelpers.CultureTestHelper;
using WebPages = FinanceManager.Web.Pages;

namespace FinanceManager.Tests.Web.Components.Pages.Portfolio;

/// <summary>
/// Tests for <see cref="PortfolioDataQualityNotice"/>'s display states (nothing, neutral info
/// line, warning table, both together) and the behaviour that composes the panel's content: relative
/// security link with a back-navigation target, exact explanation wording per inconsistency kind, and
/// which explanations are shown together.
/// </summary>
public sealed class PortfolioDataQualityNoticeTests : BunitContext
{
    private const string ExplainExcludedRemainEffectiveSentence =
        "Postings from incomplete or contradictory reversals remain effective in the calculation.";

    private static readonly string[] ExplainUnmatchedSentences =
    [
        "Reversals without a link are not matched or offset automatically.",
        "Negative reversal quantities keep their sign and can make holdings negative.",
        "Correct or link the postings to achieve the intended economic correction."
    ];

    private IRenderedComponent<PortfolioDataQualityNotice> RenderNotice(
        PortfolioDataQualityDto data, Action<NavigationManager>? beforeRender = null)
    {
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<WebPages>), new PagesStringLocalizer());
        if (beforeRender is not null)
        {
            beforeRender(Services.GetRequiredService<NavigationManager>());
        }

        return Render<PortfolioDataQualityNotice>(builder => builder.Add(c => c.Data, data));
    }

    /// <summary>Without any eliminated pair or inconsistency, the component renders nothing at all.</summary>
    [Fact]
    public void Render_ShouldShowNothing_WhenNoFindingsExist()
    {
        WithInvariantCulture(() =>
        {
            var cut = RenderNotice(new PortfolioDataQualityDto([], []));

            Assert.Equal(string.Empty, cut.Markup.Trim());
        });
    }

    /// <summary>With only eliminated pairs and no inconsistency, a neutral info line is shown, not the warning table.</summary>
    [Fact]
    public void Render_ShouldShowInfoOnly_WhenOnlyPairsWereEliminated()
    {
        WithInvariantCulture(() =>
        {
            var data = new PortfolioDataQualityDto([new PortfolioEliminatedReversalCountDto(SecurityPostingSubType.Buy, 2)], []);

            var cut = RenderNotice(data);

            Assert.NotNull(cut.Find(".portfolio-data-quality-notice.info"));
            Assert.Empty(cut.FindAll(".portfolio-data-quality-table"));
            Assert.Contains("Buy: 2", cut.Markup);
        });
    }

    /// <summary>With at least one inconsistency, a warning with the findings table is shown, even when pairs were also eliminated.
    /// The neutral info line about the eliminated pairs stays visible alongside the warning (usability-review fix: the two
    /// displays are independent of each other, not mutually exclusive).</summary>
    [Fact]
    public void Render_ShouldShowWarningTable_WhenInconsistenciesExist()
    {
        WithInvariantCulture(() =>
        {
            var securityId = Guid.NewGuid();
            var data = new PortfolioDataQualityDto(
                [new PortfolioEliminatedReversalCountDto(SecurityPostingSubType.Buy, 1)],
                [new PortfolioDataInconsistencyDto(securityId, "Security A", SecurityDataInconsistencyKind.UnlinkedReversal, 3,
                    new DateTime(2025, 1, 1), new DateTime(2025, 1, 10))]);

            var cut = RenderNotice(data);

            Assert.NotNull(cut.Find(".portfolio-data-quality-notice.warning"));
            Assert.NotNull(cut.Find(".portfolio-data-quality-table"));
            var row = cut.Find(".portfolio-data-quality-table tbody tr");
            Assert.Contains("Security A", row.TextContent);
            Assert.Contains("3", row.TextContent);
            Assert.Contains("Remains effective", row.TextContent);

            Assert.NotNull(cut.Find(".portfolio-data-quality-notice.info"));
            Assert.Contains("Buy: 1", cut.Markup);
        });
    }

    /// <summary>The security name in the findings table is a relative link to its detail page, carrying the current
    /// report URL (including its own query string) as a <c>?back=</c> target (usability-review fix) so the user
    /// can return to the exact report they came from.</summary>
    [Fact]
    public void Render_ShouldLinkSecurityRelatively_WhenInconsistenciesExist()
    {
        WithInvariantCulture(() =>
        {
            var securityId = Guid.NewGuid();
            var data = new PortfolioDataQualityDto(
                [],
                [new PortfolioDataInconsistencyDto(securityId, "Security A", SecurityDataInconsistencyKind.UnlinkedReversal, 1,
                    new DateTime(2025, 1, 1), new DateTime(2025, 1, 1))]);

            var cut = RenderNotice(data, nav => nav.NavigateTo("card/portfolio/analysis-report?period=year"));

            var link = cut.Find(".portfolio-data-quality-table a");
            var href = link.GetAttribute("href");
            var expectedBack = Uri.EscapeDataString("card/portfolio/analysis-report?period=year");
            Assert.Equal($"card/securities/{securityId}?back={expectedBack}", href);
        });
    }

    /// <summary>When a phantom position is the only finding, the warning table (not the info line) is shown with one
    /// row listing its exact count and both date boundaries, and only the phantom explanation text is present, in
    /// the given culture.</summary>
    /// <param name="culture">The UI culture to pin while rendering and asserting on the localized text.</param>
    /// <param name="expectedPhantomText">The expected exact wording of the phantom explanation for <paramref name="culture"/>.</param>
    [Theory]
    [InlineData("de-DE", "Phantomposition: Rechnerisch ist kein Bestand mehr vorhanden, obwohl einzelne Käufe noch offen sind. Anzahl und Zeitraum beziehen sich auf diese offenen Käufe. Das Wertpapier erscheint nicht als Position und nicht im investierten Kapital; alle wirksamen Buchungen zählen weiterhin in Renditen, Einzahlungen, Dividenden und realisierten Gewinnen.")]
    [InlineData("en-US", "Phantom position: No holdings remain by calculation, although some purchases are still open. Count and period refer to these open purchases. The security is not shown as a position or in invested capital; all effective postings still count towards returns, deposits, dividends and realized gains.")]
    public void Render_ShouldShowExactPhantomText_WhenPhantomPositionIsOnlyFinding(string culture, string expectedPhantomText)
    {
        WithCulture(culture, () =>
        {
            var firstDate = new DateTime(2025, 1, 2);
            var lastDate = new DateTime(2025, 1, 3);
            var data = new PortfolioDataQualityDto(
                [],
                [new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security A", SecurityDataInconsistencyKind.PhantomPosition, 2,
                    firstDate, lastDate)]);

            var cut = RenderNotice(data);

            Assert.NotNull(cut.Find(".portfolio-data-quality-notice.warning"));
            var row = cut.Find(".portfolio-data-quality-table tbody tr");
            var cells = row.QuerySelectorAll("td");
            Assert.Equal("2", cells[2].TextContent.Trim());
            Assert.Equal($"{firstDate:d} - {lastDate:d}", cells[4].TextContent.Trim());

            cut.Find(".kpi-info-btn").Click();
            Assert.Contains(expectedPhantomText, cut.Markup);
            Assert.Single(cut.FindAll(".kpi-explanation-body p"));
        });
    }

    /// <summary>With only <see cref="SecurityDataInconsistencyKind.CounterpartMismatch"/>, only <c>Explain_Excluded</c>
    /// is shown, including the canonical sentence that inconsistent postings remain effective.</summary>
    [Fact]
    public void Render_ShouldShowOnlyMatchingExplanations_WhenOnlyMismatchExists()
    {
        WithCulture("en-US", () =>
        {
            var data = new PortfolioDataQualityDto(
                [],
                [new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security A", SecurityDataInconsistencyKind.CounterpartMismatch, 2,
                    new DateTime(2025, 1, 1), new DateTime(2025, 1, 2))]);
            var cut = RenderNotice(data);

            cut.Find(".kpi-info-btn").Click();

            Assert.Contains("Postings from incomplete or contradictory reversals", cut.Markup);
            Assert.Contains(ExplainExcludedRemainEffectiveSentence, cut.Markup);
            Assert.DoesNotContain("Reversals without a link", cut.Markup);
            Assert.DoesNotContain("Phantom position:", cut.Markup);
        });
    }

    /// <summary>An anomalous complete pair is visibly separated from effective remnants: the table marks it
    /// as not effective, the summary does not claim that it remains effective, and the pair-specific explanation is shown.</summary>
    [Fact]
    public void Render_ShouldDistinguishEliminatedAnomalousPair_FromEffectiveRemainder()
    {
        WithCulture("en-US", () =>
        {
            var data = new PortfolioDataQualityDto(
                [new PortfolioEliminatedReversalCountDto(SecurityPostingSubType.Buy, 1)],
                [new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security A", SecurityDataInconsistencyKind.CounterpartMismatch, 2,
                    new DateTime(2025, 1, 1), new DateTime(2025, 1, 2), RemainsEffective: false)]);
            var cut = RenderNotice(data);

            var row = cut.Find(".portfolio-data-quality-table tbody tr");
            Assert.Contains("Not effective", row.TextContent);
            Assert.Contains("were not included in the calculation", cut.Markup);
            Assert.DoesNotContain("They remain effective in the calculation", cut.Markup);

            cut.Find(".kpi-info-btn").Click();

            Assert.Contains("Fully linked reversal pairs are eliminated", cut.Markup);
            Assert.DoesNotContain("Postings from incomplete or contradictory reversals", cut.Markup);
        });
    }

    /// <summary>With <see cref="SecurityDataInconsistencyKind.UnlinkedReversal"/>, both <c>Explain_Excluded</c>
    /// and all three canonical sentences of <c>Explain_Unmatched</c> are shown together,
    /// but not the phantom explanation or the removed partial-trim hint.</summary>
    [Fact]
    public void Render_ShouldShowOnlyMatchingExplanations_WhenOnlyUnlinkedReversalExists()
    {
        WithCulture("en-US", () =>
        {
            var data = new PortfolioDataQualityDto(
                [],
                [new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security A", SecurityDataInconsistencyKind.UnlinkedReversal, 2,
                    new DateTime(2025, 1, 1), new DateTime(2025, 1, 2))]);
            var cut = RenderNotice(data);

            cut.Find(".kpi-info-btn").Click();

            Assert.Contains("Postings from incomplete or contradictory reversals", cut.Markup);
            Assert.Contains(ExplainExcludedRemainEffectiveSentence, cut.Markup);
            foreach (var sentence in ExplainUnmatchedSentences)
            {
                Assert.Contains(sentence, cut.Markup);
            }
            Assert.DoesNotContain("Phantom position:", cut.Markup);
            Assert.DoesNotContain("only part of a purchase is excluded", cut.Markup);
        });
    }

    /// <summary>With an <see cref="SecurityDataInconsistencyKind.UnlinkedReversal"/> and a
    /// <see cref="SecurityDataInconsistencyKind.PhantomPosition"/> finding mixed for the same security, two
    /// table rows are shown and all three matching explanation texts appear together.</summary>
    [Fact]
    public void Render_ShouldShowAllMatchingExplanationsWithTwoRows_WhenUnlinkedReversalAndPhantomAreMixed()
    {
        WithCulture("en-US", () =>
        {
            var securityId = Guid.NewGuid();
            var data = new PortfolioDataQualityDto(
                [],
                [
                    new PortfolioDataInconsistencyDto(securityId, "Security A", SecurityDataInconsistencyKind.UnlinkedReversal, 2,
                        new DateTime(2025, 1, 1), new DateTime(2025, 1, 2)),
                    new PortfolioDataInconsistencyDto(securityId, "Security A", SecurityDataInconsistencyKind.PhantomPosition, 1,
                        new DateTime(2025, 1, 3), new DateTime(2025, 1, 3))
                ]);
            var cut = RenderNotice(data);

            var rows = cut.FindAll(".portfolio-data-quality-table tbody tr");
            Assert.Equal(2, rows.Count);

            cut.Find(".kpi-info-btn").Click();

            Assert.Contains("Postings from incomplete or contradictory reversals", cut.Markup);
            Assert.Contains("Reversals without a link", cut.Markup);
            Assert.Contains("Phantom position:", cut.Markup);
        });
    }

    /// <summary>With two different inconsistency kinds present, each kind's glossary sentence in the info panel
    /// is prefixed by its own label (usability-review fix) so the reader does not have to guess which sentence
    /// belongs to which row in the findings table.</summary>
    [Fact]
    public void Render_ShouldPrefixGlossarySentenceWithKindLabel_WhenMultipleKindsExist()
    {
        WithCulture("en-US", () =>
        {
            var data = new PortfolioDataQualityDto(
                [],
                [
                    new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security A", SecurityDataInconsistencyKind.CounterpartMissing, 1,
                        new DateTime(2025, 1, 1), new DateTime(2025, 1, 1)),
                    new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security B", SecurityDataInconsistencyKind.CounterpartNotLinkedBack, 2,
                        new DateTime(2025, 1, 2), new DateTime(2025, 1, 3))
                ]);
            var cut = RenderNotice(data);

            cut.Find(".kpi-info-btn").Click();

            var glossaryTexts = cut.FindAll(".kpi-explanation-body p").Select(p => p.TextContent).ToList();
            Assert.Contains("Counterpart missing: This posting is missing its matching reversal or original posting; it remains effective.", glossaryTexts);
            Assert.Contains("One-sided reversal link: Only one of the two postings references the other; both postings remain effective.", glossaryTexts);
        });
    }

    /// <summary>When a phantom position is the only finding, the short summary sentence is the phantom-specific
    /// one, not the general "could not be matched" summary.</summary>
    [Fact]
    public void Render_ShouldShowPhantomOnlySummary_WhenPhantomPositionIsOnlyFinding()
    {
        WithCulture("en-US", () =>
        {
            var data = new PortfolioDataQualityDto(
                [],
                [new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security A", SecurityDataInconsistencyKind.PhantomPosition, 1,
                    new DateTime(2025, 1, 1), new DateTime(2025, 1, 1))]);

            var cut = RenderNotice(data);

            Assert.Contains("no holdings remain by calculation even though some purchases are still open", cut.Markup);
            Assert.DoesNotContain("could not be matched unambiguously", cut.Markup);
        });
    }

    /// <summary>When a non-phantom inconsistency kind exists (even together with a phantom position), the general
    /// "could not be matched" summary is shown, not the phantom-only summary.</summary>
    [Fact]
    public void Render_ShouldShowGeneralSummary_WhenAnyNonPhantomKindExists()
    {
        WithCulture("en-US", () =>
        {
            var data = new PortfolioDataQualityDto(
                [],
                [new PortfolioDataInconsistencyDto(Guid.NewGuid(), "Security A", SecurityDataInconsistencyKind.UnlinkedReversal, 1,
                    new DateTime(2025, 1, 1), new DateTime(2025, 1, 1))]);

            var cut = RenderNotice(data);

            Assert.Contains("could not be matched unambiguously", cut.Markup);
            Assert.DoesNotContain("no holdings remain by calculation even though some purchases are still open", cut.Markup);
        });
    }
}
