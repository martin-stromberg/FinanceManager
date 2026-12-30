using FinanceManager.Domain.Attachments;
using FinanceManager.Domain.Contacts;
using FinanceManager.Shared;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.ViewModels.Accounts
{
    // Card VM: builds key/value pairs for a single bank account

    /// <summary>
    /// View model for the account detail card displayed in the UI.
    /// Responsible for loading a single account, building the card record and handling save / delete actions.
    /// </summary>
    [FinanceManager.Web.ViewModels.Common.CardRoute("accounts")]
    public sealed class BankAccountCardViewModel : BaseCardViewModel<(string Key, string Value)>, FinanceManager.Web.ViewModels.Common.IDeletableViewModel
    {
        /// <summary>
        /// Initializes a new instance of <see cref="BankAccountCardViewModel"/>.
        /// </summary>
        /// <param name="sp">Service provider used to resolve required services such as the API client and localizer.</param>
        public BankAccountCardViewModel(IServiceProvider sp)
            : base(sp)
        {
        }

        /// <summary>
        /// Identifier of the currently loaded account.
        /// </summary>
        public Guid Id { get; private set; }

        private AggregateBarChartViewModel? _chartViewModel;
        private Guid _chartViewModelAccountId;
        private bool _chartViewModelInitialized;

        /// <summary>
        /// DTO representing the currently loaded account or <c>null</c> when none is loaded.
        /// </summary>
        public AccountDto? Account { get; private set; }

        /// <summary>
        /// Current list of linked sub-IBANs for the collection account.
        /// </summary>
        /// <returns>The result.</returns>
        public IReadOnlyList<string> LinkedIbans { get; private set; } = Array.Empty<string>();

        /// <summary>
        /// Input value for the new IBAN to add to the collection account.
        /// </summary>
        public string NewLinkedIban { get; set; } = string.Empty;

        /// <summary>
        /// Current list of posting rules (Kontierungsregeln) of the account.
        /// </summary>
        /// <returns>The result.</returns>
        public IReadOnlyList<AccountPostingRuleDto> PostingRules { get; private set; } = [];

        /// <summary>
        /// Input value for the text field a new posting rule matches against.
        /// </summary>
        public PostingRuleField NewPostingRuleField { get; set; } = PostingRuleField.Subject;

        /// <summary>
        /// Input value for the pattern of a new posting rule.
        /// </summary>
        public string NewPostingRulePattern { get; set; } = string.Empty;

        /// <summary>
        /// Input value for the posting type a new rule assigns.
        /// </summary>
        public BankPostingType NewPostingRuleType { get; set; } = BankPostingType.Interest;

        /// <summary>
        /// Input value for the evaluation order of a new posting rule (<c>null</c>/empty = append at the end).
        /// When editing an existing rule this holds the rule's current position (including 0).
        /// </summary>
        public int? NewPostingRuleOrderIndex { get; set; }

        // Name of the persisted bank contact as loaded by BuildCardRecordsAsync — needed by the
        // stillSameContact rule in ValidateFieldValue (text-commit path of the lookup input).
        private string _loadedBankContactName = string.Empty;

        // Description of the persisted bank contact — restored when a pending selection returns
        // to the persisted contact (stillSameContact rule in ValidateFieldValue/ValidateLookupField).
        private string? _loadedBankContactDescription;

        /// <summary>
        /// Restricts the background task status panel to the posting type re-evaluation task of this account.
        /// </summary>
        public override BackgroundTaskType[]? VisibleBackgroundTaskTypes => new[] { BackgroundTaskType.ReevaluatePostingTypes };

        /// <summary>
        /// Effective value of the IsCollectionAccount flag, taking pending edits into account.
        /// Returns the pending value if the user has toggled the checkbox without saving, otherwise the saved value.
        /// </summary>
        public bool EffectiveIsCollectionAccount =>
            _pendingFieldValues.TryGetValue("Card_Caption_Account_IsCollectionAccount", out var pv) && pv is bool b
                ? b
                : Account?.IsCollectionAccount ?? false;

        /// <summary>
        /// Card title shown in the UI. Falls back to the base title when no account is loaded.
        /// </summary>
        public override string Title => Account?.Name ?? base.Title;

        /// <summary>
        /// Loads account data and builds the card record for the specified <paramref name="id"/>.
        /// When <paramref name="id"/> equals <see cref="Guid.Empty"/> a new blank DTO is prepared for creation.
        /// </summary>
        /// <param name="id">Account identifier to load.</param>
        /// <returns>A task that completes when loading has finished. The view model state (Loading/Error/CardRecord) is updated accordingly.</returns>
        public override async Task LoadAsync(Guid id)
        {
            Id = id;
            Loading = true; SetError(null, null); RaiseStateChanged();
            var api = ServiceProvider.GetRequiredService<IApiClient>();
            try
            {
                if (id == Guid.Empty)
                {
                    Account = new AccountDto(Guid.Empty, string.Empty, AccountType.Giro, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true);
                    InfoBoxes = Array.Empty<CardInfoBox>();
                    CardRecord = await BuildCardRecordsAsync(Account);
                    return;
                }

                Account = await api.GetAccountAsync(id);
                if (Account == null)
                {
                    SetError(api.LastErrorCode ?? "Error_AccountNotFound", api.LastError ?? string.Empty);
                    CardRecord = new CardRecord(new List<CardField>());
                    InfoBoxes = Array.Empty<CardInfoBox>();
                    return;
                }
                LinkedIbans = Account.LinkedIbans;
                await LoadPostingRulesAsync();
                AggregateSplitSeriesDto? split = null;
                try
                {
                    split = await api.Accounts_GetAggregateSplitAsync(id);
                }
                catch
                {
                    // split data is optional — the key-figure box renders defined empty states
                }
                if (split != null)
                {
                    // The key figures and the chart consume the same canonical split response.
                    // Sharing it halves the number of full posting scans for this page without
                    // changing either result.
                    GetOrCreateChartViewModel().SetSingleSeriesFromSplitData(split);
                }
                InfoBoxes = BuildInfoBoxes(Account, split);
                CardRecord = await BuildCardRecordsAsync(Account);
            }
            catch (Exception ex)
            {
                CardRecord = new CardRecord(new List<CardField>());
                InfoBoxes = Array.Empty<CardInfoBox>();
                SetError(api.LastErrorCode ?? "Error_Unhandled", api.LastError ?? ex.Message);
            }
            finally { Loading = false; RaiseStateChanged(); }
        }

        /// <summary>
        /// Deletes the currently loaded account.
        /// </summary>
        /// <returns>
        /// A task that resolves to <c>true</c> when the account was successfully deleted; otherwise <c>false</c>.
        /// </returns>
        public override async Task<bool> DeleteAsync()
        {
            if (Account == null) return false;
            if (!await ConfirmationService.ConfirmAsync(new(
                TitleResourceKey: "Confirmation_Delete_Title",
                MessageResourceKey: "Confirmation_Delete_Message",
                Severity: ConfirmationSeverity.Critical)))
            {
                return false;
            }

            Loading = true; SetError(null, null); RaiseStateChanged();
            try
            {
                var ok = await ApiClient.DeleteAccountAsync(Id);
                if (!ok) { SetError(ApiClient.LastErrorCode ?? null, ApiClient.LastError ?? "Delete failed"); return false; }
                RaiseUiActionRequested("Deleted");
                return true;
            }
            catch (Exception ex) { SetError(ApiClient.LastErrorCode ?? null, ApiClient.LastError ?? ex.Message); return false; }
            finally { Loading = false; RaiseStateChanged(); }
        }

        /// <summary>
        /// Provides an optional chart view model used by the UI to show account aggregates.
        /// </summary>
        public override AggregateBarChartViewModel? ChartViewModel
        {
            get
            {
                // During the initial card load the split response is still being fetched for the key
                // figures. Rendering the chart already at that point would start the identical endpoint
                // request concurrently; once a data set exists the chart may stay visible through later
                // busy phases (for example save) without a reload.
                if (Loading && _chartViewModel?.HasLoadedData != true)
                {
                    return null;
                }

                return GetOrCreateChartViewModel();
            }
        }

        /// <summary>
        /// Returns the stable chart instance for the current account, creating it on first use.
        /// Internal load code uses this direct path because the public chart is intentionally hidden
        /// while the first split response is still in flight.
        /// </summary>
        /// <returns>The stable chart view model.</returns>
        private AggregateBarChartViewModel GetOrCreateChartViewModel()
        {
            // The chart view model must be stable across renders. Recreating it in the getter
            // resets HasLoadedData and makes the component repeat its expensive aggregate request
            // after every parent render.
            if (!_chartViewModelInitialized || _chartViewModelAccountId != Id)
            {
                var title = Localizer?["Chart_Title_Account_Aggregates"] ?? "Account";
                var endpoint = $"api/accounts/{Id}/aggregates/split";
                _chartViewModel = new AggregateBarChartViewModel(ServiceProvider, endpoint, title, take: 36)
                {
                    DataKind = ChartDataKind.SingleSeriesFromSplit,
                    HideIntervalSelector = true,
                    RenderAsPanel = true,
                    TitleIcon = "chart",
                    ThinBarsOnNarrow = true,
                    TotalIconSymbols = new string?[] { "download", "upload" },
                    PositiveColor = "#34d399",
                    NegativeColor = "#f87171"
                };
                _chartViewModelAccountId = Id;
                _chartViewModelInitialized = true;
            }
            return _chartViewModel!;
        }

        /// <summary>
        /// Builds the typed system info boxes of the account card: the key-figure box (balance,
        /// month-over-month change, monthly booking sums) and — only for existing accounts — the
        /// symbol box with its context-menu callbacks.
        /// </summary>
        /// <param name="a">Currently loaded account DTO.</param>
        /// <param name="split">Split aggregate series or <c>null</c> when the endpoint returned no data.</param>
        /// <returns>The populated info boxes (empty when only the placeholder account exists).</returns>
        private IReadOnlyList<CardInfoBox> BuildInfoBoxes(AccountDto a, AggregateSplitSeriesDto? split)
        {
            var boxes = new List<CardInfoBox>();
            var culture = System.Globalization.CultureInfo.CurrentUICulture;

            // No split data at all (endpoint failure) means "no figure", not "0,00 €" — the
            // current-month entry then renders the same "–" empty state as the previous month.
            decimal? currentNet = split == null ? null : split.CurrentMonthIncome + split.CurrentMonthExpense;
            decimal? previousNet = null;
            if (split != null && (split.PreviousMonthIncome != null || split.PreviousMonthExpense != null))
            {
                previousNet = (split.PreviousMonthIncome ?? 0m) + (split.PreviousMonthExpense ?? 0m);
            }

            var keyFigures = new KeyValueInfoBox
            {
                TitleResourceKey = string.Empty,
                MainValueLabel = Localizer?["Card_InfoBox_Balance_Label"].Value ?? "Current balance",
                MainValue = a.CurrentBalance.ToString("C", culture),
                MainValueTone = a.CurrentBalance < 0m ? InfoValueTone.Negative : InfoValueTone.Neutral
            };

            // Month-over-month change of the net posting sum: difference plus percentage vs. the
            // previous month (percent hidden when the previous month sum is zero or missing).
            if (previousNet.HasValue)
            {
                var diff = (currentNet ?? 0m) - previousNet.Value;
                var diffText = (diff > 0m ? "+" : string.Empty) + diff.ToString("C", culture);
                if (previousNet.Value != 0m)
                {
                    var pct = Math.Round(diff / Math.Abs(previousNet.Value) * 100m, 1);
                    diffText += $" ({(pct > 0m ? "+" : string.Empty)}{pct.ToString("0.0", culture)} %)";
                }
                // Name the comparison basis (net posting sums, not the balance) so the delta is
                // not mistaken for a balance change.
                var changeFormat = Localizer?["Card_InfoBox_ChangeVsPreviousMonth"].Value ?? "Net bookings {0} vs. previous month";
                keyFigures.InfoText = string.Format(culture, changeFormat, diffText);
                keyFigures.InfoTextTone = diff > 0m ? InfoValueTone.Positive : diff < 0m ? InfoValueTone.Negative : InfoValueTone.Neutral;
            }
            else
            {
                keyFigures.InfoText = Localizer?["Card_InfoBox_NoComparison"].Value ?? "No comparison data";
                keyFigures.InfoTextTone = InfoValueTone.Neutral;
            }

            var now = DateTime.UtcNow;
            var currentMonthStart = new DateTime(now.Year, now.Month, 1);
            var previousMonthStart = currentMonthStart.AddMonths(-1);
            var monthLabelFormat = Localizer?["Card_InfoBox_MonthSum_Label"].Value ?? "Net bookings {0}";
            keyFigures.Entries = new[]
            {
                new InfoBoxEntry(
                    string.Format(culture, monthLabelFormat, currentMonthStart.ToString("MMMM", culture)),
                    currentNet?.ToString("C", culture) ?? "–",
                    currentNet.HasValue
                        ? (currentNet.Value > 0m ? InfoValueTone.Positive : currentNet.Value < 0m ? InfoValueTone.Negative : InfoValueTone.Neutral)
                        : InfoValueTone.Neutral),
                new InfoBoxEntry(
                    string.Format(culture, monthLabelFormat, previousMonthStart.ToString("MMMM", culture)),
                    previousNet?.ToString("C", culture) ?? "\u2013",
                    previousNet.HasValue
                        ? (previousNet.Value > 0m ? InfoValueTone.Positive : previousNet.Value < 0m ? InfoValueTone.Negative : InfoValueTone.Neutral)
                        : InfoValueTone.Neutral)
            };
            boxes.Add(keyFigures);

            // Symbol box — not rendered for a new, unsaved account.
            if (a.Id != Guid.Empty)
            {
                var symbolId = a.SymbolAttachmentId;
                var uploadAllowed = IsSymbolUploadAllowed();
                boxes.Add(new SymbolInfoBox
                {
                    TitleResourceKey = "Card_InfoBox_Symbol_Title",
                    SymbolAttachmentId = symbolId,
                    PlaceholderSymbol = "image",
                    ShowView = symbolId.HasValue,
                    AllowUpload = uploadAllowed,
                    AllowStandard = uploadAllowed,
                    OnViewRequested = () =>
                    {
                        if (!symbolId.HasValue) { return Task.CompletedTask; }
                        var spec = new UiOverlaySpec(
                            typeof(FinanceManager.Web.Components.Shared.SymbolPreviewPanel),
                            new Dictionary<string, object?>
                            {
                                ["SymbolAttachmentId"] = symbolId.Value,
                                ["OverlayTitle"] = Localizer?["SymbolPreview_Title"].Value ?? "Symbol"
                            });
                        RaiseUiActionRequested("ViewSymbol", spec);
                        return Task.CompletedTask;
                    },
                    OnUploadAsync = async (stream, fileName, contentType) =>
                    {
                        var assignedId = await ValidateSymbolAsync(stream, fileName, contentType);
                        if (!assignedId.HasValue)
                        {
                            // Upload or assignment failed inside ValidateSymbolAsync — surface it
                            // via the card error banner instead of failing silently.
                            SetError("Err_Symbol_UploadFailed", ApiClient.LastError);
                            RaiseStateChanged();
                        }
                    },
                    OnUploadFailedAsync = ex =>
                    {
                        // Failure before the upload even reached the view model (e.g. oversize file).
                        SetError("Err_Symbol_UploadFailed", ApiClient.LastError ?? ex.Message);
                        RaiseStateChanged();
                        return Task.CompletedTask;
                    },
                    OnChooseStandardRequested = () =>
                    {
                        var spec = new UiOverlaySpec(
                            typeof(FinanceManager.Web.Components.Shared.StandardSymbolPickerPanel),
                            new Dictionary<string, object?>
                            {
                                ["OnPickAsync"] = (Func<Guid, Task>)(pickedId => AssignNewSymbolAsync(pickedId)),
                                ["OverlayTitle"] = Localizer?["SymbolPicker_Title"].Value ?? "Choose symbol"
                            });
                        RaiseUiActionRequested("ChooseStandardSymbol", spec);
                        return Task.CompletedTask;
                    }
                });
            }

            return boxes;
        }

        private async Task<CardRecord> BuildCardRecordsAsync(AccountDto a)
        {
            // Build record from authoritative source (Account + contact lookup). Pending values are applied afterwards via ApplyPendingValues.
            var bankContactName = string.Empty;
            string? bankContactDescription = null;
            if (a.BankContactId != Guid.Empty)
            {
                try
                {
                    var api = ServiceProvider.GetRequiredService<IApiClient>();
                    var c = await api.Contacts_GetAsync(a.BankContactId);
                    if (c != null)
                    {
                        bankContactName = c.Name;
                        bankContactDescription = c.Description;
                    }
                }
                catch
                {
                    // ignore
                }
            }
            _loadedBankContactName = bankContactName;
            _loadedBankContactDescription = bankContactDescription;

            // The description belongs to the displayed contact only: when a pending (unsaved)
            // selection points at a different contact, the loaded description must not render
            // under the other contact's name.
            if (_pendingFieldValues.TryGetValue("Card_Caption_Account_Contact", out var pendingContact) && pendingContact != null)
            {
                var stillSameContact = pendingContact switch
                {
                    LookupItem li => li.Key == a.BankContactId,
                    string s => string.Equals(s, bankContactName, StringComparison.Ordinal),
                    _ => false
                };
                if (!stillSameContact) { bankContactDescription = null; }
            }

            // Effective type including a pending (unsaved) change — drives the rule-bound info text.
            var effectiveType = a.Type;
            if (_pendingFieldValues.TryGetValue("Card_Caption_Account_Type", out var pendingType)
                && pendingType is string pendingTypeText
                && TryParseAccountType(pendingTypeText, out var parsedPendingType))
            {
                effectiveType = parsedPendingType;
            }

            var nameField = new CardField("Card_Caption_Account_Name", CardFieldKind.Text, text: a.Name ?? string.Empty, editable: true, icon: "tag");
            var ibanField = new CardField("Card_Caption_Account_Iban", CardFieldKind.Text, text: a.Iban ?? string.Empty, editable: true, icon: "key");
            var typeField = new CardField("Card_Caption_Account_Type", CardFieldKind.Text, text: a.Type.ToString(), editable: true, lookupType: "Enum:AccountType", icon: "layers",
                infoText: RuleBoundAccountTypes.IsRuleBound(effectiveType) ? "Card_FieldInfo_AccountType_RuleBound" : null);
            var contactField = new CardField("Card_Caption_Account_Contact", CardFieldKind.Text, text: bankContactName, editable: true, lookupType: "Contact", lookupField: "Name", valueId: a.BankContactId, lookupFilter: "Type=Bank", icon: "bank",
                infoText: bankContactDescription);
            var expectationField = new CardField("Card_Caption_Account_SavingsPlanExpectation", CardFieldKind.Text, text: a.SavingsPlanExpectation.ToString(), editable: true, lookupType: "Enum:SavingsPlanExpectation", icon: "calendar");
            var securityField = new CardField("Card_Caption_Account_SecurityProcessing", CardFieldKind.Boolean, boolValue: a.SecurityProcessingEnabled, editable: true, icon: "security");
            var collectionField = new CardField("Card_Caption_Account_IsCollectionAccount", CardFieldKind.Boolean, boolValue: a.IsCollectionAccount, editable: true, icon: "groups");

            // Symbol field intentionally omitted — replaced by the SymbolInfoBox next to the panel.
            // The current balance is no master-data field either — it lives in the key-figure box.
            var fields = new List<CardField>
            {
                nameField, typeField, ibanField, contactField, expectationField, securityField, collectionField
            };

            var rows = new List<CardRow>
            {
                new CardRow(new CardField[] { nameField, typeField }),
                new CardRow(new CardField[] { ibanField }),
                new CardRow(new CardField[] { contactField }),
                new CardRow(new CardField[] { expectationField }),
                new CardRow(new CardField[] { securityField, collectionField })
            };

            var record = new CardRecord(fields, a, rows);
            record = ApplyEnumTranslations(record);
            return ApplyPendingValues(record);
        }

        /// <summary>
        /// Parses an <see cref="AccountType"/> from either the raw enum member name or the localized
        /// member name produced by the enum select (<c>EnumType_AccountType_*</c> resources).
        /// </summary>
        /// <param name="text">Raw or localized member name.</param>
        /// <param name="type">Parsed account type when successful.</param>
        /// <returns><c>true</c> when the text could be resolved to a member.</returns>
        private bool TryParseAccountType(string? text, out AccountType type)
        {
            type = Account?.Type ?? AccountType.Giro;
            if (string.IsNullOrWhiteSpace(text)) { return false; }
            if (Enum.TryParse<AccountType>(text, ignoreCase: true, out var parsed)) { type = parsed; return true; }
            foreach (var v in Enum.GetValues<AccountType>())
            {
                var key = $"EnumType_AccountType_{v}";
                var val = Localizer?[key];
                if (val != null && !string.IsNullOrWhiteSpace(val.Value) && string.Equals(val.Value, text, StringComparison.OrdinalIgnoreCase))
                {
                    type = v;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Extends pending-value tracking: switching the account type in the dropdown immediately
        /// re-evaluates the rule-bound-type info text so the hint appears/disappears with the
        /// selection instead of only after the next save. Changing the bank contact drops its
        /// info text — the loaded description belongs to the previously selected contact only.
        /// </summary>
        /// <param name="field">The card field being edited.</param>
        /// <param name="newValue">The new pending value (raw enum name or localized member name).</param>
        public override void ValidateFieldValue(CardField field, object? newValue)
        {
            base.ValidateFieldValue(field, newValue);
            if (field?.LabelKey == "Card_Caption_Account_Contact")
            {
                // Text-commit path of the lookup input: the loaded description only survives when
                // the committed name still refers to the persisted contact — the same
                // stillSameContact rule BuildCardRecordsAsync and ValidateLookupField apply.
                var stillSameContact = field.ValueId == Account?.BankContactId
                    && string.Equals(newValue as string, _loadedBankContactName, StringComparison.Ordinal);
                field.InfoText = stillSameContact ? _loadedBankContactDescription : null;
                return;
            }
            if (field?.LabelKey != "Card_Caption_Account_Type") { return; }
            var typeText = newValue as string ?? field.Text;
            field.InfoText = TryParseAccountType(typeText, out var effectiveType) && RuleBoundAccountTypes.IsRuleBound(effectiveType)
                ? "Card_FieldInfo_AccountType_RuleBound"
                : null;
        }

        /// <summary>
        /// Lookup selections bypass <see cref="ValidateFieldValue"/> — picking a different bank
        /// contact from the dropdown must drop the loaded contact description as well (it belongs
        /// to the previously selected contact only). Re-selecting the persisted contact keeps the
        /// info text — the same rule <c>BuildCardRecordsAsync</c> applies to pending values.
        /// </summary>
        /// <param name="field">The card field representing the lookup.</param>
        /// <param name="item">Selected lookup item or <c>null</c> to clear.</param>
        public override void ValidateLookupField(CardField field, LookupItem? item)
        {
            base.ValidateLookupField(field, item);
            if (field?.LabelKey == "Card_Caption_Account_Contact")
            {
                field.InfoText = item != null && item.Key == Account?.BankContactId
                    ? _loadedBankContactDescription
                    : null;
            }
        }

        private AccountDto BuildDto(CardRecord? record)
        {
            var name = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_Name")?.Text ?? Account?.Name ?? string.Empty;
            var iban = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_Iban")?.Text ?? Account?.Iban ?? string.Empty;
            var typeText = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_Type")?.Text;
            AccountType type = Account?.Type ?? AccountType.Giro;
            if (TryParseAccountType(typeText, out var parsedType))
            {
                type = parsedType;
            }

            var spText = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_SavingsPlanExpectation")?.Text;
            var enumType = typeof(SavingsPlanExpectation);
            SavingsPlanExpectation spExpectation = Account?.SavingsPlanExpectation ?? SavingsPlanExpectation.Optional;
            if (!string.IsNullOrWhiteSpace(spText))
            {
                foreach (var v in Enum.GetValues<SavingsPlanExpectation>())
                {
                    var key = $"EnumType_{enumType.Name}_{v}";
                    var val = Localizer?[key];
                    if (val != null && !string.IsNullOrWhiteSpace(val.Value) && string.Equals(val.Value, spText, StringComparison.OrdinalIgnoreCase))
                    {
                        spExpectation = v;
                        break;
                    }
                }
                if (!Enum.TryParse<SavingsPlanExpectation>(spText, ignoreCase: true, out var parsedSp))
                {
                    // parsedSp not used
                }
                else
                {
                    spExpectation = parsedSp;
                }
            }

            var symbolId = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_Symbol")?.SymbolId ?? Account?.SymbolAttachmentId;
            var bankContactId = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_Contact")?.ValueId ?? Account?.BankContactId ?? Guid.Empty;
            var securityProcessing = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_SecurityProcessing")?.BoolValue
                ?? Account?.SecurityProcessingEnabled
                ?? true;

            var isCollectionAccount = record?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_Account_IsCollectionAccount")?.BoolValue
                ?? Account?.IsCollectionAccount
                ?? false;

            return new AccountDto(Account?.Id ?? Guid.Empty, name, type, string.IsNullOrWhiteSpace(iban) ? null : iban, Account?.CurrentBalance ?? 0m, bankContactId, symbolId, spExpectation, securityProcessing)
            {
                Name = name,
                Type = type,
                Iban = string.IsNullOrWhiteSpace(iban) ? null : iban,
                SymbolAttachmentId = symbolId,
                BankContactId = bankContactId,
                SavingsPlanExpectation = spExpectation,
                SecurityProcessingEnabled = securityProcessing,
                IsCollectionAccount = isCollectionAccount,
                CurrentBalance = Account?.CurrentBalance ?? 0m,
                Id = Account?.Id ?? Guid.Empty
            };
        }

        /// <summary>
        /// Returns the ribbon actions/tabs available for this card view and their labels (localized by the provided <paramref name="localizer"/>).
        /// </summary>
        /// <param name="localizer">Localizer used to resolve UI labels.</param>
        /// <returns>A list of <see cref="UiRibbonRegister"/> instances describing available UI actions.</returns>
        protected override IReadOnlyList<UiRibbonRegister>? GetRibbonRegisterDefinition(IStringLocalizer localizer)
        {
            // Group: Navigieren (Back)
            var navActions = new List<UiRibbonAction>
            {
                new UiRibbonAction("Back", localizer["Ribbon_Back"].Value, "<svg><use href='icons/sprite.svg#back'/></svg>", UiRibbonItemSize.Large, false, null, () => { RaiseUiActionRequested("Back"); return Task.CompletedTask; }) { MobileShortcut = true }
            };

            var isNew = Account == null || Account.Id == Guid.Empty;

            // Group: Verwalten (Save, Reset, Delete)
            var manageActions = new List<UiRibbonAction>
            {
                new UiRibbonAction("Save", localizer["Ribbon_Save"].Value, "<svg><use href='icons/sprite.svg#save'/></svg>", UiRibbonItemSize.Large, !HasPendingChanges, null, async () => { await SavePendingAsync(); }) { MobileShortcut = true },
                new UiRibbonAction("Reset", localizer["Ribbon_Reset"].Value, "<svg><use href='icons/sprite.svg#undo'/></svg>", UiRibbonItemSize.Small, !HasPendingChanges, null, async () => { await ResetPendingAsync(); }),
                new UiRibbonAction("Delete", localizer["Ribbon_Delete"].Value, "<svg><use href='icons/sprite.svg#trash'/></svg>", UiRibbonItemSize.Small, isNew, null, () => { RaiseUiActionRequested("Delete"); return Task.CompletedTask; })
            };

            // Effective (including unsaved) bank contact selection of the Card_Caption_Account_Contact field
            var effectiveContactId = GetEffectiveFieldGuidValue("Card_Caption_Account_Contact", Account?.BankContactId);

            // Group: Verknüpfte Informationen (OpenPostings, OpenBankContact, OpenAttachments)
            var linkedActions = new List<UiRibbonAction>
            {
                new UiRibbonAction("OpenPostings", localizer["Ribbon_OpenPostings"].Value, "<svg><use href='icons/sprite.svg#postings'/></svg>", UiRibbonItemSize.Small, Account == null, null, () => {
                    // Provide target URL as payload so the page doesn't need to know ViewModel type
                    var url = $"list/postings/account/{Id}";
                    RaiseUiActionRequested("OpenPostings", url);
                    return Task.CompletedTask;
                }),
                new UiRibbonAction("OpenBankContact", localizer["Ribbon_OpenBankContact"].Value, "<svg><use href='icons/sprite.svg#bank'/></svg>", UiRibbonItemSize.Small, Id == Guid.Empty || effectiveContactId == null, null, () => {
                    if (effectiveContactId != null)
                    {
                        var payload = $"contacts,{effectiveContactId}";
                        RaiseUiActionRequested("OpenBankContact", payload);
                    }
                    return Task.CompletedTask;
                }),
                new UiRibbonAction("OpenAttachments", localizer["Ribbon_Attachments"].Value, "<svg><use href='icons/sprite.svg#attachment'/></svg>", UiRibbonItemSize.Small, Account == null, null, () => {
                    // Request attachments overlay with ParentKind/ParentId payload
                    RequestOpenAttachments(FinanceManager.Domain.Attachments.AttachmentEntityKind.Account, Id);
                    return Task.CompletedTask;
                })
            };

            // Group: Buchungen (CreatePreliminaryDraft)
            var bookingActions = new List<UiRibbonAction>
            {
                new UiRibbonAction("CreatePreliminaryDraft", localizer["Ribbon_CreatePreliminaryDraft"].Value ?? "Vorläufige Buchungen erfassen", "<svg><use href='icons/sprite.svg#edit'/></svg>", UiRibbonItemSize.Large, isNew, null, async () => {
                    try
                    {
                        var request = new FinanceManager.Shared.Dtos.Statements.CreatePreliminaryStatementDraftRequest(Id);
                        var draft = await ApiClient.StatementDrafts_CreatePreliminaryAsync(request);
                        if (draft == null)
                        {
                            var errorCode = ApiClient.LastErrorCode;
                            if (errorCode == null || string.Equals(errorCode, "Err_NotFound", StringComparison.Ordinal))
                            {
                                errorCode = "Error_AccountNotFound";
                            }
                            SetError(errorCode, ApiClient.LastError ?? string.Empty);
                            RaiseStateChanged();
                            return;
                        }
                        var url = $"card/statement-drafts/{draft.DraftId}?quickEdit=true";
                        RaiseUiActionRequested("OpenStatementDraft", url);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)
                    {
                        SetError(ApiClient.LastErrorCode ?? "Error_Unhandled", ApiClient.LastError ?? string.Empty);
                        RaiseStateChanged();
                    }
                })
                { MobileShortcut = true },
                new UiRibbonAction("ReevaluatePostingTypes", localizer["Ribbon_ReevaluatePostingTypes"].Value ?? "Postenarten neu bewerten", "<svg><use href='icons/sprite.svg#refresh'/></svg>", UiRibbonItemSize.Small, isNew, null, async () => {
                    try
                    {
                        await ApiClient.EnqueuePostingTypeReevaluationAsync(Id);
                        // No UI action needed: the background task status panel polls the queued task itself.
                    }
                    catch (Exception ex)
                    {
                        SetError(ApiClient.LastErrorCode, ApiClient.LastError ?? ex.Message);
                        RaiseStateChanged();
                    }
                }),
                new UiRibbonAction("OpenPostingRules", localizer["Ribbon_PostingRules"].Value, "<svg><use href='icons/sprite.svg#filters'/></svg>", UiRibbonItemSize.Small, isNew, isNew ? localizer["Ribbon_PostingRules_DisabledHint"].Value : null, () => {
                    var spec = new UiOverlaySpec(
                        typeof(FinanceManager.Web.Components.Shared.PostingRulesPanel),
                        new Dictionary<string, object?>
                        {
                            ["Vm"] = this,
                            ["Localizer"] = localizer,
                            ["OverlayTitle"] = localizer["PostingRules_Section_Title"].Value,
                            ["OverlayMaxWidth"] = "min(60rem, 95vw)"
                        });
                    RaiseUiActionRequested("OpenPostingRules", spec);
                    return Task.CompletedTask;
                })
            };

            var tabs = new List<UiRibbonTab>
            {
                new UiRibbonTab(localizer["Ribbon_Group_Navigation"].Value, navActions),
                new UiRibbonTab(localizer["Ribbon_Group_Manage"].Value, manageActions),
                new UiRibbonTab(localizer["Ribbon_Group_Bookings"].Value ?? "Buchungen", bookingActions),
                new UiRibbonTab(localizer["Ribbon_Group_Linked"].Value, linkedActions)
            };

            return new List<UiRibbonRegister> { new UiRibbonRegister(UiRibbonRegisterKind.Actions, tabs) };
        }

        /// <summary>
        /// Returns the localized display name of an <see cref="AccountType"/> member
        /// (<c>EnumType_AccountType_*</c> resources), falling back to the member name.
        /// </summary>
        /// <param name="type">Account type to localize.</param>
        /// <returns>The localized type name.</returns>
        private string LocalizedAccountTypeName(AccountType type)
            => Localizer?[$"EnumType_AccountType_{type}"].Value ?? type.ToString();

        private async Task ResetPendingAsync()
        {
            // discard pending changes and restore card from authoritative Account
            try
            {
                ClearPendingChanges();
                if (Account != null)
                {
                    CardRecord = await BuildCardRecordsAsync(Account);
                }
            }
            catch
            {
                // ignore
            }
            RaiseStateChanged();
        }

        private async Task SavePendingAsync()
        {
            // Keep a snapshot of UI state so we can restore on error
            var prevAccount = Account;
            var prevRecord = CardRecord;

            Loading = true;
            SetError(null, null);
            RaiseStateChanged();
            var api = ServiceProvider.GetRequiredService<IApiClient>();
            try
            {
                if (_pendingFieldValues.Count == 0) return;

                var newDto = BuildDto(CardRecord);

                // Safety prompt for a type change involving a rule-bound account type
                // (either direction). Abort leaves the pending values untouched so the
                // user can reset or adjust instead.
                var confirmTypeChange = false;
                if (Id != Guid.Empty && Account != null && newDto.Type != Account.Type
                    && (RuleBoundAccountTypes.IsRuleBound(Account.Type) || RuleBoundAccountTypes.IsRuleBound(newDto.Type)))
                {
                    var toRuleBound = RuleBoundAccountTypes.IsRuleBound(newDto.Type);
                    // Name the concrete source/target types in the dialog so a lay user does not
                    // have to map "rule-bound type" to the dropdown entry they picked.
                    var fromTypeName = LocalizedAccountTypeName(Account.Type);
                    var toTypeName = LocalizedAccountTypeName(newDto.Type);
                    var confirmed = await ConfirmationService.ConfirmAsync(new(
                        TitleResourceKey: "Confirmation_AccountTypeChange_Title",
                        MessageResourceKey: toRuleBound
                            ? "Confirmation_AccountTypeChange_ToRuleBound_Message"
                            : "Confirmation_AccountTypeChange_FromRuleBound_Message",
                        Severity: FinanceManager.Web.Services.ConfirmationSeverity.Warning,
                        MessageArgs: new object[] { fromTypeName, toTypeName }));
                    if (!confirmed)
                    {
                        return;
                    }
                    confirmTypeChange = true;
                }

                if (Id == Guid.Empty)
                {
                    // Create new account
                    var createReq = new AccountCreateRequest(
                        newDto.Name,
                        newDto.Type,
                        newDto.Iban,
                        newDto.BankContactId == Guid.Empty ? null : newDto.BankContactId,
                        null,
                        newDto.SymbolAttachmentId,
                        newDto.SavingsPlanExpectation,
                        newDto.SecurityProcessingEnabled,
                        newDto.IsCollectionAccount);

                    var created = await api.CreateAccountAsync(createReq);
                    if (created == null)
                    {
                        SetError(api.LastErrorCode ?? null, api.LastError ?? "Create failed");
                        Account = prevAccount;
                        CardRecord = prevRecord ?? new CardRecord(new List<CardField>());
                        ClearPendingChanges();
                        return;
                    }

                    Id = created.Id;
                    Account = created;
                    CardRecord = await BuildCardRecordsAsync(Account);
                    ClearPendingChanges();

                    RaiseUiActionRequested("Saved", Id.ToString());
                    return;
                }

                // existing account: update
                var req = new FinanceManager.Shared.Dtos.Accounts.AccountUpdateRequest(
                    newDto.Name,
                    newDto.Type,
                    newDto.Iban,
                    newDto.BankContactId,
                    null,
                    newDto.SymbolAttachmentId,
                    newDto.SavingsPlanExpectation,
                    newDto.SecurityProcessingEnabled,
                    false,
                    newDto.IsCollectionAccount,
                    confirmTypeChange);

                var updated = await api.UpdateAccountAsync(Id, req);

                if (updated == null)
                {
                    SetError(api.LastErrorCode ?? null, api.LastError ?? "Update failed");
                    Account = prevAccount;
                    CardRecord = prevRecord ?? new CardRecord(new List<CardField>());
                    ClearPendingChanges();
                    return;
                }

                Account = updated;
                CardRecord = await BuildCardRecordsAsync(Account);
                ClearPendingChanges();
                RaiseUiActionRequested("Saved");
            }
            catch (Exception ex)
            {
                SetError(api.LastErrorCode ?? null, api.LastError ?? ex.Message);
                Account = prevAccount;
                CardRecord = prevRecord ?? new CardRecord(new List<CardField>());
            }
            finally
            {
                Loading = false;
                RaiseStateChanged();
            }
        }

        /// <summary>
        /// Reloads the current card by re-initializing with the current Id.
        /// </summary>
        public override async Task ReloadAsync()
        {
            await InitializeAsync(Id);
        }

        private Type? ResolveEnumType(string enumName)
        {
            // Try known namespace first
            var candidates = new[] {
                $"FinanceManager.Shared.Dtos.Accounts.{enumName}",
                enumName
            };
            foreach (var n in candidates)
            {
                try
                {
                    var t = Type.GetType(n, throwOnError: false, ignoreCase: true);
                    if (t != null && t.IsEnum) return t;
                }
                catch { }
            }

            // Search loaded assemblies
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var asm in assemblies)
            {
                try
                {
                    var t = asm.GetTypes().FirstOrDefault(x => x.IsEnum && (string.Equals(x.Name, enumName, StringComparison.OrdinalIgnoreCase) || string.Equals(x.FullName, enumName, StringComparison.OrdinalIgnoreCase) || x.FullName?.EndsWith("." + enumName, StringComparison.OrdinalIgnoreCase) == true));
                    if (t != null) return t;
                }
                catch { }
            }
            return null;
        }

        // --- Symbol support hooks required by BaseCardViewModel ---
        /// <summary>
        /// Returns the attachment parent information used to upload or list symbols for this card.
        /// </summary>
        /// <returns>Tuple of attachment kind and parent id.</returns>
        protected override SymbolParentRef GetSymbolParent()
        => new(AttachmentEntityKind.Account, Id == Guid.Empty ? Guid.Empty : Id);

        /// <summary>
        /// Indicates whether symbol upload is allowed for the current account.
        /// </summary>
        /// <returns><c>true</c> when upload is permitted; otherwise <c>false</c>.</returns>
        protected override bool IsSymbolUploadAllowed() => Id != Guid.Empty;

        /// <summary>
        /// Assigns or clears the symbol attachment for this account and refreshes the card state.
        /// </summary>
        /// <param name="attachmentId">Attachment identifier to assign, or <c>null</c> to clear the symbol.</param>
        /// <returns>A task that completes when the assignment operation has finished.</returns>
        protected override async Task AssignNewSymbolAsync(Guid? attachmentId)
        {
            try
            {
                var api = ServiceProvider.GetRequiredService<IApiClient>();
                if (attachmentId.HasValue)
                {
                    await api.SetAccountSymbolAsync(Id, attachmentId.Value);
                }
                else
                {
                    await api.ClearAccountSymbolAsync(Id);
                }
            }
            catch (Exception ex)
            {
                // Surface the failure via the card error banner instead of failing silently.
                SetError("Err_Symbol_AssignFailed", ApiClient.LastError ?? ex.Message);
                RaiseStateChanged();
                return;
            }
            await InitializeAsync(Id);
        }

        /// <summary>
        /// Adds the IBAN entered in <see cref="NewLinkedIban"/> to the collection account and refreshes the IBAN list.
        /// </summary>
        /// <returns>A task that completes when the operation has finished. Returns true on success.</returns>
        public async Task<bool> AddLinkedIbanAsync()
        {
            if (string.IsNullOrWhiteSpace(NewLinkedIban)) return false;
            SetError(null, null);
            try
            {
                var api = ServiceProvider.GetRequiredService<IApiClient>();
                await api.AddLinkedIbanAsync(Id, new AccountLinkedIbanUpsertRequest(NewLinkedIban.Replace(" ", "")));
                NewLinkedIban = string.Empty;
                LinkedIbans = await api.GetLinkedIbansAsync(Id);
                RaiseStateChanged();
                return true;
            }
            catch (Exception ex)
            {
                var api2 = ServiceProvider.GetRequiredService<IApiClient>();
                var errorCode = api2.LastErrorCode;
                string? errorMsg;
                if (errorCode == "Err_Iban_Duplicate")
                {
                    errorMsg = Localizer?["LinkedIbans_Error_AlreadyLinked"]?.Value
                        ?? api2.LastError
                        ?? ex.Message;
                }
                else
                {
                    errorMsg = api2.LastError ?? ex.Message;
                }
                SetError(errorCode, errorMsg);
                RaiseStateChanged();
                return false;
            }
        }

        /// <summary>
        /// Loads the posting rules of the current account into <see cref="PostingRules"/>.
        /// </summary>
        /// <returns>A task that completes when the rules have been loaded.</returns>
        public async Task LoadPostingRulesAsync()
        {
            var api = ServiceProvider.GetRequiredService<IApiClient>();
            try
            {
                PostingRules = await api.GetPostingRulesAsync(Id);
            }
            catch (Exception ex)
            {
                PostingRules = Array.Empty<AccountPostingRuleDto>();
                SetError(api.LastErrorCode ?? null, api.LastError ?? ex.Message);
            }
        }

        /// <summary>
        /// Creates or updates a posting rule from the current input values and refreshes the rule list.
        /// </summary>
        /// <param name="ruleId">Identifier of the rule to update; <c>null</c> creates a new rule from the input fields.</param>
        /// <returns>A task that resolves to <c>true</c> on success; otherwise <c>false</c>.</returns>
        public async Task<bool> UpsertPostingRuleAsync(Guid? ruleId = null)
        {
            var effectiveField = NewPostingRuleField;
            var effectivePattern = NewPostingRulePattern?.Trim() ?? string.Empty;
            var effectiveType = NewPostingRuleType;
            var effectiveOrder = NewPostingRuleOrderIndex;

            if (string.IsNullOrWhiteSpace(effectivePattern))
            {
                SetError(null, Localizer?["PostingRules_Error_PatternRequired"]?.Value ?? "Pattern required");
                RaiseStateChanged();
                return false;
            }

            SetError(null, null);
            var api = ServiceProvider.GetRequiredService<IApiClient>();
            try
            {
                await api.UpsertPostingRuleAsync(Id, new AccountPostingRuleUpsertRequest(ruleId, effectiveField, effectivePattern, effectiveType, effectiveOrder));
                NewPostingRulePattern = string.Empty;
                PostingRules = await api.GetPostingRulesAsync(Id);
                RaiseStateChanged();
                return true;
            }
            catch (Exception ex)
            {
                SetError(api.LastErrorCode ?? null, api.LastError ?? ex.Message);
                RaiseStateChanged();
                return false;
            }
        }

        /// <summary>
        /// Removes the posting rule with the specified identifier and refreshes the rule list.
        /// </summary>
        /// <param name="ruleId">Identifier of the rule to remove.</param>
        /// <returns>A task that completes when the operation has finished.</returns>
        public async Task RemovePostingRuleAsync(Guid ruleId)
        {
            SetError(null, null);
            var api = ServiceProvider.GetRequiredService<IApiClient>();
            try
            {
                await api.RemovePostingRuleAsync(Id, ruleId);
                PostingRules = await api.GetPostingRulesAsync(Id);
                RaiseStateChanged();
            }
            catch (Exception ex)
            {
                SetError(api.LastErrorCode ?? null, api.LastError ?? ex.Message);
                RaiseStateChanged();
            }
        }

        /// <summary>
        /// Removes the specified IBAN from the collection account and refreshes the IBAN list.
        /// </summary>
        /// <param name="iban">The IBAN to remove.</param>
        /// <returns>A task that completes when the operation has finished.</returns>
        public async Task RemoveLinkedIbanAsync(string iban)
        {
            SetError(null, null);
            try
            {
                var api = ServiceProvider.GetRequiredService<IApiClient>();
                await api.RemoveLinkedIbanAsync(Id, iban);
                LinkedIbans = await api.GetLinkedIbansAsync(Id);
                RaiseStateChanged();
            }
            catch (Exception ex)
            {
                SetError(null, ex.Message);
                RaiseStateChanged();
            }
        }
    }
}
