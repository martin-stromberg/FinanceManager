using System.Diagnostics;
using System.Text.Json;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Shared.Dtos.Users;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Optional browser/API load measurement of the integrity monitor (task 174). The test is inert in
/// the normal E2E suite and runs only with <c>FM_E2E_PERFORMANCE=1</c>. It seeds the plan stock of two
/// users with twenty accounts each and exactly 50,000 postings in total, then writes a versioned JSON
/// artifact with 30 user-perceived navigations of home, account list and account card per mode,
/// 200 real draft bookings with disabled and continuously active monitor, reconciliation-overlap
/// diagnostics and five restart-to-health measurements.
/// <para>
/// Regression assertions become active when <c>FM_E2E_BASELINE_RESULTS</c> points to the artifact
/// produced by the same copied measurement in a temporary worktree of baseline commit
/// <c>17b47cfdad</c>. The baseline commit predates this test by design; copying the test file and its
/// compile-time dependencies into that worktree is the documented measurement procedure, while this
/// repository only carries the measurement implementation.
/// </para>
/// <para>
/// The baseline worktree contains no reconciliation execution at all — the reconciliation is the
/// product change under measurement. The overlap and capture assertions of the reconciliation mode
/// are therefore impossible to satisfy there, although the baseline artifact itself is complete and
/// valid. Running the measurement with <c>FM_E2E_BASELINE_MODE=1</c> marks exactly this baseline
/// context: the four overlap/capture assertions are skipped, while every artifact write, every
/// write-probe budget and every regression comparison stays unchanged. The flag is deliberately
/// explicit and external (never auto-detected), so no accident can silently disable the hard final
/// proof: a final measurement must run without the flag and continues to enforce the real overlap.
/// </para>
/// </summary>
public sealed class AccountIntegrityLoadMeasurementTests
{
    private const int UserCount = 2;
    private const int AccountsPerUser = 20;
    private const int TotalPostingCount = 50_000;
    private const int PostingsPerAccount = TotalPostingCount / (UserCount * AccountsPerUser);

    // Additional consistent postings seeded only for the reconciliation-overlap measurement (after
    // all comparative monitor modes are done). The plan stock of 50,000 postings scans in about a
    // second, so the reconciliation reliably finished before the page measurement even started
    // (final artifact of the first implementation: RunningObservedBeforeMeasurement=false). The
    // extra volume makes the correction/verification scan workload large enough for a verifiable
    // overlap without any artificial product-side slowdown.
    private const int ReconciliationExtraPostingsPerAccount = 20_000;
    private const int MinimumOverlappingPageSamples = 5;
    private const int RouteSampleCount = 30;
    private const int BookingSampleCount = 200;
    private const string Password = "PerfUser1!";

    private static readonly IReadOnlyDictionary<string, string> WaitingMonitor = new Dictionary<string, string>
    {
        ["Workers__AccountIntegrityMonitor__Enabled"] = "true",
        ["Workers__AccountIntegrityMonitor__InitialDelaySeconds"] = "3600",
        ["Workers__AccountIntegrityMonitor__IntervalSeconds"] = "3600",
        ["Workers__AccountIntegrityMonitor__ConfirmationDelaySeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__StallToleranceSeconds"] = "7200"
    };

    private static readonly IReadOnlyDictionary<string, string> ActiveMonitor = new Dictionary<string, string>
    {
        ["Workers__AccountIntegrityMonitor__Enabled"] = "true",
        ["Workers__AccountIntegrityMonitor__InitialDelaySeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__IntervalSeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__ConfirmationDelaySeconds"] = "1",
        ["Workers__AccountIntegrityMonitor__StallToleranceSeconds"] = "30"
    };

    /// <summary>
    /// Executes the complete opt-in measurement. Without the explicit performance environment flag the
    /// method returns before creating even a fixture, so normal suite ordering and runtime stay unchanged.
    /// </summary>
    [Fact]
    public async Task LoadMeasurement_ShouldCaptureModes_AndEnforceBaselineLimitsWhenProvided()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("FM_E2E_PERFORMANCE"), "1", StringComparison.Ordinal))
        {
            return;
        }

        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new PlaywrightWebAppFixture();
        await fixture.InitializeAsync();
        var data = await SeedPerformanceStockAsync(fixture.DatabasePath, ct);

        await using var apiSession = await CreateApiSessionAsync(fixture, data.PrimaryUsername, ct);
        var artifact = new PerformanceArtifact
        {
            CreatedUtc = DateTime.UtcNow,
            // The engine is part of the measurement evidence: browser-side navigation timings are
            // engine-dependent, so an artifact produced through the configurable PLAYWRIGHT_BROWSER_ENGINE
            // fallback (e.g. Firefox on a host with a broken Chromium frame pipeline) must never be
            // misread as an Edge/Chromium measurement. Baseline and final artifacts are comparable
            // only within the same engine; the regression comparison asserts this below.
            BrowserEngine = new PlaywrightTestOptions().DefaultEngine.ToString(),
            DataStock = new PerformanceDataStock
            {
                UserCount = UserCount,
                AccountsPerUser = AccountsPerUser,
                TotalPostingCount = TotalPostingCount
            }
        };

        // Booking reference without the monitor. Each sample is the complete visible API operation:
        // create draft, assign account, add one entry and book it.
        artifact.PostingModes["monitorDisabled"] = await MeasureBookingsAsync(apiSession.Api, data.PrimaryAccountId, "disabled", ct);

        await RestartAsync(fixture, WaitingMonitor);
        var waitingPages = await MeasurePageSetAsync(fixture, data.PrimaryUsername, data.PrimaryAccountId, ct);
        artifact.PageModes["monitorWaiting"] = waitingPages.Routes;
        artifact.WarmupSamplesDiscarded["monitorWaiting"] = waitingPages.WarmupSamplesDiscarded;

        await RestartAsync(fixture, ActiveMonitor);
        var activePages = await MeasurePageSetAsync(fixture, data.PrimaryUsername, data.PrimaryAccountId, ct);
        artifact.PageModes["monitorActive"] = activePages.Routes;
        artifact.WarmupSamplesDiscarded["monitorActive"] = activePages.WarmupSamplesDiscarded;
        artifact.PostingModes["monitorActive"] = await MeasureBookingsAsync(apiSession.Api, data.PrimaryAccountId, "active", ct);

        // A pending run is inserted while the host is stopped; the schema patcher enqueues it on the
        // next real start exactly like a pending run surviving an upgrade. Entries are consistent but
        // complete: the run therefore performs the full scan/correction/verification pipeline without
        // relying on test code inside the product. The additional consistent posting volume is seeded
        // only now — after every comparative monitor measurement — so the reconciliation scan workload
        // outlasts the page-measurement setup and the overlap required by the plan ("page calls during
        // the reconciliation") is real instead of a lost race.
        await fixture.StopServerAsync();
        await SeedReconciliationExtraPostingsAsync(fixture.DatabasePath, data, ct);
        var runIds = await CapturePendingReconciliationAsync(fixture.DatabasePath, data, ct);
        // The write latency probe starts before the restart on purpose: a healthy reconciliation
        // of consistent accounts can complete within the startup window itself, so a probe started
        // only after the restart (or even only after the running observation) can miss the entire
        // execution window and collect zero samples. The runs are pending from their capture until
        // the schema patcher executes them, so the probe loop cannot exit before the execution;
        // the additional early samples cannot hide lock contention because the enforced statistic
        // is the maximum.
        var writeProbeTask = MeasureWriteLatencyDuringReconciliationAsync(fixture.DatabasePath, data.AccountIds, runIds, ct);
        var restartSw = Stopwatch.StartNew();
        await fixture.RestartServerAsync(ActiveMonitor);
        restartSw.Stop();
        // The overlap witness samples the run state in a tight loop from before the running
        // observation until the measurement ends; its timeline later proves which navigation
        // samples truly fell into the running window of the reconciliation.
        var witness = new ReconciliationOverlapWitness(fixture.DatabasePath, runIds);
        // In baseline mode the worktree contains no reconciliation execution at all, so the running
        // observation can never succeed; skipping it saves the full timeout without changing the proof.
        var baselineModeEarly = string.Equals(Environment.GetEnvironmentVariable("FM_E2E_BASELINE_MODE"), "1", StringComparison.Ordinal);
        var runningObserved = !baselineModeEarly
            && await WaitForReconciliationExecutionAsync(fixture.DatabasePath, runIds, TimeSpan.FromSeconds(30), ct);
        var measurementStartedUtc = DateTime.UtcNow;
        var reconciliationPages = await MeasurePageSetAsync(fixture, data.PrimaryUsername, data.PrimaryAccountId, ct);
        artifact.PageModes["reconciliationActive"] = reconciliationPages.Routes;
        artifact.WarmupSamplesDiscarded["reconciliationActive"] = reconciliationPages.WarmupSamplesDiscarded;
        var measurementEndedUtc = DateTime.UtcNow;
        var writeProbe = await writeProbeTask;
        await witness.StopAsync(ct);
        var overlappingSamples = CountOverlappingSamples(artifact.PageModes["reconciliationActive"], witness);
        // Capture-phase evidence: the runs started without any protocol entries, so every entry
        // was written by the real baseline capture inside the measured window. Correlating the
        // entry creation timestamps with the write-probe sampling window proves that the scan-
        // intensive capture phase itself ran while the 500 ms write budget was enforced — the
        // probe does not only cover the correction/verification phases.
        var probeWindowStartUtc = writeProbe.SampleStartUtc.Count > 0 ? writeProbe.SampleStartUtc[0] : measurementStartedUtc;
        var probeWindowEndUtc = writeProbe.SampleStartUtc.Count > 0 ? writeProbe.SampleStartUtc[^1] : measurementEndedUtc;
        var captureEvidence = await CountCaptureEntriesAsync(fixture.DatabasePath, runIds, probeWindowStartUtc, probeWindowEndUtc, ct);
        artifact.Reconciliation = new ReconciliationMeasurement
        {
            RunningObservedBeforeMeasurement = runningObserved,
            MeasurementStartedUtc = measurementStartedUtc,
            MeasurementEndedUtc = measurementEndedUtc,
            FirstRunningObservedUtc = witness.FirstRunningObservedUtc,
            RunIds = runIds,
            CompletedWithinMeasurement = await AreReconciliationsCompletedAsync(fixture.DatabasePath, runIds, ct),
            ObservedRunningDurationMs = witness.ObservedRunningDurationMs,
            OverlappingPageSamples = overlappingSamples,
            WitnessSampleCount = witness.SampleCount,
            CaptureEntriesCreatedTotal = captureEvidence.Total,
            CaptureEntriesCreatedWithinProbeWindow = captureEvidence.WithinWindow,
            WriteLatencyProbe = writeProbe
        };
        artifact.RestartsToFirstHealth = new MeasurementBucket();
        for (var restartIndex = 0; restartIndex < 5; restartIndex++)
        {
            await fixture.StopServerAsync();
            var sw = Stopwatch.StartNew();
            await fixture.RestartServerAsync(ActiveMonitor);
            sw.Stop();
            artifact.RestartsToFirstHealth.SamplesMs.Add(sw.Elapsed.TotalMilliseconds);
        }
        artifact.RestartsToFirstHealth.Statistics = MeasurementStatistics.Create(artifact.RestartsToFirstHealth.SamplesMs);

        foreach (var mode in artifact.PageModes.Values)
        {
            foreach (var route in mode.Values)
            {
                route.Statistics = MeasurementStatistics.Create(route.SamplesMs);
            }
        }
        foreach (var mode in artifact.PostingModes.Values)
        {
            mode.Statistics = MeasurementStatistics.Create(mode.SamplesMs);
        }

        var artifactPath = WriteArtifact(artifact);
        Assert.True(File.Exists(artifactPath), $"The performance artifact must exist at {artifactPath}.");

        // Preserve the complete artifact before enforcing the write-probe budget: even a failed
        // measurement must leave the booking samples and the latency distribution inspectable.
        Assert.NotEmpty(writeProbe.SamplesMs);
        Assert.Equal(0, writeProbe.BusyTimeoutErrors);
        Assert.True(writeProbe.Statistics!.MaxMs <= 500,
            $"A conservative account-write latency probe exceeded the 500 ms lock budget: {writeProbe.Statistics.MaxMs:0.00} ms.");

        // Overlap proof of the plan-required "page calls during the reconciliation" mode: the run
        // must have been observed in the running state before the measurement started, and the
        // witness timeline must place at least a few navigation samples inside the running window.
        // A reconciliation that wins the race against the measurement is an invalid measurement,
        // not a green one — the extra seeded volume exists exactly to make this outcome reachable.
        //
        // Baseline-mode exception (FM_E2E_BASELINE_MODE=1): the documented baseline worktree
        // intentionally contains no reconciliation execution — the reconciliation is the product
        // change under measurement — so the overlap and capture assertions can never be satisfied
        // there. The flag is external and explicit on purpose: it must be set by the operator of
        // the baseline measurement, and the final measurement without the flag keeps enforcing the
        // full proof unchanged. Artifact writing, the write-probe budget and every regression
        // comparison are unaffected by the flag.
        var baselineMode = string.Equals(Environment.GetEnvironmentVariable("FM_E2E_BASELINE_MODE"), "1", StringComparison.Ordinal);
        if (!baselineMode)
        {
            Assert.True(runningObserved,
                "The reconciliation was never observed in the running state before the page measurement; the reconciliationActive mode has no overlap evidence.");
            Assert.True(overlappingSamples >= MinimumOverlappingPageSamples,
                $"Only {overlappingSamples} page measurement samples overlapped the running reconciliation (required: at least {MinimumOverlappingPageSamples}). " +
                $"Observed running duration: {witness.ObservedRunningDurationMs:0} ms, witness samples: {witness.SampleCount}.");

            // Capture-phase overlap proof: every account of the stock must carry a capture-written
            // protocol entry (the runs started empty), and at least half of them must have been created
            // inside the write-probe sampling window. The capture is the first phase of every run and
            // the probe starts before the restart, so a lower count means the measurement missed the
            // capture phase instead of enforcing the 500 ms budget during it.
            Assert.Equal(UserCount * AccountsPerUser, captureEvidence.Total);
            Assert.True(captureEvidence.WithinWindow >= UserCount * AccountsPerUser / 2,
                $"Only {captureEvidence.WithinWindow} of {captureEvidence.Total} capture-written protocol entries were created inside the write-probe window; " +
                "the 500 ms budget was not enforced during the scan-intensive capture phase.");
        }

        // Same-artifact invariant independent of a historical baseline: the active monitor must not
        // create retryable booking conflicts and must stay within the plan's posting budget.
        Assert.Equal(BookingSampleCount, artifact.PostingModes["monitorActive"].SamplesMs.Count);
        AssertNoRegression(
            artifact.PostingModes["monitorDisabled"].Statistics!,
            artifact.PostingModes["monitorActive"].Statistics!,
            percentAllowance: 20,
            absoluteAllowanceMs: 50,
            "active-monitor booking P95/median");

        var baselinePath = Environment.GetEnvironmentVariable("FM_E2E_BASELINE_RESULTS");
        if (!string.IsNullOrWhiteSpace(baselinePath))
        {
            var baseline = JsonSerializer.Deserialize<PerformanceArtifact>(await File.ReadAllTextAsync(baselinePath, ct), JsonOptions())
                ?? throw new InvalidOperationException($"The baseline artifact at {baselinePath} could not be read.");
            if (!string.IsNullOrWhiteSpace(baseline.BrowserEngine)
                && !string.Equals(baseline.BrowserEngine, artifact.BrowserEngine, StringComparison.OrdinalIgnoreCase))
            {
                // Browser-side timings are engine-dependent: comparing a Firefox fallback measurement
                // against a Chromium baseline would fake either a regression or an improvement. The
                // operator must re-measure the baseline with the same engine instead.
                throw new InvalidOperationException(
                    $"The baseline artifact was measured with browser engine '{baseline.BrowserEngine}' but the current run uses '{artifact.BrowserEngine}'. " +
                    "Re-measure the baseline with the same PLAYWRIGHT_BROWSER_ENGINE before comparing.");
            }

            ComparePageMode(baseline, artifact, "monitorWaiting", percentAllowance: 10, absoluteAllowanceMs: 50);
            ComparePageMode(baseline, artifact, "monitorActive", percentAllowance: 20, absoluteAllowanceMs: 100);
            ComparePageMode(baseline, artifact, "reconciliationActive", percentAllowance: 20, absoluteAllowanceMs: 100);
            Assert.True(
                artifact.RestartsToFirstHealth.Statistics!.MedianMs <= baseline.RestartsToFirstHealth.Statistics!.MedianMs + 1000,
                $"Restart median regressed beyond +1 s: baseline {baseline.RestartsToFirstHealth.Statistics!.MedianMs:0.00} ms, current {artifact.RestartsToFirstHealth.Statistics!.MedianMs:0.00} ms.");
        }
    }

    private static async Task<PerformanceStock> SeedPerformanceStockAsync(string databasePath, CancellationToken ct)
    {
        var seeder = new TestUserSeeder(databasePath);
        var users = new List<(Guid Id, string Username, List<Guid> AccountIds)>();
        for (var userIndex = 0; userIndex < UserCount; userIndex++)
        {
            var username = $"perf.user{userIndex + 1}";
            var user = await seeder.EnsureUserAsync(username, Password, timeZoneId: "UTC");
            var accountIds = new List<Guid>();
            await using (var db = ReconciliationE2eDatabase.CreateContext(databasePath))
            {
                (await db.Users.SingleAsync(u => u.Id == user.Id, ct)).SetPreferredLanguage("en");
                var bank = new Contact(user.Id, $"Performance Bank {userIndex + 1}", ContactType.Bank, null);
                db.Contacts.Add(bank);
                for (var accountIndex = 0; accountIndex < AccountsPerUser; accountIndex++)
                {
                    var account = new Account(user.Id, AccountType.Giro, $"PerfGiro{userIndex + 1}-{accountIndex + 1:00}", null, bank.Id);
                    account.AdjustBalance(PostingsPerAccount);
                    db.Accounts.Add(account);
                    accountIds.Add(account.Id);
                }
                await db.SaveChangesAsync(ct);
            }

            foreach (var accountId in accountIds)
            {
                await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
                var postings = new List<Posting>(PostingsPerAccount);
                var sums = new Dictionary<(AggregateDateKind DateKind, AggregatePeriod Period, DateTime PeriodStart), decimal>();
                var firstDate = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                for (var postingIndex = 0; postingIndex < PostingsPerAccount; postingIndex++)
                {
                    var date = firstDate.AddDays(postingIndex);
                    postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date, 1.00m));
                    foreach (var dateKind in new[] { AggregateDateKind.Booking, AggregateDateKind.Valuta })
                    {
                        foreach (var period in new[] { AggregatePeriod.Month, AggregatePeriod.Quarter, AggregatePeriod.HalfYear, AggregatePeriod.Year })
                        {
                            var key = (dateKind, period, GetPeriodStart(date, period));
                            sums.TryGetValue(key, out var amount);
                            sums[key] = amount + 1.00m;
                        }
                    }
                }

                db.Postings.AddRange(postings);
                foreach (var pair in sums)
                {
                    var aggregate = new PostingAggregate(
                        PostingKind.Bank,
                        accountId,
                        null,
                        null,
                        null,
                        pair.Key.PeriodStart,
                        pair.Key.Period,
                        dateKind: pair.Key.DateKind);
                    aggregate.Add(pair.Value);
                    db.PostingAggregates.Add(aggregate);
                }
                await db.SaveChangesAsync(ct);
            }

            users.Add((user.Id, username, accountIds));
        }

        return new PerformanceStock(users[0].Id, users[0].Username, users[0].AccountIds[0], users.SelectMany(u => u.AccountIds).ToList());
    }

    private static DateTime GetPeriodStart(DateTime date, AggregatePeriod period)
    {
        var day = date.Date;
        return period switch
        {
            AggregatePeriod.Month => new DateTime(day.Year, day.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Quarter => new DateTime(day.Year, ((day.Month - 1) / 3) * 3 + 1, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.HalfYear => new DateTime(day.Year, day.Month <= 6 ? 1 : 7, 1, 0, 0, 0, DateTimeKind.Utc),
            AggregatePeriod.Year => new DateTime(day.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            _ => throw new ArgumentOutOfRangeException(nameof(period), period, null)
        };
    }

    // Discarded warm-up rounds per measurement context: every route is navigated twice before the
    // first measured sample. Two rounds because tiered JIT compilation, lazily compiled EF queries
    // and the browser's script compilation often need more than a single hit to reach steady state.
    private const int WarmupRoundsPerRoute = 2;

    /// <summary>
    /// Measures the three page routes of one mode. Every mode runs against its own freshly restarted
    /// server instance, so the cold-start state (JIT of the Blazor components, EF model and query
    /// cache, browser connection and script compilation, SQLite page cache) is per measurement
    /// context, not global: a single warm-up at the start of the first mode would leave the later
    /// modes cold and — worse — would charge the entire one-time warm-up cost of the browser process
    /// itself to whichever mode happens to be measured first. Each mode therefore performs its own
    /// discarded warm-up phase over <em>all</em> routes before <em>any</em> of its samples is measured;
    /// the number of discarded navigations is reported per mode in the artifact and never enters the
    /// statistics.
    /// </summary>
    /// <param name="fixture">Gestartete Webanwendungs-Fixture des Tests.</param>
    /// <param name="username">Benutzername für die UI-Anmeldung.</param>
    /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Die gemessenen Warm-up- und Laufzeitwerte des Seiten-Sets.</returns>
    private static async Task<PageSetMeasurement> MeasurePageSetAsync(
        PlaywrightWebAppFixture fixture,
        string username,
        Guid accountId,
        CancellationToken ct)
    {
        await using var session = await fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            Locale = "en-US",
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 }
        });
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, username, Password);
        var page = session.Page;
        var routes = new Dictionary<string, (string Path, string Selector)>
        {
            ["home"] = ("", ".kpi-grid"),
            ["accountList"] = ("list/accounts", ".generic-list-table-wrap"),
            ["accountCard"] = ($"card/accounts/{accountId}", ".card-layout")
        };

        // Discarded warm-up phase of this measurement context: all routes are hit before any
        // measurement begins, so the one-time cold-start cost of the fresh server instance and the
        // browser side is absorbed symmetrically in every mode instead of distorting the first
        // measured samples. The warm-up navigations are full document navigations exactly like the
        // measured ones; their results are discarded by not recording them at all.
        var warmupSamplesDiscarded = 0;
        for (var round = 0; round < WarmupRoundsPerRoute; round++)
        {
            foreach (var (name, route) in routes)
            {
                ct.ThrowIfCancellationRequested();
                await NavigateAndWaitAsync(page, WithMeasurementQuery(route.Path, $"warmup-{name}-{round}"), route.Selector);
                warmupSamplesDiscarded++;
            }
        }

        var result = new Dictionary<string, MeasurementBucket>();
        foreach (var (name, route) in routes)
        {
            // independent full navigations with a changing query so neither the browser nor Blazor
            // can reuse the exact document navigation.
            var bucket = new MeasurementBucket();
            for (var index = 0; index < RouteSampleCount; index++)
            {
                ct.ThrowIfCancellationRequested();
                var sw = Stopwatch.StartNew();
                var startedUtc = DateTime.UtcNow;
                await NavigateAndWaitAsync(page, WithMeasurementQuery(route.Path, $"{name}-{index}"), route.Selector);
                sw.Stop();
                bucket.SamplesMs.Add(sw.Elapsed.TotalMilliseconds);
                bucket.SampleStartUtc.Add(startedUtc);
            }
            bucket.Statistics = MeasurementStatistics.Create(bucket.SamplesMs);
            result[name] = bucket;
        }
        return new PageSetMeasurement(result, warmupSamplesDiscarded);
    }

    private sealed record PageSetMeasurement(Dictionary<string, MeasurementBucket> Routes, int WarmupSamplesDiscarded);

    private static string WithMeasurementQuery(string path, string token)
        => string.IsNullOrEmpty(path)
            ? $"?perf={Uri.EscapeDataString(token)}"
            : $"{path}{(path.Contains('?', StringComparison.Ordinal) ? "&" : "?")}perf={Uri.EscapeDataString(token)}";

    private static async Task NavigateAndWaitAsync(IPage page, string path, string selector)
    {
        await page.GotoAsync(path, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        await page.Locator(selector).First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 20_000 });
    }

    private static async Task<MeasurementBucket> MeasureBookingsAsync(ApiClient api, Guid accountId, string mode, CancellationToken ct)
    {
        var bucket = new MeasurementBucket();
        for (var index = 0; index < BookingSampleCount; index++)
        {
            ct.ThrowIfCancellationRequested();
            var sw = Stopwatch.StartNew();
            var draft = await api.StatementDrafts_CreateAsync($"perf-{mode}-{index}.csv", ct);
            Assert.NotNull(draft);
            Assert.NotNull(await api.StatementDrafts_SetAccountAsync(draft!.DraftId, accountId, ct));
            var detail = await api.StatementDrafts_AddEntryAsync(
                draft.DraftId,
                new StatementDraftAddEntryRequest(DateTime.UtcNow.Date.AddDays(-(index % 365)), 0.01m, $"Performance {mode} {index}"),
                ct);
            Assert.NotNull(detail);
            var result = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true, ct);
            sw.Stop();
            Assert.NotNull(result);
            Assert.True(result!.Success, $"Performance booking {index} failed with {result.ErrorCode ?? api.LastErrorCode}: {api.LastError}");
            Assert.NotEqual("BOOKING_IN_PROGRESS", result.ErrorCode);
            bucket.SamplesMs.Add(sw.Elapsed.TotalMilliseconds);
        }
        bucket.Statistics = MeasurementStatistics.Create(bucket.SamplesMs);
        return bucket;
    }

    /// <summary>
    /// Adds <see cref="ReconciliationExtraPostingsPerAccount"/> fully consistent bank postings per
    /// account — same dates as the plan stock, so the existing aggregate rows simply grow — and
    /// carries the balance forward by the exact added amount. The stock therefore stays consistent;
    /// only the scan workload of the reconciliation grows. Runs after all comparative monitor
    /// measurements so their data basis is unchanged.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="data">Vorbereiteter Performance-Datenbestand mit Konten und Buchungen.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    private static async Task SeedReconciliationExtraPostingsAsync(string databasePath, PerformanceStock data, CancellationToken ct)
    {
        var firstDate = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var accountId in data.AccountIds)
        {
            ct.ThrowIfCancellationRequested();
            await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
            var postings = new List<Posting>(ReconciliationExtraPostingsPerAccount);
            var sums = new Dictionary<(AggregateDateKind DateKind, AggregatePeriod Period, DateTime PeriodStart), decimal>();
            for (var postingIndex = 0; postingIndex < ReconciliationExtraPostingsPerAccount; postingIndex++)
            {
                var date = firstDate.AddDays(postingIndex % PostingsPerAccount);
                postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date, 1.00m));
                foreach (var dateKind in new[] { AggregateDateKind.Booking, AggregateDateKind.Valuta })
                {
                    foreach (var period in new[] { AggregatePeriod.Month, AggregatePeriod.Quarter, AggregatePeriod.HalfYear, AggregatePeriod.Year })
                    {
                        var key = (dateKind, period, GetPeriodStart(date, period));
                        sums.TryGetValue(key, out var amount);
                        sums[key] = amount + 1.00m;
                    }
                }
            }

            db.Postings.AddRange(postings);

            // The extra postings reuse the dates of the plan stock, so every aggregate period row
            // already exists and only grows by the added amount — no new rows, exactly like real
            // additional bookings inside already booked periods.
            var aggregates = await db.PostingAggregates
                .Where(a => a.AccountId == accountId && a.Kind == PostingKind.Bank)
                .ToListAsync(ct);
            foreach (var aggregate in aggregates)
            {
                if (sums.TryGetValue((aggregate.DateKind, aggregate.Period, aggregate.PeriodStart), out var added))
                {
                    aggregate.Add(added);
                }
            }

            var account = await db.Accounts.SingleAsync(a => a.Id == accountId, ct);
            account.AdjustBalance(ReconciliationExtraPostingsPerAccount * 1.00m);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task<List<Guid>> CapturePendingReconciliationAsync(string databasePath, PerformanceStock data, CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
        var runIds = new List<Guid>();
        var accounts = await db.Accounts
            .Where(a => data.AccountIds.Contains(a.Id))
            .OrderBy(a => a.OwnerUserId).ThenBy(a => a.Name)
            .ToListAsync(ct);

        // Force a real correction write in every account: before damage the stock is consistent, so
        // the current balance is the exact posting-derived target. The captured protocol then carries
        // the damaged previous value and the correct target value, exactly like a production divergence.
        foreach (var account in accounts)
        {
            account.AdjustBalance(5.00m);
        }
        await db.SaveChangesAsync(ct);

        foreach (var userGroup in accounts.GroupBy(a => a.OwnerUserId))
        {
            Assert.False(await db.AccountReconciliationRuns.AnyAsync(r => r.OwnerUserId == userGroup.Key, ct),
                "The performance stock users must not already have a reconciliation run.");
            var run = new AccountReconciliationRun(userGroup.Key);
            db.AccountReconciliationRuns.Add(run);
            runIds.Add(run.Id);
            // Deliberately no pre-inserted protocol entries: the runs start empty, so the real
            // baseline capture scans every account inside the measured window. The capture is the
            // scan-intensive first production phase after an upgrade (bootstrap overlapping the
            // booking operation); pre-inserting entries would bypass exactly the phase whose lock
            // behaviour the write-latency probe exists to prove. Capture, correction and
            // verification therefore all run for real while the probe enforces the 500 ms budget.
        }
        await db.SaveChangesAsync(ct);
        return runIds;
    }

    private static async Task<bool> WaitForReconciliationExecutionAsync(string databasePath, IReadOnlyCollection<Guid> runIds, TimeSpan timeout, CancellationToken ct)
        => await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
            return await db.AccountReconciliationRuns.AnyAsync(r => runIds.Contains(r.Id) && r.Status == AccountReconciliationStatus.Running, ct);
        }, timeout, ct);

    private static async Task<bool> AreReconciliationsCompletedAsync(string databasePath, IReadOnlyCollection<Guid> runIds, CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
        var count = await db.AccountReconciliationRuns.CountAsync(r => runIds.Contains(r.Id) && r.Status == AccountReconciliationStatus.Completed, ct);
        return count == runIds.Count;
    }

    /// <summary>
    /// Counts the capture-written protocol entries of the measurement runs, in total and within
    /// the write-probe sampling window. Because the measurement runs start without any entries,
    /// every entry is a creation of the real baseline capture — there is no constructively
    /// pre-inserted protocol row in this measurement.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="runIds">IDs der für die Messung relevanten Reconciliation-Läufe.</param>
    /// <param name="windowStartUtc">UTC-Beginn des Auswertungsfensters.</param>
    /// <param name="windowEndUtc">UTC-Ende des Auswertungsfensters.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Gesamtanzahl der Capture-Einträge sowie Anzahl innerhalb des Messfensters.</returns>
    private static async Task<(int Total, int WithinWindow)> CountCaptureEntriesAsync(
        string databasePath,
        IReadOnlyCollection<Guid> runIds,
        DateTime windowStartUtc,
        DateTime windowEndUtc,
        CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
        var created = await db.AccountReconciliationEntries.AsNoTracking()
            .Where(e => runIds.Contains(e.RunId))
            .Select(e => e.CreatedUtc)
            .ToListAsync(ct);
        return (created.Count, created.Count(c => c >= windowStartUtc && c <= windowEndUtc));
    }

    /// <summary>
    /// Conservatively probes account-write latency while the reconciliation is active. A successful
    /// probe includes normal SQLite write work as well as any lock wait, so it is an upper bound of the
    /// actual per-account write lock rather than an exact lock timer; the plan's absolute 500 ms budget
    /// is therefore enforced without any product-side test instrumentation. Only the metadata timestamp
    /// is touched, never a financial value.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="accountIds">Eindeutige IDs der für die Messung verwendeten Konten.</param>
    /// <param name="runIds">IDs der für die Messung relevanten Reconciliation-Läufe.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Die Latenzmessung der Schreibproben während der Reconciliation.</returns>
    private static async Task<WriteLatencyProbeMeasurement> MeasureWriteLatencyDuringReconciliationAsync(
        string databasePath,
        IReadOnlyList<Guid> accountIds,
        IReadOnlyCollection<Guid> runIds,
        CancellationToken ct)
    {
        var result = new WriteLatencyProbeMeasurement();
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA busy_timeout = 5000";
            await pragma.ExecuteNonQueryAsync(ct);
        }

        // The intentionally throttled one-time reconciliation may legitimately take several
        // minutes on the enlarged stock: interactive latency has priority over maintenance speed.
        // The probe therefore covers a four-minute maintenance window instead of stopping in the
        // middle of the second user's run and misreporting the completion/capture evidence.
        var deadline = DateTime.UtcNow.AddSeconds(240);
        var accountIndex = 0;
        while (DateTime.UtcNow < deadline && !await AreReconciliationsCompletedAsync(databasePath, runIds, ct))
        {
            ct.ThrowIfCancellationRequested();
            var accountId = accountIds[accountIndex++ % accountIds.Count];
            var sw = Stopwatch.StartNew();
            var startedUtc = DateTime.UtcNow;
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "UPDATE Accounts SET ModifiedUtc = $modified WHERE Id = $id";
                command.Parameters.AddWithValue("$modified", DateTime.UtcNow);
                command.Parameters.AddWithValue("$id", accountId.ToString().ToUpperInvariant());
                await command.ExecuteNonQueryAsync(ct);
                sw.Stop();
                result.SamplesMs.Add(sw.Elapsed.TotalMilliseconds);
                result.SampleStartUtc.Add(startedUtc);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 5 || ex.Message.Contains("locked", StringComparison.OrdinalIgnoreCase))
            {
                sw.Stop();
                result.BusyTimeoutErrors++;
                result.SamplesMs.Add(sw.Elapsed.TotalMilliseconds);
                result.SampleStartUtc.Add(startedUtc);
            }
            await Task.Delay(5, ct);
        }

        result.Statistics = MeasurementStatistics.Create(result.SamplesMs);
        return result;
    }

    private static async Task RestartAsync(PlaywrightWebAppFixture fixture, IReadOnlyDictionary<string, string> environment)
    {
        await fixture.StopServerAsync();
        await fixture.RestartServerAsync(environment);
    }

    /// <summary>
    /// Counts page measurement samples whose start timestamp falls into the observed running window
    /// of the reconciliation witness. Samples of every route count, because the plan demands the
    /// page calls as such to overlap the reconciliation.
    /// </summary>
    /// <param name="pageMode">Messwerte eines Seitenmodus, gruppiert nach Route.</param>
    /// <param name="witness">Beobachteter Laufzeitraum der Reconciliation.</param>
    /// <returns>Anzahl der Seitenmessungen innerhalb des beobachteten Reconciliation-Zeitfensters.</returns>
    private static int CountOverlappingSamples(Dictionary<string, MeasurementBucket> pageMode, ReconciliationOverlapWitness witness)
    {
        if (!witness.FirstRunningObservedUtc.HasValue || !witness.LastRunningObservedUtc.HasValue)
        {
            return 0;
        }

        var count = 0;
        foreach (var route in pageMode.Values)
        {
            foreach (var startedUtc in route.SampleStartUtc)
            {
                if (startedUtc >= witness.FirstRunningObservedUtc.Value && startedUtc <= witness.LastRunningObservedUtc.Value)
                {
                    count++;
                }
            }
        }
        return count;
    }

    /// <summary>
    /// Tight-loop state sampler that observes the reconciliation runs in parallel with the page
    /// measurement. The witness is the overlap evidence required by the plan: it records the first
    /// and last instant at which any run was seen in the running state, so the measured navigation
    /// timestamps can be placed inside or outside the actual execution window. Polling errors from
    /// the concurrent upgrade/write activity are retried; the loop ends by itself once every run
    /// is completed and no run is active anymore.
    /// </summary>
    private sealed class ReconciliationOverlapWitness
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _loop;

        public ReconciliationOverlapWitness(string databasePath, IReadOnlyCollection<Guid> runIds)
        {
            _loop = Task.Run(() => PollAsync(databasePath, runIds));
        }

        public DateTime? FirstRunningObservedUtc { get; private set; }
        public DateTime? LastRunningObservedUtc { get; private set; }
        public int SampleCount { get; private set; }

        public double ObservedRunningDurationMs
            => FirstRunningObservedUtc.HasValue && LastRunningObservedUtc.HasValue
                ? (LastRunningObservedUtc.Value - FirstRunningObservedUtc.Value).TotalMilliseconds
                : 0;

        public async Task StopAsync(CancellationToken ct)
        {
            _stop.Cancel();
            try
            {
                await _loop.WaitAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // cancellation of the polling loop itself is the regular stop path
            }
        }

        private async Task PollAsync(string databasePath, IReadOnlyCollection<Guid> runIds)
        {
            while (!_stop.IsCancellationRequested)
            {
                try
                {
                    List<AccountReconciliationStatus> statuses;
                    await using (var db = ReconciliationE2eDatabase.CreateContext(databasePath))
                    {
                        statuses = await db.AccountReconciliationRuns.AsNoTracking()
                            .Where(r => runIds.Contains(r.Id))
                            .Select(r => r.Status)
                            .ToListAsync();
                    }

                    SampleCount++;
                    var now = DateTime.UtcNow;
                    var anyRunning = statuses.Any(s => s == AccountReconciliationStatus.Running);
                    if (anyRunning)
                    {
                        FirstRunningObservedUtc ??= now;
                        LastRunningObservedUtc = now;
                    }

                    var allSettled = statuses.Count == runIds.Count
                        && statuses.All(s => s == AccountReconciliationStatus.Completed || s == AccountReconciliationStatus.Failed);
                    if (allSettled && !anyRunning)
                    {
                        return;
                    }
                }
                catch (SqliteException ex) when (ex.Message.Contains("locked", StringComparison.OrdinalIgnoreCase))
                {
                    // the probe competes with the upgrade and the reconciliation writes themselves
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("no such table", StringComparison.OrdinalIgnoreCase))
                {
                    // very early upgrade phase
                }

                try
                {
                    await Task.Delay(PollInterval, _stop.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    private static async Task<ApiSession> CreateApiSessionAsync(PlaywrightWebAppFixture fixture, string username, CancellationToken ct)
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        var http = new HttpClient(handler) { BaseAddress = new Uri(fixture.BaseUrl) };
        var api = new ApiClient(http);
        await api.Auth_LoginAsync(new LoginRequest(username, Password, null, null), ct);
        return new ApiSession(api, http, handler);
    }

    private static void ComparePageMode(PerformanceArtifact baseline, PerformanceArtifact current, string mode, double percentAllowance, double absoluteAllowanceMs)
    {
        foreach (var routeName in new[] { "home", "accountList", "accountCard" })
        {
            var baselineStats = baseline.PageModes[mode][routeName].Statistics!;
            var currentStats = current.PageModes[mode][routeName].Statistics!;
            AssertNoRegression(baselineStats, currentStats, percentAllowance, absoluteAllowanceMs, $"{mode}/{routeName}");
        }
    }

    private static void AssertNoRegression(MeasurementStatistics baseline, MeasurementStatistics current, double percentAllowance, double absoluteAllowanceMs, string label)
    {
        AssertWithinLimit(baseline.MedianMs, current.MedianMs, percentAllowance, absoluteAllowanceMs, label, "median");
        AssertWithinLimit(baseline.P95Ms, current.P95Ms, percentAllowance, absoluteAllowanceMs, label, "P95");
    }

    private static void AssertWithinLimit(double baseline, double current, double percentAllowance, double absoluteAllowanceMs, string label, string statistic)
    {
        var limit = baseline + Math.Max(baseline * percentAllowance / 100.0, absoluteAllowanceMs);
        Assert.True(current <= limit,
            $"{label} {statistic} regressed: baseline {baseline:0.00} ms, current {current:0.00} ms, allowed {limit:0.00} ms (+{percentAllowance:0}% or +{absoluteAllowanceMs:0} ms, whichever is greater).");
    }

    private static string WriteArtifact(PerformanceArtifact artifact)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "artifacts", "account-integrity-load");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"load-measurement-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(artifact, JsonOptions()));
        return path;
    }

    private static JsonSerializerOptions JsonOptions() => new() { WriteIndented = true };

    private sealed record PerformanceStock(Guid PrimaryUserId, string PrimaryUsername, Guid PrimaryAccountId, List<Guid> AccountIds);

    private sealed class ApiSession : IAsyncDisposable
    {
        public ApiSession(ApiClient api, HttpClient http, HttpClientHandler handler)
        {
            Api = api;
            Http = http;
            Handler = handler;
        }

        public ApiClient Api { get; }
        private HttpClient Http { get; }
        private HttpClientHandler Handler { get; }

        public ValueTask DisposeAsync()
        {
            Http.Dispose();
            Handler.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Serializable artifact root; public properties are required for baseline deserialization.</summary>
    private sealed class PerformanceArtifact
    {
        public DateTime CreatedUtc { get; set; }

        /// <summary>The browser engine the page measurements were driven with (see PLAYWRIGHT_BROWSER_ENGINE).</summary>
        public string BrowserEngine { get; set; } = string.Empty;

        public PerformanceDataStock DataStock { get; set; } = new();
        public Dictionary<string, Dictionary<string, MeasurementBucket>> PageModes { get; set; } = new();

        /// <summary>
        /// Number of discarded warm-up navigations per page mode (keyed like <see cref="PageModes"/>).
        /// Every mode warms all routes of its own freshly restarted server instance before the first
        /// measured sample, so one-time cold-start costs never enter the statistics. Missing in
        /// artifacts of measurement revisions before the warm-up correction; purely informational
        /// and never asserted.
        /// </summary>
        /// <value>Anzahl verworfener Warm-up-Navigationsproben je Seitenmodus.</value>
        public Dictionary<string, int> WarmupSamplesDiscarded { get; set; } = new();
        public Dictionary<string, MeasurementBucket> PostingModes { get; set; } = new();
        public MeasurementBucket RestartsToFirstHealth { get; set; } = new();
        public ReconciliationMeasurement Reconciliation { get; set; } = new();
    }

    private sealed class PerformanceDataStock
    {
        public int UserCount { get; set; }
        public int AccountsPerUser { get; set; }
        public int TotalPostingCount { get; set; }
    }

    private sealed class MeasurementBucket
    {
        public List<double> SamplesMs { get; set; } = new();

        /// <summary>Start timestamp of each page sample in the same order as <see cref="SamplesMs"/>; empty for non-page buckets.</summary>
        /// <value>UTC-Startzeitpunkte der Seitenmessungen in Sample-Reihenfolge.</value>
        public List<DateTime> SampleStartUtc { get; set; } = new();
        public MeasurementStatistics? Statistics { get; set; }
    }

    private sealed class ReconciliationMeasurement
    {
        public bool RunningObservedBeforeMeasurement { get; set; }
        public DateTime MeasurementStartedUtc { get; set; }
        public DateTime MeasurementEndedUtc { get; set; }
        public DateTime? FirstRunningObservedUtc { get; set; }
        public double ObservedRunningDurationMs { get; set; }
        public int OverlappingPageSamples { get; set; }
        public int WitnessSampleCount { get; set; }
        public List<Guid> RunIds { get; set; } = new();
        public bool CompletedWithinMeasurement { get; set; }

        /// <summary>Protocol entries written by the real baseline capture (runs started empty).</summary>
        public int CaptureEntriesCreatedTotal { get; set; }

        /// <summary>Capture-written entries whose creation timestamp falls into the write-probe sampling window.</summary>
        public int CaptureEntriesCreatedWithinProbeWindow { get; set; }
        public WriteLatencyProbeMeasurement WriteLatencyProbe { get; set; } = new();
    }

    private sealed class WriteLatencyProbeMeasurement
    {
        public List<double> SamplesMs { get; set; } = new();

        /// <summary>Start timestamp of each probe sample in the same order as <see cref="SamplesMs"/>, for correlation with the reconciliation running window.</summary>
        /// <value>UTC-Startzeitpunkte der Schreibproben in Sample-Reihenfolge.</value>
        public List<DateTime> SampleStartUtc { get; set; } = new();
        public MeasurementStatistics? Statistics { get; set; }
        public int BusyTimeoutErrors { get; set; }
    }

    private sealed class MeasurementStatistics
    {
        public int Count { get; set; }
        public double MedianMs { get; set; }
        public double P95Ms { get; set; }
        public double MeanMs { get; set; }
        public double MinMs { get; set; }
        public double MaxMs { get; set; }

        public static MeasurementStatistics Create(IReadOnlyCollection<double> samples)
        {
            var ordered = samples.OrderBy(v => v).ToArray();
            Assert.NotEmpty(ordered);
            return new MeasurementStatistics
            {
                Count = ordered.Length,
                MedianMs = Percentile(ordered, 0.50),
                P95Ms = Percentile(ordered, 0.95),
                MeanMs = ordered.Average(),
                MinMs = ordered[0],
                MaxMs = ordered[^1]
            };
        }

        private static double Percentile(double[] ordered, double fraction)
        {
            var index = (int)Math.Ceiling(fraction * ordered.Length) - 1;
            return ordered[Math.Clamp(index, 0, ordered.Length - 1)];
        }
    }
}
