namespace FinanceManager.Web.ViewModels.Common
{
    /// <summary>
    /// Discriminator for the typed system info boxes rendered next to the card master-data panel.
    /// </summary>
    public enum CardInfoBoxKind
    {
        /// <summary>
        /// Key/figure box: a main value, an optional info text and key/value entries (<see cref="KeyValueInfoBox"/>).
        /// </summary>
        KeyValue,

        /// <summary>
        /// Symbol box: an entity symbol image or placeholder with a context menu (<see cref="SymbolInfoBox"/>).
        /// </summary>
        Symbol
    }

    /// <summary>
    /// Semantic color tone for info-box values (main value, info text and entries).
    /// </summary>
    public enum InfoValueTone
    {
        /// <summary>
        /// Neutral/default styling.
        /// </summary>
        Neutral,

        /// <summary>
        /// Positive styling (e.g. income, positive delta).
        /// </summary>
        Positive,

        /// <summary>
        /// Negative styling (e.g. expense, negative delta).
        /// </summary>
        Negative
    }

    /// <summary>
    /// A single key/value entry inside a <see cref="KeyValueInfoBox"/>.
    /// </summary>
    /// <param name="Label">Already localized label (may contain dynamic parts such as month names).</param>
    /// <param name="Value">Already formatted display value.</param>
    /// <param name="Tone">Semantic color tone of the value.</param>
    /// <returns>The result.</returns>
    public sealed record InfoBoxEntry(string Label, string Value, InfoValueTone Tone = InfoValueTone.Neutral);

    /// <summary>
    /// Abstract base of the typed system info boxes rendered next to the card master-data panel.
    /// The view model owns all data and interaction callbacks; the <c>CardInfoBoxes</c> component
    /// renders generically by <see cref="Kind"/> without entity-specific knowledge.
    /// </summary>
    public abstract class CardInfoBox
    {
        /// <summary>
        /// The info-box kind used by the renderer to pick the visual representation.
        /// </summary>
        public abstract CardInfoBoxKind Kind { get; }

        /// <summary>
        /// Resource key of the box title (resolved by the renderer via localization).
        /// An empty or whitespace value suppresses the title rendering entirely —
        /// the box then renders without a heading.
        /// </summary>
        public string TitleResourceKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Key/figure info box: a main value with optional info text plus a list of key/value entries.
    /// </summary>
    public sealed class KeyValueInfoBox : CardInfoBox
    {
        /// <inheritdoc />
        public override CardInfoBoxKind Kind => CardInfoBoxKind.KeyValue;

        /// <summary>
        /// Optional label describing <see cref="MainValue"/> (already localized), shown
        /// above the value so the prominent figure carries its meaning with it.
        /// </summary>
        public string? MainValueLabel { get; set; }

        /// <summary>
        /// Main value displayed prominently inside the box (already formatted).
        /// </summary>
        public string? MainValue { get; set; }

        /// <summary>
        /// Semantic color tone of <see cref="MainValue"/>.
        /// </summary>
        public InfoValueTone MainValueTone { get; set; } = InfoValueTone.Neutral;

        /// <summary>
        /// Optional info text displayed under the main value (e.g. a change vs. the previous month).
        /// </summary>
        public string? InfoText { get; set; }

        /// <summary>
        /// Semantic color tone of <see cref="InfoText"/>.
        /// </summary>
        public InfoValueTone InfoTextTone { get; set; } = InfoValueTone.Neutral;

        /// <summary>
        /// Key/value entries listed inside the box.
        /// </summary>
        public IReadOnlyList<InfoBoxEntry> Entries { get; set; } = [];
    }

    /// <summary>
    /// Symbol info box: shows the entity symbol image (or a placeholder) and hosts the symbol
    /// context menu (view / upload / choose standard symbol). Not rendered for new entities
    /// (<c>Id == Guid.Empty</c>) — the view model simply omits the box.
    /// </summary>
    public sealed class SymbolInfoBox : CardInfoBox
    {
        /// <inheritdoc />
        public override CardInfoBoxKind Kind => CardInfoBoxKind.Symbol;

        /// <summary>
        /// Attachment id of the entity symbol — a real attachment id or a
        /// <c>StandardSymbolCatalog</c> id (both resolve via <c>api/attachments/{id}/download</c>).
        /// <c>null</c> means no symbol is assigned and the placeholder is shown.
        /// </summary>
        public System.Guid? SymbolAttachmentId { get; set; }

        /// <summary>
        /// Sprite symbol id used as placeholder when <see cref="SymbolAttachmentId"/> is not set
        /// (for example <c>"image"</c> → <c>icons/sprite.svg#image</c>).
        /// </summary>
        public string PlaceholderSymbol { get; set; } = "image";

        /// <summary>
        /// Whether the "View" menu entry is available (typically <c>true</c> only when a symbol is set).
        /// </summary>
        public bool ShowView { get; set; }

        /// <summary>
        /// Whether the "Upload image" menu entry is available.
        /// </summary>
        public bool AllowUpload { get; set; }

        /// <summary>
        /// Whether the "Choose standard symbol" menu entry is available.
        /// </summary>
        public bool AllowStandard { get; set; }

        /// <summary>
        /// Callback invoked when the user requests the full-size symbol preview.
        /// The view model raises a <c>UiOverlaySpec</c> for the preview panel inside the callback.
        /// </summary>
        public System.Func<System.Threading.Tasks.Task>? OnViewRequested { get; set; }

        /// <summary>
        /// Callback invoked when the user picked an image file to upload. Parameters are
        /// (content stream, file name, content type); the view model delegates to the existing
        /// <c>ValidateSymbolAsync</c> upload flow.
        /// </summary>
        public System.Func<System.IO.Stream, string, string, System.Threading.Tasks.Task>? OnUploadAsync { get; set; }

        /// <summary>
        /// Callback invoked when the upload fails before or inside <see cref="OnUploadAsync"/>
        /// (for example when the picked file exceeds the allowed size). The view model is expected
        /// to surface the failure via its error banner; when <c>null</c> the failure is only logged.
        /// </summary>
        public System.Func<System.Exception, System.Threading.Tasks.Task>? OnUploadFailedAsync { get; set; }

        /// <summary>
        /// Callback invoked when the user requests the standard-symbol picker.
        /// The view model raises a <c>UiOverlaySpec</c> for the picker panel inside the callback.
        /// </summary>
        public System.Func<System.Threading.Tasks.Task>? OnChooseStandardRequested { get; set; }
    }
}
