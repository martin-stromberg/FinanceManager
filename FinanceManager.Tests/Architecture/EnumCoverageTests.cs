namespace FinanceManager.Tests.Common;

/// <summary>
/// Guards the public/internal enums of the application against unintended changes:
/// each test asserts the exact set of enum member names, so adding, renaming or
/// removing a value fails loudly instead of going unnoticed.
/// </summary>
public sealed class EnumCoverageTests
{
    private static void AssertValues<TEnum>(params string[] expected) where TEnum : struct, Enum
    {
        Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal), Enum.GetNames<TEnum>().OrderBy(x => x, StringComparer.Ordinal));
        foreach (var name in expected)
        {
            Assert.True(Enum.TryParse<TEnum>(name, out _), $"Enum value {typeof(TEnum).Name}.{name} must be parseable.");
        }
    }

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void AccountShareRole_Values()
        => AssertValues<FinanceManager.Domain.AccountShareRole>(
            nameof(FinanceManager.Domain.AccountShareRole.Read),
            nameof(FinanceManager.Domain.AccountShareRole.Write),
            nameof(FinanceManager.Domain.AccountShareRole.Admin));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void StatementEntryStatus_Values()
        => AssertValues<FinanceManager.Domain.StatementEntryStatus>(
            nameof(FinanceManager.Domain.StatementEntryStatus.Pending),
            nameof(FinanceManager.Domain.StatementEntryStatus.Booked),
            nameof(FinanceManager.Domain.StatementEntryStatus.IgnoredDuplicate));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BudgetReportValueScope_Shared_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Budget.BudgetReportValueScope>(
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportValueScope.TotalRange),
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportValueScope.LastInterval));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BudgetReportValueScope_Web_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Budget.BudgetReportValueScope>(
            nameof(FinanceManager.Web.ViewModels.Budget.BudgetReportValueScope.TotalRange),
            nameof(FinanceManager.Web.ViewModels.Budget.BudgetReportValueScope.LastInterval));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PostingsOverlayKind_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Budget.BudgetReportViewModel.PostingsOverlayKind>(
            nameof(FinanceManager.Web.ViewModels.Budget.BudgetReportViewModel.PostingsOverlayKind.Purpose),
            nameof(FinanceManager.Web.ViewModels.Budget.BudgetReportViewModel.PostingsOverlayKind.Unbudgeted));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BooleanSelection_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.BooleanSelection>(
            nameof(FinanceManager.Web.ViewModels.Common.BooleanSelection.True),
            nameof(FinanceManager.Web.ViewModels.Common.BooleanSelection.False));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void EmbeddedPanelPosition_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.EmbeddedPanelPosition>(
            nameof(FinanceManager.Web.ViewModels.Common.EmbeddedPanelPosition.AfterRibbon),
            nameof(FinanceManager.Web.ViewModels.Common.EmbeddedPanelPosition.AfterCard),
            nameof(FinanceManager.Web.ViewModels.Common.EmbeddedPanelPosition.AfterList),
            nameof(FinanceManager.Web.ViewModels.Common.EmbeddedPanelPosition.BeforeList));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ListCellKind_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.ListCellKind>(
            nameof(FinanceManager.Web.ViewModels.Common.ListCellKind.Text),
            nameof(FinanceManager.Web.ViewModels.Common.ListCellKind.Symbol),
            nameof(FinanceManager.Web.ViewModels.Common.ListCellKind.Currency));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ListColumnAlign_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.ListColumnAlign>(
            nameof(FinanceManager.Web.ViewModels.Common.ListColumnAlign.Left),
            nameof(FinanceManager.Web.ViewModels.Common.ListColumnAlign.Center),
            nameof(FinanceManager.Web.ViewModels.Common.ListColumnAlign.Right));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void CardFieldKind_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.CardFieldKind>(
            nameof(FinanceManager.Web.ViewModels.Common.CardFieldKind.Text),
            nameof(FinanceManager.Web.ViewModels.Common.CardFieldKind.Date),
            nameof(FinanceManager.Web.ViewModels.Common.CardFieldKind.Boolean),
            nameof(FinanceManager.Web.ViewModels.Common.CardFieldKind.Symbol),
            nameof(FinanceManager.Web.ViewModels.Common.CardFieldKind.Currency));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void CardInfoBoxKind_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.CardInfoBoxKind>(
            nameof(FinanceManager.Web.ViewModels.Common.CardInfoBoxKind.KeyValue),
            nameof(FinanceManager.Web.ViewModels.Common.CardInfoBoxKind.Symbol));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void InfoValueTone_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.InfoValueTone>(
            nameof(FinanceManager.Web.ViewModels.Common.InfoValueTone.Neutral),
            nameof(FinanceManager.Web.ViewModels.Common.InfoValueTone.Positive),
            nameof(FinanceManager.Web.ViewModels.Common.InfoValueTone.Negative));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ChartDataKind_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.ChartDataKind>(
            nameof(FinanceManager.Web.ViewModels.Common.ChartDataKind.SingleSeries),
            nameof(FinanceManager.Web.ViewModels.Common.ChartDataKind.MultiSeries),
            nameof(FinanceManager.Web.ViewModels.Common.ChartDataKind.SingleSeriesFromSplit));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void UiRibbonItemSize_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.UiRibbonItemSize>(
            nameof(FinanceManager.Web.ViewModels.Common.UiRibbonItemSize.Small),
            nameof(FinanceManager.Web.ViewModels.Common.UiRibbonItemSize.Large));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void UiRibbonRegisterKind_Values()
        => AssertValues<FinanceManager.Web.ViewModels.Common.UiRibbonRegisterKind>(
            nameof(FinanceManager.Web.ViewModels.Common.UiRibbonRegisterKind.QuickAccess),
            nameof(FinanceManager.Web.ViewModels.Common.UiRibbonRegisterKind.Actions),
            nameof(FinanceManager.Web.ViewModels.Common.UiRibbonRegisterKind.LinkedInfo),
            nameof(FinanceManager.Web.ViewModels.Common.UiRibbonRegisterKind.Reports),
            nameof(FinanceManager.Web.ViewModels.Common.UiRibbonRegisterKind.Custom));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BackgroundTaskStatus_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Admin.BackgroundTaskStatus>(
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskStatus.Queued),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskStatus.Running),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskStatus.Completed),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskStatus.Failed),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskStatus.Cancelled));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BackgroundTaskType_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Admin.BackgroundTaskType>(
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.ClassifyAllDrafts),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.BookAllDrafts),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.BackupRestore),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.SecurityPricesBackfill),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.RebuildAggregates),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.RefreshBudgetReportCache),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.CreateDemoData),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.ReevaluatePostingTypes),
            nameof(FinanceManager.Shared.Dtos.Admin.BackgroundTaskType.AccountReconciliation));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void AccountReconciliationStatus_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Accounts.AccountReconciliationStatus>(
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationStatus.Pending),
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationStatus.Running),
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationStatus.Completed),
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationStatus.Failed));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void AccountReconciliationEntryStatus_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Accounts.AccountReconciliationEntryStatus>(
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationEntryStatus.Captured),
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationEntryStatus.Completed),
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationEntryStatus.AccountRemoved));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void AccountReconciliationBaselineSource_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Accounts.AccountReconciliationBaselineSource>(
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationBaselineSource.Existing),
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationBaselineSource.Restored),
            nameof(FinanceManager.Shared.Dtos.Accounts.AccountReconciliationBaselineSource.InterruptedRestore));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void AggregateDeviationKind_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Accounts.AggregateDeviationKind>(
            nameof(FinanceManager.Shared.Dtos.Accounts.AggregateDeviationKind.WrongAmount),
            nameof(FinanceManager.Shared.Dtos.Accounts.AggregateDeviationKind.Missing),
            nameof(FinanceManager.Shared.Dtos.Accounts.AggregateDeviationKind.Surplus),
            nameof(FinanceManager.Shared.Dtos.Accounts.AggregateDeviationKind.Unreadable));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BankPostingType_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Postings.BankPostingType>(
            nameof(FinanceManager.Shared.Dtos.Postings.BankPostingType.Unspecified),
            nameof(FinanceManager.Shared.Dtos.Postings.BankPostingType.Inflow),
            nameof(FinanceManager.Shared.Dtos.Postings.BankPostingType.Outflow),
            nameof(FinanceManager.Shared.Dtos.Postings.BankPostingType.Interest),
            nameof(FinanceManager.Shared.Dtos.Postings.BankPostingType.Tax));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ReversalValidationErrorKind_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind>(
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.NotFound),
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.OwnerNotResolvable),
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.InconsistentOwners),
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.NotAuthorized),
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.AlreadyReversed),
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.IsReversal),
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.PartiallyReversedGroup),
            nameof(FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.NoBankDraftSource));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PostingRuleField_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Accounts.PostingRuleField>(
            nameof(FinanceManager.Shared.Dtos.Accounts.PostingRuleField.Subject),
            nameof(FinanceManager.Shared.Dtos.Accounts.PostingRuleField.BookingDescription));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BudgetReportCategoryRowKind_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Budget.BudgetReportCategoryRowKind>(
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportCategoryRowKind.Data),
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportCategoryRowKind.Sum),
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportCategoryRowKind.Unbudgeted),
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportCategoryRowKind.UnbudgetedSelfCostNeutral),
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportCategoryRowKind.UnbudgetedSubSum),
            nameof(FinanceManager.Shared.Dtos.Budget.BudgetReportCategoryRowKind.Result));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void HomeKpiPredefined_Values()
        => AssertValues<FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined>(
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.AccountsAggregates),
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.SavingsPlanAggregates),
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.SecuritiesDividends),
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.MonthlyBudget),
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.ActiveSavingsPlansCount),
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.ContactsCount),
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.SecuritiesCount),
            nameof(FinanceManager.Shared.Dtos.HomeKpi.HomeKpiPredefined.OpenStatementDraftsCount));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void SavingsPlanInterval_Values()
        => AssertValues<FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval>(
            nameof(FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval.Monthly),
            nameof(FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval.BiMonthly),
            nameof(FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval.Quarterly),
            nameof(FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval.SemiAnnually),
            nameof(FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval.Annually));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ChartTimeRange_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Securities.ChartTimeRange>(
            nameof(FinanceManager.Shared.Dtos.Securities.ChartTimeRange.OneMonth),
            nameof(FinanceManager.Shared.Dtos.Securities.ChartTimeRange.ThreeMonths),
            nameof(FinanceManager.Shared.Dtos.Securities.ChartTimeRange.SixMonths),
            nameof(FinanceManager.Shared.Dtos.Securities.ChartTimeRange.OneYear),
            nameof(FinanceManager.Shared.Dtos.Securities.ChartTimeRange.ThreeYears),
            nameof(FinanceManager.Shared.Dtos.Securities.ChartTimeRange.All));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ImportFormat_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Statements.ImportFormat>(
            nameof(FinanceManager.Shared.Dtos.Statements.ImportFormat.Csv),
            nameof(FinanceManager.Shared.Dtos.Statements.ImportFormat.Pdf),
            nameof(FinanceManager.Shared.Dtos.Statements.ImportFormat.Backup),
            nameof(FinanceManager.Shared.Dtos.Statements.ImportFormat.Reversal),
            nameof(FinanceManager.Shared.Dtos.Statements.ImportFormat.Mt940),
            nameof(FinanceManager.Shared.Dtos.Statements.ImportFormat.Camt));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void MassImportFileType_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Statements.MassImportFileType>(
            nameof(FinanceManager.Shared.Dtos.Statements.MassImportFileType.Unknown),
            nameof(FinanceManager.Shared.Dtos.Statements.MassImportFileType.AccountStatement),
            nameof(FinanceManager.Shared.Dtos.Statements.MassImportFileType.SecurityPrices));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void MassImportDecisionSource_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Statements.MassImportDecisionSource>(
            nameof(FinanceManager.Shared.Dtos.Statements.MassImportDecisionSource.AutoDetected),
            nameof(FinanceManager.Shared.Dtos.Statements.MassImportDecisionSource.UserConfirmed));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ContactAssignmentMatchKind_HasExpectedMembers()
        => AssertValues<FinanceManager.Domain.Contacts.ContactAssignmentMatchKind>(
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.None),
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.NameOrAlias),
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.PaymentIntermediarySubject),
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.PaymentIntermediaryFallback),
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.ForeignBankToSelf),
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.EmptyRecipientBankFallback),
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.AmbiguousRecipient),
            nameof(FinanceManager.Domain.Contacts.ContactAssignmentMatchKind.AmbiguousPaymentIntermediarySubject));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ContactMatchNormalizationMode_HasExpectedMembers()
        => AssertValues<FinanceManager.Domain.Contacts.ContactMatchNormalizationMode>(
            nameof(FinanceManager.Domain.Contacts.ContactMatchNormalizationMode.Recipient),
            nameof(FinanceManager.Domain.Contacts.ContactMatchNormalizationMode.PaymentSubject));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void StatementDraftStatus_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Statements.StatementDraftStatus>(
            nameof(FinanceManager.Shared.Dtos.Statements.StatementDraftStatus.Draft),
            nameof(FinanceManager.Shared.Dtos.Statements.StatementDraftStatus.Committed),
            nameof(FinanceManager.Shared.Dtos.Statements.StatementDraftStatus.Expired));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void UpdateStatusKind_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Update.UpdateStatusKind>(
            nameof(FinanceManager.Shared.Dtos.Update.UpdateStatusKind.NoUpdate),
            nameof(FinanceManager.Shared.Dtos.Update.UpdateStatusKind.Checking),
            nameof(FinanceManager.Shared.Dtos.Update.UpdateStatusKind.Available),
            nameof(FinanceManager.Shared.Dtos.Update.UpdateStatusKind.Downloading),
            nameof(FinanceManager.Shared.Dtos.Update.UpdateStatusKind.Ready),
            nameof(FinanceManager.Shared.Dtos.Update.UpdateStatusKind.Installing),
            nameof(FinanceManager.Shared.Dtos.Update.UpdateStatusKind.Failed));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void LineParsingMode_Values()
        => AssertValues<FinanceManager.Infrastructure.Statements.Files.PdfStatementFile.LineParsingMode>(
            nameof(FinanceManager.Infrastructure.Statements.Files.PdfStatementFile.LineParsingMode.TextOnly),
            nameof(FinanceManager.Infrastructure.Statements.Files.PdfStatementFile.LineParsingMode.TablesOnly),
            nameof(FinanceManager.Infrastructure.Statements.Files.PdfStatementFile.LineParsingMode.TextAndTables));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void AttachmentRole_Values()
        => AssertValues<FinanceManager.Domain.Attachments.AttachmentRole>(
            nameof(FinanceManager.Domain.Attachments.AttachmentRole.Regular),
            nameof(FinanceManager.Domain.Attachments.AttachmentRole.Symbol));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void HolidayProviderKind_Values()
        => AssertValues<FinanceManager.Domain.Notifications.HolidayProviderKind>(
            nameof(FinanceManager.Domain.Notifications.HolidayProviderKind.Memory),
            nameof(FinanceManager.Domain.Notifications.HolidayProviderKind.NagerDate));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void NotificationTarget_Values()
        => AssertValues<FinanceManager.Domain.Notifications.NotificationTarget>(
            nameof(FinanceManager.Domain.Notifications.NotificationTarget.HomePage),
            nameof(FinanceManager.Domain.Notifications.NotificationTarget.Dashboard),
            nameof(FinanceManager.Domain.Notifications.NotificationTarget.Modal),
            nameof(FinanceManager.Domain.Notifications.NotificationTarget.Toast));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void NotificationType_Values()
        => AssertValues<FinanceManager.Domain.Notifications.NotificationType>(
            nameof(FinanceManager.Domain.Notifications.NotificationType.MonthlyReminder),
            nameof(FinanceManager.Domain.Notifications.NotificationType.EventDriven),
            nameof(FinanceManager.Domain.Notifications.NotificationType.SystemAlert));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ReportEntityGroup_Values()
        => AssertValues<FinanceManager.Domain.Reports.ReportEntityGroup>(
            nameof(FinanceManager.Domain.Reports.ReportEntityGroup.Account),
            nameof(FinanceManager.Domain.Reports.ReportEntityGroup.Contact),
            nameof(FinanceManager.Domain.Reports.ReportEntityGroup.SavingsPlan),
            nameof(FinanceManager.Domain.Reports.ReportEntityGroup.Security));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void BackupApplyStatus_Values()
        => AssertValues<FinanceManager.Application.Backups.BackupApplyStatus>(
            nameof(FinanceManager.Application.Backups.BackupApplyStatus.Succeeded),
            nameof(FinanceManager.Application.Backups.BackupApplyStatus.NotFound),
            nameof(FinanceManager.Application.Backups.BackupApplyStatus.InvalidBackup),
            nameof(FinanceManager.Application.Backups.BackupApplyStatus.ConfirmationRequired),
            nameof(FinanceManager.Application.Backups.BackupApplyStatus.ImportFailed));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PostingExportFormat_Values()
        => AssertValues<FinanceManager.Application.Reports.PostingExportFormat>(
            nameof(FinanceManager.Application.Reports.PostingExportFormat.Csv),
            nameof(FinanceManager.Application.Reports.PostingExportFormat.Xlsx));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void SecurityPriceRefreshStatus_Values()
        => AssertValues<FinanceManager.Application.Securities.SecurityPriceRefreshStatus>(
            nameof(FinanceManager.Application.Securities.SecurityPriceRefreshStatus.Stored),
            nameof(FinanceManager.Application.Securities.SecurityPriceRefreshStatus.NoData),
            nameof(FinanceManager.Application.Securities.SecurityPriceRefreshStatus.ProviderError));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpAccessLevel_Values()
        => AssertValues<FinanceManager.Domain.Mcp.McpAccessLevel>(
            nameof(FinanceManager.Domain.Mcp.McpAccessLevel.Analyse),
            nameof(FinanceManager.Domain.Mcp.McpAccessLevel.Assistent),
            nameof(FinanceManager.Domain.Mcp.McpAccessLevel.Sachbearbeiter),
            nameof(FinanceManager.Domain.Mcp.McpAccessLevel.Buchhalter),
            nameof(FinanceManager.Domain.Mcp.McpAccessLevel.Individuell));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpDataType_Values()
        => AssertValues<FinanceManager.Domain.Mcp.McpDataType>(
            nameof(FinanceManager.Domain.Mcp.McpDataType.Accounts),
            nameof(FinanceManager.Domain.Mcp.McpDataType.AccountTypes),
            nameof(FinanceManager.Domain.Mcp.McpDataType.StatementImports),
            nameof(FinanceManager.Domain.Mcp.McpDataType.StatementDrafts),
            nameof(FinanceManager.Domain.Mcp.McpDataType.Postings),
            nameof(FinanceManager.Domain.Mcp.McpDataType.Contacts),
            nameof(FinanceManager.Domain.Mcp.McpDataType.ContactCategories),
            nameof(FinanceManager.Domain.Mcp.McpDataType.SavingsPlans),
            nameof(FinanceManager.Domain.Mcp.McpDataType.SavingsPlanCategories),
            nameof(FinanceManager.Domain.Mcp.McpDataType.Securities),
            nameof(FinanceManager.Domain.Mcp.McpDataType.SecurityCategories),
            nameof(FinanceManager.Domain.Mcp.McpDataType.Budgets),
            nameof(FinanceManager.Domain.Mcp.McpDataType.BudgetCategories),
            nameof(FinanceManager.Domain.Mcp.McpDataType.BudgetRules),
            nameof(FinanceManager.Domain.Mcp.McpDataType.Reports),
            nameof(FinanceManager.Domain.Mcp.McpDataType.KpiConfigurations),
            nameof(FinanceManager.Domain.Mcp.McpDataType.Attachments),
            nameof(FinanceManager.Domain.Mcp.McpDataType.AttachmentCategories),
            nameof(FinanceManager.Domain.Mcp.McpDataType.Administration));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpRightKind_Values()
        => AssertValues<FinanceManager.Domain.Mcp.McpRightKind>(
            nameof(FinanceManager.Domain.Mcp.McpRightKind.Read),
            nameof(FinanceManager.Domain.Mcp.McpRightKind.Suggest),
            nameof(FinanceManager.Domain.Mcp.McpRightKind.Complete),
            nameof(FinanceManager.Domain.Mcp.McpRightKind.Modify),
            nameof(FinanceManager.Domain.Mcp.McpRightKind.Create),
            nameof(FinanceManager.Domain.Mcp.McpRightKind.Book),
            nameof(FinanceManager.Domain.Mcp.McpRightKind.Delete));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpApprovalMode_Values()
        => AssertValues<FinanceManager.Domain.Mcp.McpApprovalMode>(
            nameof(FinanceManager.Domain.Mcp.McpApprovalMode.PerAction),
            nameof(FinanceManager.Domain.Mcp.McpApprovalMode.PreApproved),
            nameof(FinanceManager.Domain.Mcp.McpApprovalMode.Granular));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PreApprovalKind_Values()
        => AssertValues<FinanceManager.Domain.Mcp.PreApprovalKind>(
            nameof(FinanceManager.Domain.Mcp.PreApprovalKind.None),
            nameof(FinanceManager.Domain.Mcp.PreApprovalKind.AccessPreApproved),
            nameof(FinanceManager.Domain.Mcp.PreApprovalKind.GrantPreApproved));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpAccessStatus_Values()
        => AssertValues<FinanceManager.Domain.Mcp.McpAccessStatus>(
            nameof(FinanceManager.Domain.Mcp.McpAccessStatus.Active),
            nameof(FinanceManager.Domain.Mcp.McpAccessStatus.Deactivated),
            nameof(FinanceManager.Domain.Mcp.McpAccessStatus.Revoked));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpAuditCategory_Values()
        => AssertValues<FinanceManager.Domain.Mcp.McpAuditCategory>(
            nameof(FinanceManager.Domain.Mcp.McpAuditCategory.ToolCall),
            nameof(FinanceManager.Domain.Mcp.McpAuditCategory.DataChange),
            nameof(FinanceManager.Domain.Mcp.McpAuditCategory.AccessEvent),
            nameof(FinanceManager.Domain.Mcp.McpAuditCategory.ApprovalEvent),
            nameof(FinanceManager.Domain.Mcp.McpAuditCategory.SecurityEvent));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpToolSecurityClass_Values()
        => AssertValues<FinanceManager.Domain.Mcp.McpToolSecurityClass>(
            nameof(FinanceManager.Domain.Mcp.McpToolSecurityClass.Lesend),
            nameof(FinanceManager.Domain.Mcp.McpToolSecurityClass.Vorschlagend),
            nameof(FinanceManager.Domain.Mcp.McpToolSecurityClass.Schreibvorbereitend),
            nameof(FinanceManager.Domain.Mcp.McpToolSecurityClass.Genehmigungspflichtig));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpAccessVerdict_Values()
        => AssertValues<FinanceManager.Application.Mcp.McpAccessVerdict>(
            nameof(FinanceManager.Application.Mcp.McpAccessVerdict.Allowed),
            nameof(FinanceManager.Application.Mcp.McpAccessVerdict.Denied),
            nameof(FinanceManager.Application.Mcp.McpAccessVerdict.NotFound));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void McpDispatchResultKind_Values()
        => AssertValues<FinanceManager.Web.Mcp.McpDispatchResultKind>(
            nameof(FinanceManager.Web.Mcp.McpDispatchResultKind.Success),
            nameof(FinanceManager.Web.Mcp.McpDispatchResultKind.DefinedError),
            nameof(FinanceManager.Web.Mcp.McpDispatchResultKind.ProtocolError),
            nameof(FinanceManager.Web.Mcp.McpDispatchResultKind.ToolError));

    /// <summary>
    /// Verifies the declared values of the internal report group-key target enum.
    /// </summary>
    [Fact]
    public void ReportGroupKeyTargetKind_Values()
    {
        var enumType = typeof(FinanceManager.Infrastructure.Reports.ReportPostingsQueryService).Assembly
            .GetType("FinanceManager.Infrastructure.Reports.ReportGroupKeyTargetKind");
        Assert.NotNull(enumType);
        Assert.Equal(
            new[] { "Category", "Entity", "Total", "Type" },
            Enum.GetNames(enumType!).OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ProjectionPattern_Values()
    {
        var enumType = typeof(FinanceManager.Infrastructure.Reports.ReportPostingsQueryService).Assembly
            .GetType("FinanceManager.Infrastructure.Reports.ProjectionPattern");
        Assert.NotNull(enumType);
        Assert.Equal(
            new[] { "Annual", "Irregular", "Monthly", "Quarterly" },
            Enum.GetNames(enumType!).OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ReportPostingsPeriod_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Reports.ReportPostingsPeriod>(
            nameof(FinanceManager.Shared.Dtos.Reports.ReportPostingsPeriod.Current),
            nameof(FinanceManager.Shared.Dtos.Reports.ReportPostingsPeriod.Previous),
            nameof(FinanceManager.Shared.Dtos.Reports.ReportPostingsPeriod.YearAgo));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PortfolioTileId_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Portfolio.PortfolioTileId>(
            nameof(FinanceManager.Shared.Dtos.Portfolio.PortfolioTileId.Structure),
            nameof(FinanceManager.Shared.Dtos.Portfolio.PortfolioTileId.Performance),
            nameof(FinanceManager.Shared.Dtos.Portfolio.PortfolioTileId.Cashflow),
            nameof(FinanceManager.Shared.Dtos.Portfolio.PortfolioTileId.Risk),
            nameof(FinanceManager.Shared.Dtos.Portfolio.PortfolioTileId.DepotDevelopment));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ReportChartType_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Reports.ReportChartType>(
            nameof(FinanceManager.Shared.Dtos.Reports.ReportChartType.HistoricalSum),
            nameof(FinanceManager.Shared.Dtos.Reports.ReportChartType.Allocation),
            nameof(FinanceManager.Shared.Dtos.Reports.ReportChartType.Pie));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void ReportChartPosition_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Reports.ReportChartPosition>(
            nameof(FinanceManager.Shared.Dtos.Reports.ReportChartPosition.AboveTable),
            nameof(FinanceManager.Shared.Dtos.Reports.ReportChartPosition.BelowTable));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void SecurityDataInconsistencyKind_Values()
        => AssertValues<FinanceManager.Shared.Dtos.Securities.SecurityDataInconsistencyKind>(
            nameof(FinanceManager.Shared.Dtos.Securities.SecurityDataInconsistencyKind.CounterpartMissing),
            nameof(FinanceManager.Shared.Dtos.Securities.SecurityDataInconsistencyKind.CounterpartNotLinkedBack),
            nameof(FinanceManager.Shared.Dtos.Securities.SecurityDataInconsistencyKind.CounterpartMismatch),
            nameof(FinanceManager.Shared.Dtos.Securities.SecurityDataInconsistencyKind.GroupPartiallyReversed),
            nameof(FinanceManager.Shared.Dtos.Securities.SecurityDataInconsistencyKind.UnlinkedReversal),
            nameof(FinanceManager.Shared.Dtos.Securities.SecurityDataInconsistencyKind.PhantomPosition));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void AccountBaselineCaptureAbortStage_Values()
        => AssertValues<FinanceManager.Application.Accounts.AccountBaselineCaptureAbortStage>(
            nameof(FinanceManager.Application.Accounts.AccountBaselineCaptureAbortStage.BeforeDataChanges),
            nameof(FinanceManager.Application.Accounts.AccountBaselineCaptureAbortStage.AfterDataImport));
    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PostingReversalMode_Values()
        => AssertValues<FinanceManager.Domain.Postings.PostingReversalMode>(
            nameof(FinanceManager.Domain.Postings.PostingReversalMode.ExcludeReversalPairs),
            nameof(FinanceManager.Domain.Postings.PostingReversalMode.IncludeAll),
            nameof(FinanceManager.Domain.Postings.PostingReversalMode.Netted));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PostingAggregationInterval_Values()
        => AssertValues<FinanceManager.Domain.Postings.PostingAggregationInterval>(
            nameof(FinanceManager.Domain.Postings.PostingAggregationInterval.Day),
            nameof(FinanceManager.Domain.Postings.PostingAggregationInterval.Month),
            nameof(FinanceManager.Domain.Postings.PostingAggregationInterval.Year));

    /// <summary>
    /// Verifies the declared values of the enum covered by this test.
    /// </summary>
    [Fact]
    public void PostingDateKind_Values()
        => AssertValues<FinanceManager.Domain.Postings.PostingDateKind>(
            nameof(FinanceManager.Domain.Postings.PostingDateKind.Booking),
            nameof(FinanceManager.Domain.Postings.PostingDateKind.Valuta));
}
