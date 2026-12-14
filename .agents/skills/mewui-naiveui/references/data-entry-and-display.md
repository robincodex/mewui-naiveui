# Data Entry & Data Display Controls

All controls live in `MewUI.NaiveUI.Controls`.

## Data Entry & Form Controls

### `NaiveInput`, `NaiveInputGroup` & `NaiveInputGroupLabel`

Full NaiveUI `<n-input>` and `<n-input-group>` parity with `Text`, `Password` (`ShowPasswordOn`: `Click` / `MouseDown` eye toggle), `Textarea` (`Rows`, bottom-right character counter), and `Pair` (`From – To`) modes, `Prefix` / `Suffix` slots, `Clearable`, VSync `Loading` spinner, `MaxLength` & `ShowCount`, live `AllowInput` validation, pill `Round`, sizes (`Tiny`/`Small`/`Medium`/`Large`), validation `Status`, `ReadOnly`, `Disabled`, and seamless horizontal joining via `NaiveInputGroup` + `NaiveInputGroupLabel`.

```csharp
var search = new NaiveInput("Search...")
    .Clearable()
    .SetPrefix(NaiveIconKind.Search)
    .SetMaxLength(40)
    .ShowCounter();

var password = new NaiveInput("Password")
    .AsPassword(NaivePasswordRevealMode.Click)
    .Clearable();

var note = new NaiveInput("Write note...")
    .AsTextarea(rows: 3)
    .SetMaxLength(200)
    .ShowCounter();

var urlGroup = new NaiveInputGroup()
    .Add(new NaiveInputGroupLabel("https://"))
    .Add(new NaiveInput("domain") { Width = 180 })
    .Add(new NaiveInputGroupLabel(".com"))
    .Add(new NaiveButton("Open").Type(NaiveButtonType.Primary));
```

### `NaiveInputNumber`

Full NaiveUI `<n-input-number>` parity supporting nullable `decimal? Value`, `Min` / `Max` / `Step` / `Precision`, `ButtonPlacement` (`Right` or `Both`), `ShowButton`, `Clearable`, `Prefix` / `Suffix` slots, custom `Format` & `Parse` hooks, custom `Validator`, keyboard Up/Down stepping, sizes, validation `Status`, `ReadOnly`, `Disabled`, and `NaiveInputGroup` / `NaiveFormItem` integration.

```csharp
var price = new NaiveInputNumber(1250.50m)
    .SetRange(0, 100000)
    .SetStep(50)
    .SetPrecision(2)
    .SetPrefix("$")
    .SetButtonPlacement(NaiveInputNumberButtonPlacement.Both)
    .Clearable();

price.ValueChanged += val => { /* decimal? */ };
```

### `NaiveSelect`

NaiveUI selector matching `<n-select>` supporting single/multiple selection (`Value`/`Values`), grouped options (`NaiveSelectGroupOption` or flat `Group`), client-side `Filterable` & custom `Filter` predicate, `Remote` search (`Search` event), dynamic creatable `Tag` mode (`OptionCreated`), numeric & responsive `MaxTagCount`, `FallbackOption` synthesis, custom `RenderLabel` / `RenderOption` / `RenderTag`, `#header` / `#action` / `#empty` slots, `Clearable`, `Loading`, `ShowArrow`, `ShowCheckmark`, `ConsistentMenuWidth`, sizes, validation `Status`, `NaiveFormItem`, `NaiveInputGroup`, and keyboard navigation.

```csharp
var single = new NaiveSelect("Select a song...")
    .Clearable()
    .SetGroupedOptions([
        new NaiveSelectGroupOption("UI", [
            new NaiveSelectOption("Aprillz.MewUI", "mewui"),
            new NaiveSelectOption("MewUI.NaiveUI", "naiveui"),
            new NaiveSelectOption("Legacy", "legacy", Disabled: true),
        ]),
    ])
    .SetValue("naiveui");

var tags = new NaiveSelect("Pick or type tags...")
    .Multiple()
    .Filterable()
    .Tag()
    .ResponsiveMaxTagCount()
    .Clearable()
    .SetOptions(["C#", "NativeAOT", "Direct2D"])
    .SetValues(["C#"]);

single.ValueChanged += (value, option) => { /* handle change */ };
tags.ValuesChanged += (values, options) => { /* handle multi-change */ };
```

### `NaivePopselect`

Lightweight anchored popup option picker mirroring `<n-popselect>` with directional pointer arrow (`ShowArrow = true`), 12-way `NaivePopoverPlacement` (defaults to `Bottom`), single & multiple selection, grouped options (`NaiveSelectGroupOption`), `NaiveSize` tiers, `Scrollable` overflow (`MaxMenuHeight`), `FormatLabel` / `RenderLabel`, `#header` / `#action` / `#empty` slots, Click / Hover / Focus / Manual triggers, and keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`/`Enter`/`Escape`).

```csharp
var triggerBtn = new NaiveButton("Drive My Car").Secondary();
var popselect = new NaivePopselect(
    triggerBtn,
    [
        new NaiveSelectOption("Drive My Car", "song1"),
        new NaiveSelectOption("Norwegian Wood", "song2", Disabled: true),
        new NaiveSelectOption("Nowhere Man", "song3"),
    ]
)
    .SetValue("song1")
    .SetPlacement(NaivePopoverPlacement.BottomStart)
    .SetScrollable(true, maxHeight: 200.0)
    .SetShowArrow(true);

popselect.ValueChanged += (value, option) => triggerBtn.Label = option?.Label ?? "Select";

// Multiple selection with custom row renderer
var multi = new NaivePopselect(new NaiveButton("Filters"))
    .SetMultiple(true)
    .SetOptions([new("Active", "active"), new("Archived", "archived")])
    .SetSelectedValues(["active"]);
multi.SelectedValuesChanged += values => { /* handle multi-select */ };
```

### `NaiveTreeSelect`

NaiveUI hierarchical tree selector matching `<n-tree-select>` with single and multiple tag selection (`IsMultiple`, `MaxTagCount`, `ResponsiveMaxTagCount`), tri-state `Checkable` checkboxes, parent-child `Cascade` propagation, `All` / `Parent` / `Child` check strategies (`CheckStrategy`), full ancestor path display (`ShowPath`, `Separator`), inline `Filterable` tree search with automatic branch expansion, async lazy loading (`OnLoad` with chevron VSync spinner), `OverrideNodeClickBehavior`, optional `ShowLine` guide lines, `#header` / `#action` / `#empty` slots, sizes, validation statuses, and `NaiveInputGroup` joining.

```csharp
var treeOptions = new[]
{
    new NaiveTreeSelectOption(
        "album-1",
        "Rubber Soul",
        [
            new NaiveTreeSelectOption("song-1", "Drive My Car", prefixIcon: NaiveIconKind.Star),
            new NaiveTreeSelectOption("song-2", "Norwegian Wood", prefixIcon: NaiveIconKind.Star),
        ]
    ),
};

// Checkable cascading multiple tree select with Parent check strategy
var treeSelect = new NaiveTreeSelect("Select nodes...")
    .SetOptions(treeOptions)
    .Multiple()
    .Checkable()
    .Cascade()
    .SetCheckStrategy(NaiveTreeSelectCheckStrategy.Parent)
    .Filterable()
    .ExpandAll()
    .WithShowPath()
    .Clearable();

treeSelect.ValuesChanged += (keys, options) => { /* react to effective selected keys */ };

// Click parent to expand, only leaves selectable
var leafOnly = new NaiveTreeSelect("Pick a leaf")
    .SetOptions(treeOptions)
    .WithShowLine()
    .SetOverrideNodeClickBehavior(opt =>
        opt.CanExpand
            ? NaiveTreeSelectNodeClickAction.ToggleExpand
            : NaiveTreeSelectNodeClickAction.ToggleSelect
    );
```

### `NaiveAutoComplete`

NaiveUI autocomplete input matching `<n-auto-complete>` with static or dynamic (`SetOptionsProvider` / `SetGroupedOptionsProvider`) suggestions, grouped headers (`NaiveAutoCompleteGroupOption`), custom label/row renderers (`SetRenderLabel` / `SetRenderOption`), `Prefix`/`Suffix` slots, `Clearable`, inline `Loading` spinner, `GetShow`, `WithBlurAfterSelect`, `WithClearAfterSelect`, `Placement`, `Status`, `InputSize`, `Round`, `Disabled`, and Up/Down/Enter/Escape keyboard navigation.

```csharp
var emailAc = new NaiveAutoComplete("Enter your email...")
    .Clearable()
    .WithBlurAfterSelect()
    .SetPrefix(new NaiveIcon(NaiveIconKind.Search, 15.0))
    .SetGetShow(v => v.Length > 0)
    .SetOptionsProvider(v =>
    {
        string prefix = v.Split('@')[0];
        return ["@gmail.com", "@163.com", "@qq.com"]
            .Select(d => new NaiveAutoCompleteOption(prefix + d, prefix + d))
            .ToList();
    });

emailAc.OptionSelected += opt => { /* handle selected option */ };
emailAc.ValueChanged += text => { /* handle typing */ };

// Grouped options with disabled items
var grouped = new NaiveAutoComplete("Pick a package...")
    .SetGroupedOptions([
        new NaiveAutoCompleteGroupOption("UI", [
            new NaiveAutoCompleteOption("MewUI.NaiveUI", "MewUI.NaiveUI"),
            new NaiveAutoCompleteOption("Legacy", "Legacy", Disabled: true),
        ]),
    ]);
```

### `NaiveSwitch`

NaiveUI toggle switch matching `<n-switch>` with VSync rubber-band elastic thumb stretch, 280ms `cubic-bezier(0.4, 0, 0.2, 1)` glide & rail color cross-fade, Small/Medium/Large sizes (`32×18`, `40×22`, `48×26`), pill or square (`Square()`) geometry, checked/unchecked rail text, thumb icons, custom rail colors, and an embedded breathing-arc loading spinner.

```csharp
var basic = new NaiveSwitch(true); // Small / Medium / Large
var square = new NaiveSwitch(true).Square();
var labeled = new NaiveSwitch(true).SetRailText("ON", "OFF");
var iconSwitch = new NaiveSwitch(true)
    .Size(NaiveSize.Large)
    .SetThumbIcons(NaiveIconKind.Moon, NaiveIconKind.Sun);
var loadingSwitch = new NaiveSwitch(true).Loading(true);
var customColors = new NaiveSwitch(true)
    .SetRailColors(Color.FromHex("#D03050"), Color.FromHex("#2080F0"));

basic.CheckedChanged += isOn => { /* react to toggle */ };
```

### `NaiveSlider`

NaiveUI slider input matching `<n-slider>` with single-thumb and dual-thumb range selection (`IsRange`, smooth handle crossing), decimal `Step` precision, `Marks` with active/inactive dots and clickable labels, `StepToMarks` (`step="mark"`), horizontal/vertical (`Vertical()`) and `Reverse()` orientations, scroll-aware floating value tooltips (`TooltipEnabled`, tri-state `ShowTooltip`, `TooltipPlacement`, `FormatTooltip`), keyboard navigation (Arrow keys, `PageUp`/`PageDown`, `Home`/`End`), `ThumbIcon` and custom `RenderThumb` (`#thumb` slot), `DragStarted`/`DragEnded` lifecycle events, and `NaiveFormItem` validation status integration.

```csharp
var basic = new NaiveSlider(30.0).SetStep(1.0);
basic.ValueChanged += v => { /* react to live value */ };
basic.DragEnded += () => { /* commit on pointer release */ };

// Dual-thumb range slider with smooth handle crossing
var range = new NaiveSlider((20.0, 70.0)).SetStep(5.0);
range.RangeValueChanged += (start, end) => { /* handle [start, end] */ };

// Marks & snap-to-marks (step="mark") + custom tooltip formatting
var marks = new Dictionary<double, string>
{
    [0] = "0°C",
    [20] = "20°C",
    [37] = "37°C",
    [100] = "100°C",
};
var marked = new NaiveSlider(37.0)
    .SetMarks(marks)
    .SnapToMarks()
    .SetFormatTooltip(v => $"{v:0}°C")
    .AlwaysShowTooltip(true);

// Vertical, reversed, and custom thumb icon / canvas renderer
var vertical = new NaiveSlider(60.0).Vertical().Reverse();
vertical.Height = 180.0;

var customThumb = new NaiveSlider(55.0)
    .SetThumbIcon(NaiveIconKind.Star)
    .SetStatus(NaiveStatus.Info);
```

### `NaiveForm` & `NaiveFormItem`

Validates child fields, displays required red `*` indicators and inline error messages, and automatically applies `.NaiveStatus(NaiveStatus.Error)` to hosted `TextBox`, `PasswordBox`, `NumericUpDown`, `ComboBox`, and `MultiLineTextBox` controls.

```csharp
var username = new TextBox { Placeholder = "At least 3 characters" };
var email    = new TextBox { Placeholder = "name@example.com" };
var dueDate  = new NaiveDatePicker { Placeholder = "Select due date" };

var form = new NaiveForm
{
    LabelPlacement = NaiveFormLabelPlacement.Left, // Top or Left
    LabelWidth = 110.0,
}
    .AddItem(new NaiveFormItem(
        "Username",
        username,
        required: true,
        validator: () => string.IsNullOrWhiteSpace(username.Text) || username.Text.Length < 3
            ? "Username must be at least 3 characters."
            : null
    ))
    .AddItem(new NaiveFormItem(
        "Email",
        email,
        required: true,
        validator: () => string.IsNullOrWhiteSpace(email.Text) || !email.Text.Contains('@')
            ? "Enter a valid email address."
            : null
    ))
    .AddItem(new NaiveFormItem(
        "Due Date",
        dueDate,
        required: true,
        validator: () => !dueDate.SelectedDate.HasValue ? "Due date is required." : null
    ));

var submitBtn = new NaiveButton("Submit").Type(NaiveButtonType.Primary);
submitBtn.Click += () =>
{
    if (form.Validate())
    {
        // All rules passed
    }
};
form.AddElement(submitBtn);
```

### `NaiveDatePicker`

Full NaiveUI `<n-date-picker>` parity supporting `Date`, `DateTime`, dual-calendar `DateRange` & `DateTimeRange`, `Month`, `Year`, `Quarter`, and `Week` modes, NaiveUI web-style top editable date `TextBox` + embedded `NaiveTimePicker` header bar (`TimePickerFormat`), `« ‹ › »` year/month navigation with grid drill-down, `Shortcuts` (`NaiveDateShortcut`), `IsDateDisabled` predicate, customizable `Actions` (`Clear` / `Now` / `Confirm`), inline `AsPanel()` mode, sizes, and validation statuses (auto-wired with `NaiveFormItem`).

```csharp
var picker = new NaiveDatePicker(NaiveDatePickerType.Date)
    .SetShortcuts([
        NaiveDateShortcut.ForDate("Today", () => DateTime.Today),
        NaiveDateShortcut.ForDate("Yesterday", () => DateTime.Today.AddDays(-1)),
    ])
    .SetDateDisabled(d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
picker.SelectedDate = new DateOnly(2026, 12, 9);
picker.SelectedDateChanged += date => { /* DateOnly? */ };

// DateTime with top editable date TextBox + embedded NaiveTimePicker (time-picker-format)
var dtPicker = new NaiveDatePicker(NaiveDatePickerType.DateTime)
    .SetTimePickerFormat("HH:mm:ss");
dtPicker.SelectedDateTime = new DateTime(2026, 12, 9, 14, 30, 0);

// Dual-calendar date range with shortcuts
var rangePicker = new NaiveDatePicker(NaiveDatePickerType.DateRange)
    .SetShortcuts([
        NaiveDateShortcut.ForRange("Last 7 Days", () => (DateTime.Today.AddDays(-6), DateTime.Today)),
    ]);
rangePicker.SelectedRange = (new DateTime(2026, 12, 5), new DateTime(2026, 12, 18));
rangePicker.SelectedRangeChanged += range => { /* (DateTime Start, DateTime End)? */ };

// Inline embedded calendar panel (panel = true)
var inlinePanel = new NaiveDatePicker(NaiveDatePickerType.Date).AsPanel();
```

### `NaiveTimePicker`

Full NaiveUI `<n-time-picker>` parity with stateless scrollable Hour / Minute / Second / AM-PM columns (auto-scrolling to active selection on open), 12-hour mode (`Use12Hours`), format-driven visible columns (`"HH:mm"` renders 2 columns), custom step intervals or explicit option lists (`SetSteps` / `Hours` / `Minutes` / `Seconds`), per-unit disabled callbacks (`SetDisabledTime`), customizable `Actions` (`Clear` / `Now` / `Confirm`), sizes, and validation statuses (auto-wired with `NaiveFormItem`).

```csharp
var timePicker = new NaiveTimePicker()
    .SetSteps(hourStep: 1, minuteStep: 15, secondStep: 30)
    .SetActions(NaiveTimePickerActions.Clear | NaiveTimePickerActions.Now | NaiveTimePickerActions.Confirm)
    .SetDisabledTime(
        isHourDisabled: h => h < 9 || h > 18,
        isMinuteDisabled: (m, h) => h == 18 && m > 0
    );
timePicker.SelectedTime = new TimeOnly(14, 30, 0);
timePicker.SelectedTimeChanged += time => { /* TimeOnly? */ };

// 12-hour AM/PM mode
var amPmPicker = new NaiveTimePicker().SetUse12Hours();
amPmPicker.SelectedTime = new TimeOnly(14, 15, 0); // Formats as "02:15:00 PM"
```

### `NaiveCascader`

Full NaiveUI `<n-cascader>` multi-column selector supporting single and multiple modes, cascading tri-state checkboxes (`Cascade` + `CheckStrategy`: `All` / `Parent` / `Child`), click or hover expansion (`ExpandTrigger`), inline path search (`Filterable`), remote async lazy loading (`Remote` + `IsLeaf = false`), custom `#action` footer (`SetAction`), `ShowPath`, `Separator`, `MaxTagCount`, sizes, and validation statuses (auto-wired with `NaiveFormItem`).

```csharp
var cascader = new NaiveCascader()
    .SetExpandTrigger(NaiveCascaderExpandTrigger.Hover)
    .Filterable()
    .SetOptions([
        new NaiveCascaderOption(
            "cn", "China",
            [
                new NaiveCascaderOption("zj", "Zhejiang", [
                    new NaiveCascaderOption("hz", "Hangzhou"),
                    new NaiveCascaderOption("nb", "Ningbo"),
                ]),
            ]
        ),
    ]);

cascader.SelectByValue("hz"); // Programmatic selection
cascader.SelectionChanged += path =>
{
    string? leaf = cascader.SelectedValue;
    string label = cascader.GetDisplayText();
};

// Multiple mode with cascading checkboxes, MaxTagCount, and CheckStrategy
var multi = new NaiveCascader()
    .Multiple()
    .SetCascade(true)
    .SetCheckStrategy(NaiveCascaderCheckStrategy.Parent)
    .SetMaxTagCount(2)
    .SetShowPath(false)
    .SetOptions(options)
    .SelectValues(["hz", "nb"]);
multi.MultipleSelectionChanged += values => { /* IReadOnlyList<string> */ };

// Remote async lazy loading
var remote = new NaiveCascader()
    .SetOptions([new NaiveCascaderOption("asia", "Asia", isLeaf: false)])
    .Remote(async node =>
    {
        await Task.Delay(300);
        node.SetChildren([new NaiveCascaderOption("tokyo", "Tokyo", isLeaf: true)]);
    });
```

### `NaiveUpload`

Supports standard Button mode and dashed Dragger drop-zone mode, invoking MewUI's native `FileDialog.OpenFilesAsync`.

```csharp
// Button mode
var upload = new NaiveUpload
{
    ButtonText = "Upload File",
    Multiple = true,
    MaxFiles = 5,
    Filters = [new FileFilter("Images", ["*.png", "*.jpg"])],
};

// Dashed dragger mode
var dragger = new NaiveUpload
{
    DraggerTitle = "Click to pick files",
    DraggerHint = "Supports PNG, JPG, and PDF up to 5 files.",
}.Dragger();

upload.FilesChanged += files => { /* IReadOnlyList<NaiveUploadFile> */ };
```

### `NaiveRate`

```csharp
var rate = new NaiveRate(value: 3.5, count: 5)
    .Half()       // Enables 0.5-star increments
    .SetColor(Color.FromHex("#FFCC33"));

rate.AllowClear = true; // Clicking the active value resets to 0
rate.ValueChanged += value => { /* double */ };

// Display-only mode
var readonlyRate = new NaiveRate(4.5, 5).Half().ReadOnly();
```

### `NaiveTransfer`

Modern NaiveUI `<n-transfer>` unified dual-pane control with immediate Source-checkbox synchronization, trailing Target remove (`×`) buttons, `Select all` / `Unselect all` & `Clear` header actions, independent `SourceFilterable` / `TargetFilterable` search inputs, custom `Filter` predicate, `RenderSourceLabel` / `RenderTargetLabel` / `RenderSourceList` (for Tree Transfer), sizes (`Small`/`Medium`/`Large`), `Disabled`, and `NaiveFormItem` validation status.

```csharp
var transfer = new NaiveTransfer()
    .SetTitles("Source", "Selected")
    .SetSourceFilterable()
    .SetTargetFilterable()
    .SetRenderTargetLabel(item =>
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Add(new NaiveAvatar(item.Label[..1]).Size(22).Round());
        row.Add(new NaiveText(item.Label));
        return row;
    })
    .SetItems(
        [
            new NaiveTransferItem("k1", "Alpha"),
            new NaiveTransferItem("k2", "Beta"),
            new NaiveTransferItem("k3", "Gamma", Disabled: true),
        ],
        initialTargetKeys: ["k2"]
    );

transfer.TargetKeysChanged += keys => { /* IReadOnlyCollection<string> */ };
```

### `NaiveDynamicInput` & `NaiveDynamicInput<TItem>`

Full NaiveUI `<n-dynamic-input>` parity supporting `Input` and `Pair` (`Key`/`Value`) presets, optional circular up/down sort buttons (`ShowSortButtons`), `MinCount` / `MaxCount`, custom `OnCreateValue` / `OnCreatePair` / `OnRemove` hooks, custom `#action` slots (`RenderAction`), sizes, disabled state, `NaiveFormItem` validation status, and AOT-safe generic `NaiveDynamicInput<TItem>` for arbitrary multi-control row layouts.

```csharp
// Basic input preset with sorting
var tags = new NaiveDynamicInput()
    .SetPlaceholder("Enter tag...")
    .SetRange(1, 6)
    .ShowSortButtons()
    .SetValues(["Alpha", "Beta"]);
tags.ValuesChanged += values => { /* IReadOnlyList<string> */ };

// Key-Value Pair preset
var envVars = new NaiveDynamicInput(NaiveDynamicInputPreset.Pair)
    .SetPairPlaceholders("Key", "Value")
    .ShowSortButtons()
    .SetPairs([new NaiveDynamicInputPair("HOST", "localhost")]);
envVars.PairsChanged += pairs => { /* IReadOnlyList<NaiveDynamicInputPair> */ };

// Generic custom row template (NaiveDynamicInput<TItem>)
var rules = new NaiveDynamicInput<(bool Enabled, string Name)>()
    .ShowSortButtons()
    .SetOnCreate(i => (true, $"Rule #{i + 1}"))
    .SetRenderItem(ctx => new NaiveText(ctx.Value.Name))
    .SetItems([(true, "Primary")]);
```

### `NaiveDynamicTags`

Full NaiveUI `<n-dynamic-tags>` parity for inline tag creation and removal with dashed `+` trigger switching to a size-matched inline `TextBox` (Enter/blur to add, Escape to cancel), semantic `TagType`, `TagSize` (`Small`/`Medium`/`Large`), `Round`, `Closable`, `Bordered`, `Strong`, custom `TagColor`, `Max`, `AllowDuplicates`, `OnCreate` transform/validation hook, custom `RenderTag` / `RenderTrigger` / `RenderInput` slots (e.g. embedding `NaiveAutoComplete`), `Disabled`, and `NaiveFormItem` validation status.

```csharp
var dynTags = new NaiveDynamicTags(["MewUI", "NaiveUI"])
    .SetType(NaiveStatus.Success)
    .Round()
    .SetMax(5)
    .SetInputPlaceholder("New tag")
    .SetOnCreate(raw => raw.Trim());

dynTags.TagsChanged += tags => { /* IReadOnlyList<string> */ };
```

---

## Data Display Controls

### `NaiveCarousel`

Mirrors NaiveUI's `<n-carousel>` with `Slide` / `Fade` / `Card` (3D-scaled flanking cards) effects, `Horizontal` / `Vertical` directions, multi-slide viewports (`SlidesPerView`, `SpaceBetween`, `CenteredSlides`), seamless `Loop` wrap-around, VSync `AnimationClock` transitions, hover-pausing `Autoplay` (`Interval`), `Draggable`, `Mousewheel`, `Keyboard`, built-in translucent arrows (`ShowArrow`), `Dot`/`Line` indicators across `Bottom`/`Top`/`Left`/`Right` (`DotPlacement`, `Click`/`Hover` `Trigger`), and custom `RenderArrow` / `RenderDots` slots.

```csharp
var carousel = new NaiveCarousel([slide1, slide2, slide3, slide4])
    .SetEffect(NaiveCarouselEffect.Card) // Slide, Fade, Card
    .SetShowArrow(true)
    .SetDotType(NaiveCarouselDotType.Line)
    .SetDraggable(true)
    .SetAutoplay(true, intervalMs: 3500);
carousel.Height = 240.0;
carousel.CurrentIndexChanged += (current, last) => { /* handle change */ };
```

### `NaiveDataTable<TItem>`

Zero-reflection, NativeAOT-safe data table mirroring `<n-data-table>` with checkbox/radio selection (`SelectionMode`, tri-state Select All, `RowCheckDisabled`), single & multi-column priority sorting (`SetSorter`, `SetCustomSorter`), anchored column filter popovers (`SetFilters`), custom `RenderCell` elements, expandable detail rows (`SetExpandable`), hierarchical tree data (`SetTreeData`), 2-level grouped headers, drag-resizable columns (`SetResizable`), sticky headers & fixed Left/Right columns (`SetScroll(maxHeight, scrollX)` + `SetFixed`), summary rows (`SetSummary`, `SummaryPlacement`), `Loading` spin overlay, `SingleLine`/`SingleColumn`/`BottomBordered`/`IsStriped`, integrated `NaivePagination` (`SetPagination` + `ShowSizePicker`), and custom `#empty` slot.

```csharp
record UserRow(string Id, string Name, string Dept, int Score);

var table = new NaiveDataTable<UserRow>()
    .Striped()
    .SetSelectionMode(NaiveDataTableSelectionMode.Multiple, r => r.Id)
    .SetExpandable(r => new NaiveText($"Details for {r.Name}"))
    .SetPagination(pageSize: 10, showSizePicker: true)
    .AddColumn(new NaiveTableColumn<UserRow>("name", "Name", r => r.Name, width: 160)
        .SetFixed(NaiveDataTableFixedSide.Left)
        .SetResizable(true)
        .SetSummary(_ => "Total"))
    .AddColumn(new NaiveTableColumn<UserRow>("dept", "Dept", (r, _) => new NaiveTag(r.Dept, NaiveStatus.Info), width: 110)
        .SetFilters([new("Eng", "Eng"), new("Design", "Design")], (v, r) => r.Dept == v))
    .AddColumn(new NaiveTableColumn<UserRow>("score", "Score", r => $"{r.Score} pts", width: 110, alignment: TextAlignment.Right)
        .SetSorter(r => r.Score, priority: 1)
        .SetSummary(rows => rows.Sum(x => x.Score).ToString()))
    .SetItems([
        new UserRow("1", "Alice", "Eng", 96),
        new UserRow("2", "Bob", "Design", 88),
    ]);

table.CheckedRowKeysChanged += keys => { /* handle selection */ };
table.SortStatesChanged += orders => { /* handle multi-sort */ };
table.FilterChanged += (colKey, values) => { /* handle filter */ };
table.PageChanged += page => { /* handle paging */ };
// Call table.RefreshSelectionState() if RowCheckDisabled predicate depends on external mutable state.
```

### `NaiveTree`

Hierarchical tree with expand/collapse chevrons, optional cascading checkboxes, and disabled node protection.

```csharp
var tree = new NaiveTree()
    .Checkable()
    .SetNodes([
        new NaiveTreeNode("root", "Workspace", [
            new NaiveTreeNode("src", "src", [
                new NaiveTreeNode("file1", "Program.cs", icon: NaiveIconKind.File),
            ]),
            new NaiveTreeNode("locked", "Locked", disabled: true),
        ]),
    ])
    .ExpandAll();

tree.NodeSelected += node => { /* node.Key */ };
tree.CheckedKeysChanged += keys => { /* IReadOnlyCollection<string> */ };
```

### `NaiveStatistic`

```csharp
var stat = new NaiveStatistic("Active Users", "1,234,567")
    .SetPrefix("+")
    .SetSuffix("/ day")
    .SetStatus(NaiveStatus.Success);
```

### `NaiveTimeline`

```csharp
var timeline = new NaiveTimeline()
    .AddItem("Created", "Initialized repository", "09:00", NaiveStatus.Info)
    .AddItem("Verified", "All tests passed", "10:15", NaiveStatus.Success)
    .AddItem("Warning", "Memory spike observed", "11:00", NaiveStatus.Warning);
```

### `NaiveEmpty`

NaiveUI empty state placeholder matching `<n-empty>` with four size tiers (`Small`, `Medium`, `Large`, `Huge`), a pure-vector minimalist empty-tray glyph, `ShowIcon`/`ShowDescription` toggles, built-in `NaiveIconKind` override, and `#icon`, `#description`, and `#extra` slots.

```csharp
var empty = new NaiveEmpty("No matching results")
    .SetSize(NaiveEmptySize.Large)
    .SetIcon(NaiveIconKind.Search)
    .SetExtra(new NaiveButton("Reload").Size(NaiveSize.Small).Secondary());
```

### `NaiveCountdown`

NaiveUI countdown display matching `<n-countdown>` with monotonic clock precision (`0..3`), VSync sub-second updates (`AnimationClock`), `Active` pause/resume, `Reset()`, `Finished` event, and custom `RenderText` / `RenderContent` delegates.

```csharp
var countdown = new NaiveCountdown(TimeSpan.FromSeconds(60), active: true, precision: 2)
{
    TextFontSize = 20.0,
    Status = NaiveStatus.Primary,
};
countdown.Finished += () => { /* countdown reached zero */ };
countdown.Reset();
```

### `NaiveQrCode`

Pure-C#, zero-dependency, NativeAOT-safe ISO/IEC 18004 QR code display matching `<n-qr-code>` (Versions 1–40, UTF-8 byte mode, L/M/Q/H Reed-Solomon error correction, 8-mask penalty scoring) with custom colors, quiet-zone padding, corner radius, and centered `IconImage` / `IconKind` / `IconText` / `RenderIcon` badges.

```csharp
var qr = new NaiveQrCode("https://www.naiveui.com/", size: 140.0, NaiveQrCodeErrorCorrectionLevel.H)
    .SetPadding(12.0)
    .SetColors(Color.FromHex("#18A058"), Color.FromHex("#FFFFFF"))
    .SetIcon(NaiveIconKind.Star, iconSize: 36.0);
```

### `NaiveWatermark`

NaiveUI tiled watermark wrapper and fullscreen click-through overlay matching `<n-watermark>` with multi-line `\n` text, `TextAlign`, `Cross` row staggering, per-tile `Rotate` and `GlobalRotate`, raster `Image` or vector `IconKind`/`IconPathData`, theme-aware default `FontColor`, `Debug` tile cell borders, and automatic `Window.OverlayLayer` cleanup when `Fullscreen = true`.

```csharp
var protectedView = new NaiveWatermark("NaiveUI\nConfidential", contentPanel)
    .SetCross(true)
    .SetRotate(-15.0)
    .SetTileSize(220.0, 120.0)
    .SetFont(fontSize: 14.0, lineHeight: 20.0, textAlign: TextAlignment.Center);

// Fullscreen click-through watermark mounted in Window.OverlayLayer
var fullscreenWm = new NaiveWatermark("Internal Preview")
    .SetCross(true)
    .SetRotate(-18.0)
    .SetFullscreen(true, window);
```

### `NaiveColorPicker`

Powered by MewUI's built-in `ColorPicker` (`ColorPickerKind.Panel` / `Wheel` / `Both`) inside a NaiveUI popup with HEX/RGB/HSL/HSV live text input, alpha checkerboard, preset `Swatches`, `ShowPreview`, `Actions` (`Confirm` / `Clear`), sizes, and `NaiveFormItem` validation status.

```csharp
var picker = new NaiveColorPicker(Color.FromHex("#18A058"))
    .SetPickerKind(ColorPickerKind.Panel)
    .SetShowPreview(true)
    .SetActions(NaiveColorPickerActions.ClearAndConfirm)
    .SetSwatches(Color.FromHex("#18A058"), Color.FromHex("#2080F0"), Color.FromHex("#D03050"));
picker.ValueChanged += color => { /* live color */ };
picker.Confirmed += color => { /* committed color */ };
```

### `NaiveImage` & `NaiveImageGroup`

Image viewer matching `<n-image>` and `<n-image-group>` with `NaiveImageFit` (`Contain`, `Cover`, `Fill`, `None`, `ScaleDown`), `CornerRadius`, `FallbackSource`, placeholder/error slots, and a fullscreen lightbox preview with zoom, pan, rotate, flip, reset, and prev/next group navigation.

```csharp
var group = new NaiveImageGroup()
    .SetShowToolbar(true, showTooltip: true)
    .AddImage(new NaiveImage(ImageSource.FromFile("a.png"), 160, 110).SetFit(NaiveImageFit.Cover).SetCornerRadius(4))
    .AddImage(new NaiveImage(ImageSource.FromFile("b.png"), 160, 110).SetFit(NaiveImageFit.Cover).SetCornerRadius(4));
```

### `NaiveList`, `NaiveListItem` & `NaiveThing`

Structured list matching `<n-list>` / `<n-thing>` with `Bordered`, `ShowDivider`, `Hoverable`, `Clickable`, `Header`/`Footer`, `Prefix`/`Suffix`, and `ContentIndented` rich items.

```csharp
var list = new NaiveList()
    .SetBordered(true)
    .SetHoverable(true)
    .SetClickable(true)
    .SetHeader("Updates")
    .AddItem(new NaiveThing("Release 1.0", "2026-12-13", new NaiveText("All controls ready.")).SetContentIndented(true));
```

### `NaiveMarquee`

Continuous VSync horizontal ticker matching `<n-marquee>` with `Speed` (DIPs/sec), seamless `AutoFill` tiling, `Left`/`Right` travel direction, `PauseOnHover`, `Pause()`/`Resume()`, and text or arbitrary MewUI child elements.

```csharp
var marquee = new NaiveMarquee("Notice 1", "Notice 2", "Notice 3")
    .SetSpeed(56.0)
    .SetAutoFill(true)
    .SetDirection(NaiveMarqueeDirection.Left)
    .SetPauseOnHover(true);

var richMarquee = new NaiveMarquee()
    .SetItemGap(20.0)
    .Add(new NaiveTag("AOT", NaiveStatus.Success).Round())
    .Add(new NaiveTag("VSync", NaiveStatus.Info).Round());
```

### `NaiveNumberAnimation`

VSync animated numeric counter matching `<n-number-animation>` with `From`, `To`, `Duration`, `Precision`, `ShowSeparator`, `Prefix`/`Suffix`, `Play()`, `Reset()`, and `Finished`.

```csharp
var counter = new NaiveNumberAnimation(0, 12039, durationMs: 2200)
    .SetShowSeparator(true)
    .SetPrecision(0)
    .SetStatus(NaiveStatus.Primary);
```

### `NaiveHighlight`

Multi-pattern keyword highlighter matching `<n-highlight>` with literal (`AutoEscape = true`) or regex matching, `CaseSensitive`, multi-line wrapping, and customizable highlight pills.

```csharp
var hi = new NaiveHighlight("NaiveUI for NativeAOT desktop apps", "NaiveUI", "NativeAOT")
    .SetHighlightStyle(background: Color.FromHex("#18A058"), foreground: Color.FromRgb(255, 255, 255), cornerRadius: 3);
```

### `NaiveHeatmap`

Calendar activity heatmap matching `<n-heatmap>` with 5 built-in Light/Dark `NaiveHeatmapColorTheme` presets (`Green`, `Blue`, `Orange`, `Purple`, `Red`), custom `ActiveColors`, `FirstDayOfWeek`, `HeatmapSize`, hover tooltips, color legend, loading skeleton, and `CellClicked`.

```csharp
var heatmap = new NaiveHeatmap()
    .SetColorTheme(NaiveHeatmapColorTheme.Green)
    .SetData([new NaiveHeatmapDataPoint(new DateOnly(2026, 12, 13), 8)]);
heatmap.CellClicked += pt => { /* pt.Date, pt.Value */ };
```
