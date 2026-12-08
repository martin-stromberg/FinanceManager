using Bunit;
using FinanceManager.Domain.Attachments;
using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.ViewModels;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers <see cref="CardInfoBoxes{TKeyValue}"/>, the generic renderer of the typed system info
/// boxes of a card: key/figure boxes show a main value, info text and key/value entries with tone
/// styling, and symbol boxes render the entity symbol (or a placeholder) behind a context menu
/// whose View / Upload / Choose-standard entries are gated by the box's flags and forwarded to the
/// view model's callbacks.
/// </summary>
public sealed class CardInfoBoxesTests : BunitContext
{
    /// <summary>
    /// Registers the API client required by the base view model constructor (never invoked here).
    /// </summary>
    public CardInfoBoxesTests()
    {
        Services.AddSingleton(Mock.Of<IApiClient>());
    }

    /// <summary>
    /// Verifies that a <see cref="KeyValueInfoBox"/> and a <see cref="SymbolInfoBox"/> render side by
    /// side as separate sections: localized titles (echoed keys here), main value with positive tone
    /// styling, entry list, and the symbol image loading through the relative
    /// <c>api/attachments/{id}/download</c> URL shared by real attachments and catalog symbols.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_RendersKeyValueAndSymbol()
    {
        var symId = Guid.NewGuid();
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[]
        {
            new KeyValueInfoBox
            {
                TitleResourceKey = "T_Main",
                MainValue = "1,000.00",
                MainValueTone = InfoValueTone.Positive,
                InfoText = "+5% vs prev",
                InfoTextTone = InfoValueTone.Positive,
                Entries = new[]
                {
                    new InfoBoxEntry("L_in", "1,200.00"),
                    new InfoBoxEntry("L_out", "-200.00", InfoValueTone.Negative)
                }
            },
            new SymbolInfoBox
            {
                TitleResourceKey = "T_Sym",
                SymbolAttachmentId = symId,
                ShowView = true,
                AllowUpload = true,
                AllowStandard = true
            }
        });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        var boxes = cut.FindAll("section.card-infobox");
        Assert.Equal(2, boxes.Count);

        Assert.Equal("T_Main", boxes[0].QuerySelector("h5.card-infobox-title")!.TextContent.Trim());
        var main = boxes[0].QuerySelector(".card-infobox-main");
        Assert.NotNull(main);
        Assert.Equal("1,000.00", main!.TextContent.Trim());
        Assert.Contains("tone-positive", main.GetAttribute("class"));
        Assert.Null(main.GetAttribute("style"));
        Assert.Equal("+5% vs prev", boxes[0].QuerySelector(".card-infobox-info")!.TextContent.Trim());

        var entries = boxes[0].QuerySelectorAll(".card-infobox-entries li");
        Assert.Equal(2, entries.Count);
        Assert.Equal("L_in", entries[0].QuerySelector(".entry-label")!.TextContent.Trim());
        Assert.Equal("1,200.00", entries[0].QuerySelector(".entry-value")!.TextContent.Trim());

        Assert.Equal("T_Sym", boxes[1].QuerySelector("h5.card-infobox-title")!.TextContent.Trim());
        var img = boxes[1].QuerySelector("img");
        Assert.NotNull(img);
        Assert.Equal($"api/attachments/{symId}/download", img!.GetAttribute("src"));
    }

    /// <summary>
    /// Verifies the title guard (Issue #620): a <see cref="KeyValueInfoBox"/> with an empty
    /// <see cref="CardInfoBox.TitleResourceKey"/> renders no <c>h5.card-infobox-title</c> heading
    /// at all while the main value and the entries render unchanged.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_OmitsTitle_WhenTitleResourceKeyEmpty()
    {
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[]
        {
            new KeyValueInfoBox
            {
                TitleResourceKey = string.Empty,
                MainValue = "1,000.00",
                Entries = new[] { new InfoBoxEntry("L_in", "1,200.00") }
            }
        });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        var box = cut.Find("section.card-infobox");
        Assert.Null(box.QuerySelector("h5.card-infobox-title"));
        Assert.Equal("1,000.00", box.QuerySelector(".card-infobox-main")!.TextContent.Trim());
        Assert.Single(box.QuerySelectorAll(".card-infobox-entries li"));
    }

    /// <summary>
    /// Verifies the symbol context menu lifecycle: it is closed initially, opens when the symbol
    /// button is clicked, shows one entry per enabled action (View button, Upload button forwarding
    /// to a hidden InputFile, Choose-standard button), invokes the view model callback of the
    /// clicked entry and closes again afterwards.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_SymbolMenu_Actions()
    {
        var viewCalls = 0;
        var standardCalls = 0;
        var sym = new SymbolInfoBox
        {
            TitleResourceKey = "T_Sym",
            SymbolAttachmentId = Guid.NewGuid(),
            ShowView = true,
            AllowUpload = true,
            AllowStandard = true,
            OnViewRequested = () => { viewCalls++; return Task.CompletedTask; },
            OnChooseStandardRequested = () => { standardCalls++; return Task.CompletedTask; }
        };
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[] { sym });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        Assert.Empty(cut.FindAll(".symbol-menu"));

        cut.Find("button.symbol-btn").Click();
        var items = cut.FindAll(".symbol-menu .menu-item");
        Assert.Equal(3, items.Count);

        items[0].Click();
        Assert.Equal(1, viewCalls);
        Assert.Empty(cut.FindAll(".symbol-menu"));

        cut.Find("button.symbol-btn").Click();
        cut.FindAll(".symbol-menu .menu-item")[2].Click();
        Assert.Equal(1, standardCalls);
        Assert.Empty(cut.FindAll(".symbol-menu"));
    }

    /// <summary>
    /// Verifies that a symbol box without an assigned symbol renders the sprite placeholder
    /// (<c>icons/sprite.svg#{PlaceholderSymbol}</c>) with a tooltip combining the "no image" state
    /// and the action-oriented edit hint, plus the visible edit badge as affordance, and that
    /// disabled actions (<see cref="SymbolInfoBox.ShowView"/>, <see cref="SymbolInfoBox.AllowUpload"/>)
    /// do not appear in the menu — only the enabled standard-symbol entry remains.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_SymbolMenu_OmitsDisabledActions()
    {
        var sym = new SymbolInfoBox
        {
            TitleResourceKey = "T_Sym",
            SymbolAttachmentId = null,
            PlaceholderSymbol = "bank",
            ShowView = false,
            AllowUpload = false,
            AllowStandard = true
        };
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[] { sym });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        var btn = cut.Find("button.symbol-btn");
        Assert.Equal("Card_InfoBox_Symbol_NoImage — Card_InfoBox_Symbol_EditHint", btn.GetAttribute("title"));
        Assert.Null(btn.QuerySelector("img"));
        Assert.Equal("icons/sprite.svg#bank", btn.QuerySelector("use")!.GetAttribute("href"));

        var badge = cut.Find(".symbol-edit-badge use");
        Assert.Equal("icons/sprite.svg#edit", badge.GetAttribute("href"));

        btn.Click();
        Assert.Single(cut.FindAll(".symbol-menu .menu-item"));
        Assert.Contains("Card_InfoBox_Symbol_ChooseStandard", cut.Find(".symbol-menu").TextContent);
    }

    /// <summary>
    /// Verifies that clicking outside an open symbol menu — i.e. on the click-catcher backdrop
    /// rendered under the menu (same pattern as the lookup overlays) — closes the menu without
    /// invoking any of its actions.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_SymbolMenu_ClosesOnBackdropClick()
    {
        var sym = new SymbolInfoBox
        {
            TitleResourceKey = "T_Sym",
            SymbolAttachmentId = Guid.NewGuid(),
            ShowView = true,
            AllowUpload = true,
            AllowStandard = true
        };
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[] { sym });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        cut.Find("button.symbol-btn").Click();
        Assert.NotEmpty(cut.FindAll(".symbol-menu"));

        cut.Find(".symbol-menu-backdrop").Click();

        Assert.Empty(cut.FindAll(".symbol-menu"));
        Assert.Empty(cut.FindAll(".symbol-menu-backdrop"));
    }

    /// <summary>
    /// Verifies the keyboard/ARIA contract of the symbol context menu: the trigger button carries
    /// <c>aria-haspopup="menu"</c> plus an <c>aria-expanded</c> state that flips with the menu, the
    /// menu container is a <c>role="menu"</c> with <c>role="menuitem"</c> entries, and Escape inside
    /// the menu closes it and hands focus back to the trigger via the shared
    /// <c>financeManager.focusElementById</c> helper. Escape on the trigger itself also closes an
    /// open menu.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_SymbolMenu_AriaAndEscape()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var sym = new SymbolInfoBox
        {
            TitleResourceKey = "T_Sym",
            SymbolAttachmentId = Guid.NewGuid(),
            ShowView = true,
            AllowUpload = true,
            AllowStandard = true
        };
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[] { sym });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        var btn = cut.Find("button.symbol-btn");
        Assert.Equal("menu", btn.GetAttribute("aria-haspopup"));
        Assert.Equal("false", btn.GetAttribute("aria-expanded"));

        btn.Click();
        var menu = cut.Find(".symbol-menu");
        Assert.Equal("menu", menu.GetAttribute("role"));
        Assert.All(cut.FindAll(".symbol-menu .menu-item"),
            item => Assert.Equal("menuitem", item.GetAttribute("role")));
        Assert.Equal("true", cut.Find("button.symbol-btn").GetAttribute("aria-expanded"));

        // Escape inside the open menu closes it and restores focus to the trigger button.
        menu.KeyDown("Escape");
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".symbol-menu")));
        var focusInvocation = JSInterop.Invocations["financeManager.focusElementById"].Single();
        Assert.Equal(cut.Find("button.symbol-btn").GetAttribute("id"), focusInvocation.Arguments[0]);

        // Escape on the trigger itself also closes an open menu (focus is already on it).
        cut.Find("button.symbol-btn").Click();
        cut.Find("button.symbol-btn").KeyDown("Escape");
        Assert.Empty(cut.FindAll(".symbol-menu"));
    }

    /// <summary>
    /// Verifies that the "Upload image" menu entry stays reachable for keyboard users: the visible
    /// menu item is the single tab stop and forwards its click to the hidden file input through the
    /// shared <c>financeManager.clickElementById</c> helper, while the <see cref="InputFile"/>
    /// itself is removed from the tab order (<c>tabindex="-1"</c>) so no invisible focus stop
    /// remains.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_Upload_MenuItemForwardsClickToHiddenInput()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var sym = new SymbolInfoBox
        {
            TitleResourceKey = "T_Sym",
            SymbolAttachmentId = Guid.NewGuid(),
            AllowUpload = true
        };
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[] { sym });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        cut.Find("button.symbol-btn").Click();
        var fileInput = cut.Find(".symbol-menu input[type='file']");
        Assert.Equal("-1", fileInput.GetAttribute("tabindex"));
        Assert.Contains("cib-upload-input", fileInput.GetAttribute("class"));
        Assert.Null(fileInput.GetAttribute("style"));

        var uploadItem = cut.FindAll(".symbol-menu .menu-item")
            .Single(i => i.QuerySelector("use[href='icons/sprite.svg#upload']") != null);
        uploadItem.Click();

        var invocation = JSInterop.Invocations["financeManager.clickElementById"].Single();
        Assert.Equal(fileInput.GetAttribute("id"), invocation.Arguments[0]);
    }

    /// <summary>
    /// Verifies the upload path: picking a file in the menu's <see cref="InputFile"/> forwards the
    /// stream, file name and content type to <see cref="SymbolInfoBox.OnUploadAsync"/>, which the
    /// view model wires to the existing symbol validation/upload flow.
    /// </summary>
    [Fact]
    public void CardInfoBoxes_Upload_ForwardsFileToCallback()
    {
        byte[]? uploaded = null;
        string? uploadedName = null;
        string? uploadedType = null;
        var sym = new SymbolInfoBox
        {
            TitleResourceKey = "T_Sym",
            SymbolAttachmentId = Guid.NewGuid(),
            AllowUpload = true,
            OnUploadAsync = (stream, name, contentType) =>
            {
                using var ms = new MemoryStream();
                stream.CopyTo(ms);
                uploaded = ms.ToArray();
                uploadedName = name;
                uploadedType = contentType;
                return Task.CompletedTask;
            }
        };
        var provider = new TestCardViewModel(Services);
        provider.SetBoxes(new CardInfoBox[] { sym });

        var cut = Render<CardInfoBoxes<(string, string)>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PassthroughLocalizer<Pages>()));

        cut.Find("button.symbol-btn").Click();
        cut.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromText("imgbytes", "pic.png", null, "image/png"));

        cut.WaitForAssertion(() =>
        {
            Assert.NotNull(uploaded);
            Assert.Equal("imgbytes", System.Text.Encoding.UTF8.GetString(uploaded!));
            Assert.Equal("pic.png", uploadedName);
            Assert.Equal("image/png", uploadedType);
        });
        Assert.Empty(cut.FindAll(".symbol-menu"));
    }

    /// <summary>
    /// Minimal <see cref="BaseCardViewModel{TKeyValue}"/> stand-in exposing the
    /// <c>protected set</c> model properties so the tests can drive the renderer without a backing
    /// entity or API.
    /// </summary>
    private sealed class TestCardViewModel : BaseCardViewModel<(string Key, string Value)>
    {
        public TestCardViewModel(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public override Task LoadAsync(Guid id) => Task.CompletedTask;

        protected override bool IsSymbolUploadAllowed() => false;

        protected override SymbolParentRef GetSymbolParent()
            => new(AttachmentEntityKind.Account, Guid.Empty);

        protected override Task AssignNewSymbolAsync(Guid? attachmentId) => Task.CompletedTask;

        /// <summary>Sets the info boxes rendered by the component under test.</summary>
        /// <param name="boxes">The info boxes to expose.</param>
        public void SetBoxes(IReadOnlyList<CardInfoBox> boxes) => InfoBoxes = boxes;
    }

    /// <summary>
    /// Fake <see cref="IStringLocalizer{T}"/> that returns each resource key unchanged so rendered
    /// text equals the resource keys and no resx files are needed.
    /// </summary>
    private sealed class PassthroughLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments]
            => new(name, string.Format(name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();

        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }
}
