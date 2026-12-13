# General & Navigation Controls

All controls live in `MewUI.NaiveUI.Controls`.

## General Controls

### `NaiveButton` & `NaiveButtonGroup`

Derives from `Aprillz.MewUI.Controls.Button` with full NaiveUI `<n-button>` parity: Solid, Secondary, Tertiary (`Tertiary()`), Quaternary, Ghost, Dashed, inline Text (`AsText()`), Strong weight (`Strong()`), Block full-width (`Block()`), custom colors (`SetColor(bg, textColor?)`), left/right icon placement (`SetIconPlacement(...)`), Round/Circle shapes, smooth VSync loading slot expansion (`Loading()`, blocking clicks while loading), expanding click wave ring (`EnableWave = true`), and joined `NaiveButtonGroup` (horizontal or vertical).

```csharp
// Solid, Secondary, Tertiary, Quaternary, Ghost, Dashed, Text
var primary   = new NaiveButton("Save").Type(NaiveButtonType.Primary).Size(NaiveSize.Medium);
var secondary = new NaiveButton("Info").Type(NaiveButtonType.Info).Strong().Secondary();
var tertiary  = new NaiveButton("Subtle").Type(NaiveButtonType.Success).Strong().Tertiary();
var dashed    = new NaiveButton("Add Row").Type(NaiveButtonType.Primary).Dashed().SetIcon(NaiveIconKind.Plus);
var ghost     = new NaiveButton("Ghost").Type(NaiveButtonType.Warning).Ghost();
var flat      = new NaiveButton("Cancel").Quaternary();
var link      = new NaiveButton("Learn More").Type(NaiveButtonType.Primary).AsText();
var circle    = new NaiveButton().Type(NaiveButtonType.Success).SetIcon(NaiveIconKind.Check).Circle();

// Right-placed icon, custom colors, full-width block
var nextBtn   = new NaiveButton("Next").SetIcon(NaiveIconKind.ChevronRight).SetIconPlacement(NaiveIconPlacement.Right);
var violetBtn = new NaiveButton("#8A2BE2").SetColor(Color.FromHex("#8A2BE2")).Round();
var blockBtn  = new NaiveButton("Full Width").Type(NaiveButtonType.Primary).Block();

// Smooth animated loading button (automatically blocks clicks while loading)
var saving = new NaiveButton("Saving...").Type(NaiveButtonType.Primary).Loading();
saving.Click += () => saving.IsLoading = !saving.IsLoading;

// Joined horizontal or vertical button group
var group = new NaiveButtonGroup()
    .Size(NaiveSize.Small)
    .Add(new NaiveButton("Left"))
    .Add(new NaiveButton("Center"))
    .Add(new NaiveButton("Right"));
```

### `NaiveIcon` & `NaiveIcons`

Pure `PathGeometry` vector icons with zero external font/image dependencies. Built-in `NaiveIconKind` values:
`None`, `Info`, `Success`, `Warning`, `Error`, `Close`, `Check`, `ChevronDown`, `ChevronUp`, `ChevronLeft`, `ChevronRight`, `Plus`, `Minus`, `Search`, `User`, `Sun`, `Moon`, `Loading`, `Star`, `ArrowUp`, `ArrowLeft`, `Calendar`, `Clock`, `Upload`, `File`.

```csharp
// Built-in icon (Loading spins automatically at 60fps)
var okIcon = new NaiveIcon(NaiveIconKind.Success, 20.0)
    .SetColor(NaiveTheme.CurrentPalette.Success);

var spinner = new NaiveIcon(NaiveIconKind.Loading, 18.0); // auto-spins
var customSpin = new NaiveIcon(NaiveIconKind.Sun, 20.0).Spin(true);

// Custom SVG path data (24x24 viewBox by default)
var customStar = new NaiveIcon()
    .SetPathData("M 12 2 L 15 9 L 22 9 L 16 14 L 18 21 L 12 17 L 6 21 L 8 14 L 2 9 L 9 9 Z", isFilled: true)
    .SetSize(22.0)
    .SetColor(Color.FromHex("#F0A020"));
```

### `NaiveTag`

Full NaiveUI `<n-tag>` parity: `Default`/`Primary`/`Info`/`Success`/`Warning`/`Error` semantic statuses, `CustomColor` (`NaiveTagColor`), leading `Icon` and nested circular `Avatar` (`NaiveTagAvatar`), sizes (`Tiny`/`Small`=22px, `Medium`=28px, `Large`=34px), `Round`, `Bordered`, `Strong`, `Disabled`, `Closable` with `TriggerClickOnClose`, VSync-animated `Checkable` toggles, and automatic ellipsis when constrained by `MaxWidth`.

```csharp
var tag = new NaiveTag("Production", NaiveStatus.Primary)
    .SetSize(NaiveSize.Medium) // Tiny/Small=22px, Medium=28px, Large=34px
    .Round()
    .Strong();

// Leading icon or nested circular avatar
var iconTag = new NaiveTag("Verified", NaiveStatus.Success)
    .SetIcon(NaiveIconKind.Success);

var avatarTag = new NaiveTag("NaiveUI", NaiveStatus.Info)
    .Round()
    .SetAvatar("NU", Color.FromHex("#2080F0"))
    .Closable();

// Custom color overrides ({ color, textColor, borderColor })
var customTag = new NaiveTag("Brand")
    .SetColor(
        background: Color.FromHex("#F3E8FF"),
        text: Color.FromHex("#722ED1"),
        border: Color.FromHex("#D3ADF7")
    );

// Closable tag with optional TriggerClickOnClose
var closable = new NaiveTag("Removable", NaiveStatus.Error)
    .Closable()
    .WithTriggerClickOnClose(false);
closable.Closed += () => closable.IsVisible = false;
closable.Clicked += () => { /* tag click */ };

// Animated checkable toggle tag & disabled state
var filterTag = new NaiveTag("Active").Checkable(isChecked: true);
filterTag.CheckedChanged += isChecked => { /* filter */ };

var disabledTag = new NaiveTag("Locked", NaiveStatus.Warning).Disabled();
```

### `NaiveCard`

Full NaiveUI `<n-card>` parity: full-bleed `Cover`, custom `Header` / `Title`, `HeaderExtra`, `Closable`, `Body`, `Footer`, tinted bottom `Action` bar, independent `Hard` / `Soft` `Segmented` dividers, `Embedded` nested surface mode, `Bordered`, and VSync animated `Hoverable` elevation.

```csharp
var card = new NaiveCard("Project Summary")
    .SetSize(NaiveSize.Medium) // Tiny, Small, Medium, Large
    .Hoverable()               // Smooth animated NaiveUI elevation shadow on hover
    .Closable()
    .Segmented(
        content: NaiveCardSegmentMode.Hard,
        footer: NaiveCardSegmentMode.Soft,
        action: NaiveCardSegmentMode.Hard
    )
    .SetCover(bannerElement)   // Full-bleed top cover slot
    .SetHeaderExtra(new NaiveTag("v0.1", NaiveStatus.Info).SetSize(NaiveSize.Small))
    .Body(new NaiveText("Card body content."))
    .SetFooter(new NaiveText("Updated just now").SetDepth(NaiveTypographyDepth.Depth3))
    .SetAction(actionButtonsRow);

// Embedded card nested inside another container
var nested = new NaiveCard("Embedded").Embedded().Bordered(false).Body(content);

card.Closed += () => card.IsVisible = false;
```

### `NaiveDivider`

```csharp
var hairline = new NaiveDivider();
var titled   = new NaiveDivider("Section", NaiveTitlePlacement.Left);
var dashed   = new NaiveDivider("Optional", NaiveTitlePlacement.Center).Dashed();
var vertical = new NaiveDivider().Vertical();
```

### `NaiveAvatar` & `NaiveBadge`

`NaiveBadge` supports numeric counters, `Max` overflow (`99+`), string labels (`"New"`, `"Hot"`), `Dot`, `ShowZero`, `Show`, VSync `Processing` pulse ripples, custom `ColorOverride` with luminance-aware text contrast, and `Offset` positioning.

```csharp
var avatar = new NaiveAvatar("NU")
    .SetSize(NaiveSize.Large) // Small=28, Medium=34, Large=40; or .SetDiameter(48)
    .Round()
    .Colors(Color.FromHex("#18A058"));

// Badge wrapping an avatar or button
var badgedAvatar = new NaiveBadge(128, avatar).SetMax(99); // displays "99+"
var textBadge    = new NaiveBadge("New", new NaiveButton("Inbox").Secondary())
    .SetColor(Color.FromHex("#722ED1"))
    .SetOffset(-4, 4);
var pulsingDot   = new NaiveBadge(1, avatar).Dot().SetStatus(NaiveStatus.Success).SetProcessing(true);
var standalone   = new NaiveBadge(5).SetStatus(NaiveStatus.Success);
```

### `NaiveSplit`

Draggable horizontal or vertical split-pane container mirroring `<n-split>` with `Ratio` or `Pixel` sizing, `Min`/`Max` clamping, custom `#resize-trigger` handles, `Disabled` lock, nested splits, and `SplitSizeChanged` / `DragStart` / `DragMove` / `DragEnd` events.

```csharp
var split = new NaiveSplit(
    pane1: new NaiveCard("Left").Body(new NaiveText("Pane 1")),
    pane2: new NaiveCard("Right").Body(new NaiveText("Pane 2")),
    direction: NaiveSplitDirection.Horizontal // or Vertical
)
    .SetRange(0.2, 0.8)
    .SetSize(0.5);

split.SplitSizeChanged += ratio => { /* track split size */ };

// Pixel-unit mode
var pxSplit = new NaiveSplit(paneA, paneB)
    .SetSizeUnit(NaiveSplitSizeUnit.Pixel, size: 200, min: 120, max: 360);
```

### `NaiveCollapse`

Full-row clickable collapsible panels with VSync height/opacity animation, 90° rotating chevron, accordion mode, arrow placement (`Left`/`Right`), trigger-area masks (`Main`/`Arrow`/`Extra`), `DisplayDirective` (`Show`/`If`), nested collapse support, and custom `#header` / `#header-extra` / `#arrow` slots.

```csharp
var collapse = new NaiveCollapse()
    .Accordion() // Optional: only one item open at a time
    .SetArrowPlacement(NaiveCollapseArrowPlacement.Left) // or Right
    .SetTriggerAreas(NaiveCollapseTriggerAreas.All)      // Main | Arrow | Extra
    .SetDisplayDirective(NaiveCollapseDisplayDirective.Show) // or If
    .AddItem("p1", "General", new NaiveText("General settings"), isExpanded: true,
        headerExtra: new NaiveTag("Default", NaiveStatus.Info).SetSize(NaiveSize.Small))
    .AddItem(
        new NaiveCollapseItem("p2", "Security", new NaiveText("Security settings"))
            .SetArrowBuilder(collapsed => new NaiveIcon(collapsed ? NaiveIconKind.Plus : NaiveIconKind.Minus, 14))
    )
    .AddItem(new NaiveCollapseItem("p3", "Locked", new NaiveText("Disabled")).SetDisabled(true));

collapse.ItemToggled += (key, expanded) => { /* react */ };
collapse.ItemHeaderClicked += args => { /* args.Key, args.Expanded, args.Item */ };
collapse.ExpandedKeysChanged += keys => { /* IReadOnlyList<string> */ };
```

### `NaiveText`, `NaiveHeading`, `NaiveGradientText`

```csharp
var h1 = new NaiveHeading("Dashboard", level: 1);
var h2 = new NaiveHeading("Metrics", level: 2).PrefixBar(); // vertical emerald accent bar

var muted  = new NaiveText("Caption text").SetDepth(NaiveTypographyDepth.Depth3);
var status = new NaiveText("Healthy").SetStatus(NaiveStatus.Success).Strong();
var code   = new NaiveText("NaiveTheme.Apply()").Code();

var grad = new NaiveGradientText("MewUI.NaiveUI", NaiveStatus.Success) { FontSize = 26.0 };
var customGrad = new NaiveGradientText("Custom").Gradient(Color.FromHex("#18A058"), Color.FromHex("#2080F0"));
```

### `NaiveDropdown`

```csharp
var dropdown = new NaiveDropdown(
    new NaiveButton("Actions").Type(NaiveButtonType.Primary).SetIcon(NaiveIconKind.ChevronDown)
)
    .AddOption("edit", "Edit", NaiveIconKind.Info)
    .AddOption("search", "Find", NaiveIconKind.Search)
    .AddDivider()
    .AddOption("delete", "Delete", NaiveIconKind.Close, disabled: true);

dropdown.OptionSelected += opt => NaiveMessage.Info(window, $"Selected: {opt.Key}");
```

### `NaivePageHeader`

```csharp
var header = new NaivePageHeader("Release 1.0", "MewUI.NaiveUI")
    .SetHeader(new NaiveBreadcrumb().AddItem("Home").AddItem("Releases"))
    .SetAvatar(new NaiveAvatar("NU").Round().Colors(Color.FromHex("#18A058")))
    .SetExtra(new NaiveButton("Publish").Type(NaiveButtonType.Primary))
    .SetContent(new NaiveStatistic("Downloads", "12,480"));

header.BackClicked += () => { /* navigate back */ };
```

---

## Navigation Controls

### `NaiveMenu`

Navigation menu matching `<n-menu>` supporting Vertical & Horizontal modes (`NaiveMenuMode`), Inverted dark navy chrome (`#001428`), `Accordion` single-open submenus, item groups (`NaiveMenuOption.Group`) & dividers (`NaiveMenuOption.Divider`), trailing `Extra` labels, collapsed icon-rail floating popup submenus, and `ShowOption(key)` ancestor expansion.

```csharp
var menu = new NaiveMenu()
    .SetMode(NaiveMenuMode.Vertical) // or Horizontal
    .SetAccordion(true)
    .SetInverted(false)
    .SetOptions([
        NaiveMenuOption.Group("sec", "CORE", [
            new NaiveMenuOption("home", "Overview", NaiveIconKind.Info, extra: "⌘1"),
        ]),
        NaiveMenuOption.Divider("d1"),
        new NaiveMenuOption(
            "settings",
            "Settings",
            NaiveIconKind.User,
            children: [
                new NaiveMenuOption("profile", "Profile"),
                new NaiveMenuOption("billing", "Billing"),
            ]
        ),
    ])
    .Expand("settings");

menu.SelectedKey = "home";
menu.Selected += opt => { /* switch page by opt.Key */ };
menu.ShowOption("billing"); // expands ancestor submenus
menu.IsCollapsed = true;    // 64px icon rail with floating popup submenus
```

### `NaiveTabs`

Supports `NaiveTabType.Line`, `Bar`, `Segment`, and `Card` with smooth VSync sliding active indicators, 4 edge placements (`NaiveTabPlacement`: `Top`, `Bottom`, `Left`, `Right`), `JustifyContent`, `TabSize`, `Prefix`/`Suffix` slots, `Addable` (`TabAdded`), `Closable` (`TabClosed`), per-tab icons, and `BeforeLeave` guards.

```csharp
var tabs = new NaiveTabs()
    .SetType(NaiveTabType.Line) // Line, Bar, Segment, Card
    .SetPlacement(NaiveTabPlacement.Top) // Top, Bottom, Left, Right
    .SetJustifyContent(NaiveTabJustify.Start)
    .SetSlots(prefix: new NaiveTag("v2", NaiveStatus.Primary).SetSize(NaiveSize.Small))
    .Closable(false)
    .Addable(false)
    .AddTab("t1", "Overview", new NaiveText("Overview content"))
    .AddTab("t2", "Details", new NaiveText("Details content"))
    .AddTab("t3", "Locked", null, disabled: true);

tabs.SelectionChanged += (pane, index) => { /* react */ };
tabs.TabClosed += (pane, index) => { /* react */ };
```

### `NaiveBreadcrumb`

```csharp
var breadcrumb = new NaiveBreadcrumb()
    .SetSeparator("/")
    .AddItem("Home", NaiveIconKind.User)
    .AddItem("Components")
    .AddItem("Breadcrumb");

breadcrumb.ItemClicked += (item, index) => { /* navigate to ancestor */ };
```

### `NaiveSteps`

```csharp
var steps = new NaiveSteps()
    .SetOrientation(Orientation.Horizontal) // or Orientation.Vertical
    .AddStep("Configure", "Select tokens")
    .AddStep("Build", "Compile net8.0 + net10.0")
    .AddStep("Ship", "Publish NuGet")
    .SetCurrent(2, NaiveStepStatus.Process); // Wait, Process, Finish, Error
```

### `NaivePagination`

```csharp
var pager = new NaivePagination(page: 1, pageCount: 20);
pager.PageChanged += page => { /* reload page */ };
```

### `NaiveBackTop`

```csharp
var backTop = new NaiveBackTop(myScrollViewer);
backTop.Clicked += () => { /* optional notification */ };
```
