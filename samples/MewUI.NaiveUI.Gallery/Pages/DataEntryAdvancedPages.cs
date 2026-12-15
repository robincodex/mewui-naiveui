using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using static MewUI.NaiveUI.Gallery.Localization.GalleryI18n;

namespace MewUI.NaiveUI.Gallery.Pages;

/// <summary>
/// Builds individual Gallery showcase pages for advanced Data Entry components
/// (Cascader, DatePicker, DynamicInput, DynamicTags, Form, TimePicker, Transfer, TreeSelect, and Upload).
/// </summary>
internal static class DataEntryAdvancedPages
{
    /// <summary>
    /// Strongly typed sample row record demonstrated inside generic <see cref="NaiveDynamicInput{TItem}"/>.
    /// </summary>
    /// <param name="Enabled">
    /// Whether this rule is active.
    /// </param>
    /// <param name="Weight">
    /// Numeric priority weight.
    /// </param>
    /// <param name="Name">
    /// Rule display name.
    /// </param>
    private sealed record CustomDynamicRow(bool Enabled, int Weight, string Name);

    /// <summary>
    /// Builds the dedicated <see cref="NaiveCascader"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for remote selection feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildCascader(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Cascader (NaiveCascader)"),
            T(
                "Mirrors n-cascader with single/multiple selection, cascading checkboxes, hover expansion, filtering, async remote lazy-loading, and custom #action footers."
            )
        );

        NaiveText readout = new NaiveText(T("Selected: (none)")).SetDepth(
            NaiveTypographyDepth.Depth3
        );

        // 1. Hover Expand, Filterable & Multiple Cascade.
        NaiveCascader hoverCascader = new NaiveCascader()
            .SetPlaceholder(T("Hover Expand + Filterable..."))
            .SetExpandTrigger(NaiveCascaderExpandTrigger.Hover)
            .Filterable()
            .SetOptions(BuildRegionOptions());
        hoverCascader.Width = 280.0;
        hoverCascader.SelectionChanged += path =>
        {
            string summary =
                path.Count > 0 ? string.Join(" / ", path.Select(p => p.Label)) : T("(none)");
            readout.Text = F("Single Selected: {0}", summary);
        };

        NaiveCascader multiCascader = new NaiveCascader()
            .SetPlaceholder(T("Multiple + Cascade + MaxTagCount..."))
            .Multiple()
            .Filterable()
            .SetCheckStrategy(NaiveCascaderCheckStrategy.Child)
            .SetMaxTagCount(2)
            .SetShowPath(false)
            .SetOptions(BuildRegionOptions())
            .SelectValues(["hz", "nb", "sf"]);
        multiCascader.Width = 300.0;
        multiCascader.MultipleSelectionChanged += vals =>
            readout.Text =
                vals.Count > 0
                    ? F("Multiple Selected ({0}): {1}", vals.Count, string.Join(", ", vals))
                    : T("Multiple Selected: (none)");

        StackPanel primaryBody = GalleryHelpers.CreateVerticalStack();
        WrapPanel primaryRow = GalleryHelpers.CreateWrapRow(12.0);
        primaryRow.Add(hoverCascader);
        primaryRow.Add(multiCascader);
        primaryBody.Add(primaryRow);
        primaryBody.Add(readout);
        page.Add(
            new NaiveCard(T("Hover Expand, Filterable & Multiple Selection")).Body(primaryBody)
        );

        // 2. CheckStrategy.All, Action Footer & Remote Async Load.
        NaiveCascader checkAllCascader = new NaiveCascader()
            .SetPlaceholder(T("CheckStrategy.All + Action Footer..."))
            .SetCheckStrategy(NaiveCascaderCheckStrategy.All)
            .SetSeparator(" > ")
            .SetOptions(BuildRegionOptions());
        checkAllCascader.Width = 280.0;
        checkAllCascader.SetAction(
            new NaiveText(T("Tip: Click any parent or leaf node to select.")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        checkAllCascader.SelectionChanged += path =>
        {
            string summary =
                path.Count > 0 ? string.Join(" > ", path.Select(p => p.Label)) : T("(none)");
            readout.Text = F("Any-Level Selected: {0}", summary);
        };

        NaiveCascader remoteCascader = new NaiveCascader()
            .SetPlaceholder(T("Remote Async Lazy Load..."))
            .SetOptions([
                new NaiveCascaderOption("region-asia", T("Asia (Lazy)"), isLeaf: false),
                new NaiveCascaderOption("region-eu", T("Europe (Lazy)"), isLeaf: false),
            ])
            .Remote(async node =>
            {
                await Task.Delay(450);
                if (node.Value == "region-asia")
                {
                    node.SetChildren([
                        new NaiveCascaderOption("tokyo", T("Tokyo"), isLeaf: true),
                        new NaiveCascaderOption("singapore", T("Singapore"), isLeaf: true),
                        new NaiveCascaderOption("seoul", T("Seoul"), isLeaf: true),
                    ]);
                }
                else
                {
                    node.SetChildren([
                        new NaiveCascaderOption("berlin", T("Berlin"), isLeaf: true),
                        new NaiveCascaderOption("zurich", T("Zurich"), isLeaf: true),
                    ]);
                }
            });
        remoteCascader.Width = 280.0;
        remoteCascader.SelectionChanged += path =>
        {
            if (path.Count > 0)
            {
                NaiveMessage.Success(
                    owner,
                    F(
                        "Remote loaded & selected: {0}",
                        string.Join(" / ", path.Select(p => p.Label))
                    )
                );
            }
        };

        WrapPanel advRow = GalleryHelpers.CreateWrapRow(12.0);
        advRow.Add(checkAllCascader);
        advRow.Add(remoteCascader);
        page.Add(
            new NaiveCard(T("CheckStrategy.All, #action Footer & Remote Async Load")).Body(advRow)
        );

        // 3. Sizes, Statuses & Disabled.
        WrapPanel statesRow = GalleryHelpers.CreateWrapRow(12.0);
        NaiveCascader smallCascader = new NaiveCascader()
            .SetSize(NaiveSize.Small)
            .SetPlaceholder(T("Small 28px"))
            .SetOptions(BuildRegionOptions());
        smallCascader.Width = 175.0;

        NaiveCascader warnCascader = new NaiveCascader()
            .SetStatus(NaiveStatus.Warning)
            .SetPlaceholder(T("Warning status"))
            .SetOptions(BuildRegionOptions());
        warnCascader.Width = 175.0;

        NaiveCascader errCascader = new NaiveCascader()
            .SetStatus(NaiveStatus.Error)
            .SetPlaceholder(T("Error status"))
            .SetOptions(BuildRegionOptions());
        errCascader.Width = 175.0;

        NaiveCascader disabledCascader = new NaiveCascader()
            .SetOptions(BuildRegionOptions())
            .Disabled();
        disabledCascader.SelectByValue("hz");
        disabledCascader.Width = 175.0;

        statesRow.Add(smallCascader);
        statesRow.Add(warnCascader);
        statesRow.Add(errCascader);
        statesRow.Add(disabledCascader);
        page.Add(new NaiveCard(T("Sizes, Statuses & Disabled")).Body(statesRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveDatePicker"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDatePicker()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("DatePicker (NaiveDatePicker)"),
            T(
                "Mirrors n-date-picker with Date, DateTime, DateRange, DateTimeRange, Month, Year, Quarter, Week, shortcuts, disabled dates, and inline panel mode."
            )
        );

        NaiveText dateReadout = new NaiveText(F("DatePicker: {0}", "2026-12-09")).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        DateOnly todayDate = DateOnly.FromDateTime(DateTime.Today);

        // 1. Primary Date, DateTime & Range Pickers.
        NaiveDatePicker basicDatePicker = new NaiveDatePicker(
            NaiveDatePickerType.Date
        ).SetShortcuts([
            NaiveDateShortcut.ForDate(T("Today"), () => DateTime.Today),
            NaiveDateShortcut.ForDate(T("Yesterday"), () => DateTime.Today.AddDays(-1)),
        ]);
        basicDatePicker.SelectedDate = new DateOnly(2026, 12, 9);
        basicDatePicker.SelectedDateChanged += d =>
            dateReadout.Text = F(
                "Date: {0}",
                d.HasValue ? d.Value.ToString("yyyy-MM-dd") : T("(none)")
            );

        NaiveDatePicker dateTimePicker = new NaiveDatePicker(NaiveDatePickerType.DateTime)
            .SetPlaceholder(T("Select date & time"))
            .SetShortcuts([NaiveDateShortcut.ForDate(T("Now"), () => DateTime.Now)]);
        dateTimePicker.SelectedDateTime = new DateTime(2026, 12, 9, 14, 30, 0);
        dateTimePicker.SelectedDateTimeChanged += dt =>
            dateReadout.Text = F(
                "DateTime: {0}",
                dt.HasValue ? dt.Value.ToString("yyyy-MM-dd HH:mm:ss") : T("(none)")
            );

        NaiveDatePicker rangePicker = new NaiveDatePicker(
            NaiveDatePickerType.DateRange
        ).SetShortcuts([
            NaiveDateShortcut.ForRange(T("Last 7 Days"), () =>
                (DateTime.Today.AddDays(-6), DateTime.Today)
            ),
            NaiveDateShortcut.ForRange(T("This Month"), () =>
                (
                    new DateTime(todayDate.Year, todayDate.Month, 1),
                    new DateTime(
                        todayDate.Year,
                        todayDate.Month,
                        DateTime.DaysInMonth(todayDate.Year, todayDate.Month)
                    )
                )
            ),
        ]);
        rangePicker.SelectedRange = (new DateTime(2026, 12, 5), new DateTime(2026, 12, 18));
        rangePicker.SelectedRangeChanged += r =>
            dateReadout.Text = r.HasValue
                ? F("DateRange: {0:yyyy-MM-dd} - {1:yyyy-MM-dd}", r.Value.Start, r.Value.End)
                : T("DateRange: (none)");

        NaiveDatePicker dateTimeRangePicker = new(NaiveDatePickerType.DateTimeRange);
        dateTimeRangePicker.SelectedRange = (
            new DateTime(2026, 12, 9, 9, 0, 0),
            new DateTime(2026, 12, 12, 18, 0, 0)
        );

        StackPanel primaryBody = GalleryHelpers.CreateVerticalStack();
        WrapPanel primaryRow = GalleryHelpers.CreateWrapRow();
        primaryRow.Add(basicDatePicker);
        primaryRow.Add(dateTimePicker);
        primaryRow.Add(rangePicker);
        primaryRow.Add(dateTimeRangePicker);
        primaryBody.Add(primaryRow);
        primaryBody.Add(dateReadout);
        page.Add(new NaiveCard(T("Date, DateTime & Dual-Calendar Ranges")).Body(primaryBody));

        // 2. Month, Year, Quarter & ISO Week.
        WrapPanel unitRow = GalleryHelpers.CreateWrapRow();
        NaiveDatePicker monthPicker = new NaiveDatePicker(NaiveDatePickerType.Month).SetPlaceholder(
            T("Select month")
        );
        monthPicker.SelectedDate = new DateOnly(2026, 12, 1);

        NaiveDatePicker yearPicker = new NaiveDatePicker(NaiveDatePickerType.Year).SetPlaceholder(
            T("Select year")
        );
        yearPicker.SelectedDate = new DateOnly(2026, 1, 1);

        NaiveDatePicker quarterPicker = new NaiveDatePicker(
            NaiveDatePickerType.Quarter
        ).SetPlaceholder(T("Select quarter"));
        quarterPicker.SelectedDate = new DateOnly(2026, 10, 1);

        NaiveDatePicker weekPicker = new NaiveDatePicker(NaiveDatePickerType.Week).SetPlaceholder(
            T("Select week")
        );
        weekPicker.SelectedDate = new DateOnly(2026, 12, 9);

        unitRow.Add(monthPicker);
        unitRow.Add(yearPicker);
        unitRow.Add(quarterPicker);
        unitRow.Add(weekPicker);
        page.Add(new NaiveCard(T("Month, Year, Quarter & ISO Week")).Body(unitRow));

        // 3. Disabled Dates, Sizes, Statuses & Disabled.
        WrapPanel statesRow = GalleryHelpers.CreateWrapRow();
        statesRow.Add(
            new NaiveDatePicker(NaiveDatePickerType.Date)
                .SetPlaceholder(T("Weekends disabled"))
                .SetDateDisabled(d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        );
        NaiveDatePicker smallPicker = new NaiveDatePicker(NaiveDatePickerType.Date)
            .SetSize(NaiveSize.Small)
            .SetPlaceholder(T("Small 28px"));
        smallPicker.SetWidth(160.0);

        NaiveDatePicker warnPicker = new NaiveDatePicker(NaiveDatePickerType.Date)
            .SetStatus(NaiveStatus.Warning)
            .SetPlaceholder(T("Warning status"));
        warnPicker.SetWidth(160.0);

        NaiveDatePicker errPicker = new NaiveDatePicker(NaiveDatePickerType.Date)
            .SetStatus(NaiveStatus.Error)
            .SetPlaceholder(T("Error status"));
        errPicker.SetWidth(160.0);

        NaiveDatePicker disabledPicker = new NaiveDatePicker(NaiveDatePickerType.Date).Disabled();
        disabledPicker.SelectedDate = new DateOnly(2026, 12, 9);
        disabledPicker.SetWidth(160.0);

        statesRow.Add(smallPicker);
        statesRow.Add(warnPicker);
        statesRow.Add(errPicker);
        statesRow.Add(disabledPicker);
        page.Add(new NaiveCard(T("Disabled Dates, Sizes, Statuses & Disabled")).Body(statesRow));

        // 4. Inline Panel Mode.
        NaiveDatePicker inlinePanel = new NaiveDatePicker(NaiveDatePickerType.Date)
            .AsPanel()
            .SetShortcuts([NaiveDateShortcut.ForDate(T("Today"), () => DateTime.Today)]);
        inlinePanel.SelectedDate = new DateOnly(2026, 12, 9);
        inlinePanel.SelectedDateChanged += d =>
            dateReadout.Text = F(
                "Inline Panel: {0}",
                d.HasValue ? d.Value.ToString("yyyy-MM-dd") : T("(none)")
            );
        page.Add(new NaiveCard(T("Inline Panel Mode")).Body(inlinePanel));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveDynamicInput"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDynamicInput()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("DynamicInput (NaiveDynamicInput)"),
            T(
                "Mirrors n-dynamic-input with Input & Pair presets, up/down sorting, min/max bounds, joined pill action buttons, and custom typed row templates."
            )
        );

        // 1. Basic Input Preset.
        string[] initialEntries = [T("Alpha"), T("Beta"), T("Gamma")];
        NaiveText dynamicReadout = new NaiveText(
            F("Entries ({0}): {1}", initialEntries.Length, string.Join(", ", initialEntries))
        ).SetDepth(NaiveTypographyDepth.Depth3);
        NaiveDynamicInput dynamicInput = new NaiveDynamicInput()
            .SetPlaceholder(T("Enter tag or keyword..."))
            .SetRange(1, 6)
            .ShowSortButtons()
            .SetValues(initialEntries);
        dynamicInput.ValuesChanged += vals =>
            dynamicReadout.Text = F("Entries ({0}): {1}", vals.Count, string.Join(", ", vals));

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack();
        basicBody.Add(dynamicInput);
        basicBody.Add(dynamicReadout);
        page.Add(
            new NaiveCard(T("Basic Input Preset & Sort Buttons (Min=1, Max=6)")).Body(basicBody)
        );

        // 2. Key-Value Pair Preset.
        NaiveText pairReadout = new NaiveText(
            F("Pairs ({0}): {1}", 2, "HOST=localhost, PORT=8080")
        ).SetDepth(NaiveTypographyDepth.Depth3);
        NaiveDynamicInput pairInput = new NaiveDynamicInput(NaiveDynamicInputPreset.Pair)
            .SetPairPlaceholders(T("Env Key"), T("Env Value"))
            .SetRange(0, 6)
            .ShowSortButtons()
            .SetCreateButtonText(T("Add Variable"))
            .SetPairs([
                new NaiveDynamicInputPair("HOST", "localhost"),
                new NaiveDynamicInputPair("PORT", "8080"),
            ]);
        pairInput.PairsChanged += pairs =>
            pairReadout.Text = F(
                "Pairs ({0}): {1}",
                pairs.Count,
                string.Join(", ", pairs.Select(p => $"{p.Key}={p.Value}"))
            );

        StackPanel pairBody = GalleryHelpers.CreateVerticalStack();
        pairBody.Add(pairInput);
        pairBody.Add(pairReadout);
        page.Add(new NaiveCard(T("Key-Value Pair Preset (preset=\"pair\")")).Body(pairBody));

        // 3. Custom Typed Row Template.
        NaiveDynamicInput<CustomDynamicRow> customDyn = new NaiveDynamicInput<CustomDynamicRow>()
            .SetRange(1, 5)
            .ShowSortButtons()
            .SetOnCreate(idx => new CustomDynamicRow(true, idx + 1, F("Rule #{0}", idx + 1)))
            .SetRenderItem(ctx =>
            {
                CustomDynamicRow current = ctx.Value;
                CheckBox enabledBox = new()
                {
                    IsChecked = current.Enabled,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                NumericUpDown weightBox = new NumericUpDown
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = current.Weight,
                    Width = 96.0,
                    VerticalAlignment = VerticalAlignment.Center,
                }.NaiveSize(NaiveSize.Medium);
                TextBox nameBox = new TextBox
                {
                    Text = current.Name,
                    Placeholder = T("Rule name..."),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Center,
                }.NaiveSize(NaiveSize.Medium);

                enabledBox.CheckedChanged += ch =>
                {
                    current = current with { Enabled = ch == true };
                    ctx.UpdateValue(current);
                };
                weightBox.ValueChanged += v =>
                {
                    current = current with { Weight = (int)Math.Round(v) };
                    ctx.UpdateValue(current);
                };
                nameBox.TextChanged += t =>
                {
                    current = current with { Name = t ?? string.Empty };
                    ctx.UpdateValue(current);
                };

                DockPanel rowLayout = new() { LastChildFill = true };
                StackPanel leftFields = new()
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8.0,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0),
                };
                leftFields.Add(enabledBox);
                leftFields.Add(weightBox);
                DockPanel.SetDock(leftFields, Dock.Left);
                rowLayout.Add(leftFields);
                rowLayout.Add(nameBox);
                return rowLayout;
            })
            .SetItems([
                new CustomDynamicRow(true, 10, T("Primary Cluster")),
                new CustomDynamicRow(false, 20, T("Canary Pool")),
            ]);
        page.Add(
            new NaiveCard(T("Custom Typed Row Content (NaiveDynamicInput<TItem>)")).Body(customDyn)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveDynamicTags"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDynamicTags()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("DynamicTags (NaiveDynamicTags)"),
            T(
                "Mirrors n-dynamic-tags with inline tag creation, max limits, semantic types, custom colors, and custom trigger/AutoComplete input slots."
            )
        );

        // 1. Basic Add/Remove.
        string[] initialTags = [T("Teacher"), T("Programmer"), T("Designer")];
        NaiveText dynTagsReadout = new NaiveText(
            F("Tags ({0}): {1}", initialTags.Length, string.Join(", ", initialTags))
        ).SetDepth(NaiveTypographyDepth.Depth3);
        NaiveDynamicTags basicDynTags = new NaiveDynamicTags(initialTags).SetInputPlaceholder(
            T("New tag")
        );
        basicDynTags.TagsChanged += tags =>
            dynTagsReadout.Text = F("Tags ({0}): {1}", tags.Count, string.Join(", ", tags));

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack();
        basicBody.Add(basicDynTags);
        basicBody.Add(dynTagsReadout);
        page.Add(
            new NaiveCard(T("Basic (Click +, Type & Enter; Click × to Remove)")).Body(basicBody)
        );

        // 2. Semantic Type, Round & Max.
        NaiveDynamicTags roundMaxDynTags = new NaiveDynamicTags(["MewUI", "NaiveUI", "NativeAOT"])
            .SetType(NaiveStatus.Success)
            .Round()
            .SetMax(5)
            .SetInputPlaceholder(T("Add..."));
        page.Add(new NaiveCard(T("Semantic Type, Round & Max (Max = 5)")).Body(roundMaxDynTags));

        // 3. Sizes & Custom Color.
        StackPanel styleBody = GalleryHelpers.CreateVerticalStack();
        styleBody.Add(
            new NaiveDynamicTags([T("Small"), T("Compact"), "22px"])
                .SetType(NaiveStatus.Info)
                .SetSize(NaiveSize.Small)
        );
        styleBody.Add(
            new NaiveDynamicTags([T("Large"), "34px"])
                .SetType(NaiveStatus.Primary)
                .SetSize(NaiveSize.Large)
        );
        styleBody.Add(
            new NaiveDynamicTags([T("Custom"), T("Violet"), T("Theme")]).SetColor(
                background: Color.FromHex("#F3E8FF"),
                text: Color.FromHex("#722ED1"),
                border: Color.FromHex("#D3ADF7")
            )
        );
        page.Add(new NaiveCard(T("Sizes & Custom Colors")).Body(styleBody));

        // 4. Custom Trigger & AutoComplete Input Slot.
        string[] tagSuggestions =
        [
            "Aprillz.MewUI",
            "MewUI.NaiveUI",
            "CSharp",
            "Direct2D",
            "NativeAOT",
            "DarkMode",
            "VSync",
        ];
        NaiveDynamicTags autoCompleteDynTags = new NaiveDynamicTags(["Aprillz.MewUI", "Direct2D"])
            .SetType(NaiveStatus.Warning)
            .SetAllowDuplicates(false)
            .SetRenderTrigger(ctx =>
            {
                NaiveButton btn = new NaiveButton(T("Add Tag"))
                    .SetIcon(NaiveIconKind.Plus)
                    .Dashed()
                    .Size(NaiveSize.Small);
                btn.IsEnabled = !ctx.Disabled;
                btn.Click += ctx.Activate;
                return btn;
            })
            .SetRenderInput(ctx =>
            {
                NaiveAutoComplete ac = new NaiveAutoComplete(T("Pick tag..."))
                    .SetSize(NaiveSize.Small)
                    .SetOptionsProvider(query =>
                        tagSuggestions
                            .Where(s =>
                                string.IsNullOrWhiteSpace(query)
                                || s.Contains(query, StringComparison.OrdinalIgnoreCase)
                            )
                            .Select(s => new NaiveAutoCompleteOption(s, s))
                            .ToList()
                    );
                ac.Width = 148.0;
                ac.OptionSelected += opt => ctx.Submit(opt.Value);
                ac.InputBlurred += () =>
                {
                    if (!string.IsNullOrWhiteSpace(ac.Value))
                    {
                        ctx.Submit(ac.Value);
                    }
                    else
                    {
                        ctx.Deactivate();
                    }
                };
                return ac;
            });
        page.Add(
            new NaiveCard(T("Custom Trigger & AutoComplete Input Slot")).Body(autoCompleteDynTags)
        );

        // 5. Disabled.
        page.Add(
            new NaiveCard(T("Disabled")).Body(
                new NaiveDynamicTags([T("Read-Only"), T("Locked")]).Disabled()
            )
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveForm"/> and <see cref="NaiveFormItem"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for validation notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildForm(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Form (NaiveForm & NaiveFormItem)"),
            T(
                "Validates labeled form fields, displays required indicators and inline errors, and synchronizes validation border status across inputs."
            )
        );

        NaiveInput nameInput = new NaiveInput(T("Enter username (min 3 chars)")).Clearable();
        NaiveInput emailInput = new NaiveInput("name@example.com").Clearable();
        NaiveDatePicker dueDate = new() { Placeholder = T("Pick target date") };
        NaiveCascader regionCascader = new NaiveCascader().SetOptions(BuildRegionOptions());
        NaiveSlider budgetSlider = new NaiveSlider(15.0) { Width = 300.0 };

        NaiveForm form = new NaiveForm
        {
            LabelPlacement = NaiveFormLabelPlacement.Left,
            LabelWidth = 115.0,
        }
            .AddItem(
                new NaiveFormItem(T("Username"), nameInput, required: true, validator: () =>
                    string.IsNullOrWhiteSpace(nameInput.Value) || nameInput.Value.Trim().Length < 3
                        ? T("Username must be at least 3 characters.")
                        : null
                )
            )
            .AddItem(
                new NaiveFormItem(T("Email"), emailInput, required: true, validator: () =>
                    string.IsNullOrWhiteSpace(emailInput.Value) || !emailInput.Value.Contains('@')
                        ? T("Please enter a valid email address.")
                        : null
                )
            )
            .AddItem(
                new NaiveFormItem(T("Target Date"), dueDate, required: true, validator: () =>
                    !dueDate.SelectedDate.HasValue ? T("Please select a target date.") : null
                )
            )
            .AddItem(new NaiveFormItem(T("Region"), regionCascader, required: false))
            .AddItem(
                new NaiveFormItem(
                    T("Budget (>= 20)"),
                    budgetSlider,
                    required: true,
                    validator: () =>
                        budgetSlider.Value < 20.0 ? T("Budget slider must be at least 20.") : null
                )
            );

        WrapPanel formActions = GalleryHelpers.CreateWrapRow();
        NaiveButton submitBtn = new NaiveButton(T("Validate & Submit")).Type(
            NaiveButtonType.Primary
        );
        submitBtn.Click += () =>
        {
            if (form.Validate())
            {
                NaiveNotification.Create(
                    owner,
                    T("Form Submitted"),
                    F("Validated profile for {0} ({1}).", nameInput.Value, emailInput.Value),
                    NaiveStatus.Success
                );
            }
            else
            {
                NaiveMessage.Error(owner, T("Please fix the highlighted validation errors."));
            }
        };

        NaiveButton clearBtn = new NaiveButton(T("Clear Errors")).Secondary();
        clearBtn.Click += () => form.ClearValidation();

        NaiveButton layoutBtn = new NaiveButton(T("Toggle Top / Left Labels")).Dashed();
        layoutBtn.Click += () =>
        {
            form.LabelPlacement =
                form.LabelPlacement == NaiveFormLabelPlacement.Left
                    ? NaiveFormLabelPlacement.Top
                    : NaiveFormLabelPlacement.Left;
        };

        formActions.Add(submitBtn);
        formActions.Add(clearBtn);
        formActions.Add(layoutBtn);
        form.AddElement(formActions);

        page.Add(new NaiveCard(T("Interactive Form Validation & Label Placement")).Body(form));
        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTimePicker"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTimePicker()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("TimePicker (NaiveTimePicker)"),
            T(
                "Mirrors n-time-picker with stateless auto-scrolling Hour/Minute/Second/AM-PM columns, 12-hour mode, custom steps, and per-unit disabled callbacks."
            )
        );

        NaiveText timeReadout = new NaiveText(F("Selected Time: {0}", "12:30:00")).SetDepth(
            NaiveTypographyDepth.Depth3
        );

        // 1. 24-Hour & 12-Hour Pickers.
        NaiveTimePicker basicTime = new NaiveTimePicker().SetActions(
            NaiveTimePickerActions.Clear
                | NaiveTimePickerActions.Now
                | NaiveTimePickerActions.Confirm
        );
        basicTime.SelectedTime = new TimeOnly(12, 30, 0);
        basicTime.SelectedTimeChanged += t =>
            timeReadout.Text = F(
                "24-Hour Time: {0}",
                t.HasValue ? t.Value.ToString("HH:mm:ss") : T("(none)")
            );

        NaiveTimePicker twelveHourTime = new NaiveTimePicker()
            .SetUse12Hours()
            .SetPlaceholder(T("12-hour AM/PM"));
        twelveHourTime.SelectedTime = new TimeOnly(14, 15, 0);
        twelveHourTime.SelectedTimeChanged += t =>
            timeReadout.Text = F(
                "12-Hour Time: {0}",
                t.HasValue ? twelveHourTime.GetFormattedText() : T("(none)")
            );

        StackPanel primaryBody = GalleryHelpers.CreateVerticalStack();
        WrapPanel primaryRow = GalleryHelpers.CreateWrapRow();
        primaryRow.Add(basicTime);
        primaryRow.Add(twelveHourTime);
        primaryBody.Add(primaryRow);
        primaryBody.Add(timeReadout);
        page.Add(new NaiveCard(T("24-Hour & 12-Hour Modes")).Body(primaryBody));

        // 2. Format, Custom Steps & Business Hours Restriction.
        NaiveTimePicker hmOnlyTime = new NaiveTimePicker()
            .SetFormat("HH:mm")
            .SetPlaceholder(T("HH:mm (2 columns)"))
            .SetActions(NaiveTimePickerActions.Now);
        hmOnlyTime.SelectedTime = new TimeOnly(9, 45, 0);

        NaiveTimePicker steppedTime = new NaiveTimePicker()
            .SetSteps(hourStep: 1, minuteStep: 15, secondStep: 30)
            .SetPlaceholder(T("15m / 30s steps"));
        steppedTime.SelectedTime = new TimeOnly(10, 30, 0);

        NaiveTimePicker restrictedTime = new NaiveTimePicker()
            .SetPlaceholder(T("Business hours (09:00-18:00)"))
            .SetDisabledTime(
                isHourDisabled: h => h < 9 || h > 18,
                isMinuteDisabled: (m, h) => h == 18 && m > 0
            );
        restrictedTime.Width = 220.0;

        WrapPanel advRow = GalleryHelpers.CreateWrapRow();
        advRow.Add(hmOnlyTime);
        advRow.Add(steppedTime);
        advRow.Add(restrictedTime);
        page.Add(new NaiveCard(T("Format, Custom Steps & Disabled Time Ranges")).Body(advRow));

        // 3. Sizes, Statuses & Disabled.
        WrapPanel statesRow = GalleryHelpers.CreateWrapRow();
        NaiveTimePicker smallTime = new NaiveTimePicker()
            .SetSize(NaiveSize.Small)
            .SetPlaceholder(T("Small 28px"));
        smallTime.Width = 160.0;

        NaiveTimePicker warnTime = new NaiveTimePicker()
            .SetStatus(NaiveStatus.Warning)
            .SetPlaceholder(T("Warning status"));
        warnTime.Width = 160.0;

        NaiveTimePicker errTime = new NaiveTimePicker()
            .SetStatus(NaiveStatus.Error)
            .SetPlaceholder(T("Error status"));
        errTime.Width = 160.0;

        NaiveTimePicker disabledTime = new NaiveTimePicker().Disabled();
        disabledTime.SelectedTime = new TimeOnly(12, 30, 0);
        disabledTime.Width = 160.0;

        statesRow.Add(smallTime);
        statesRow.Add(warnTime);
        statesRow.Add(errTime);
        statesRow.Add(disabledTime);
        page.Add(new NaiveCard(T("Sizes, Statuses & Disabled")).Body(statesRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTransfer"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTransfer()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Transfer (NaiveTransfer)"),
            T(
                "Mirrors modern NaiveUI n-transfer with unified split panes, instant checkbox sync, target remove buttons, independent search filters, and custom item renderers."
            )
        );

        // 1. Basic & Filterable Transfer.
        NaiveText transferReadout = new NaiveText(F("Target Keys: [{0}]", "opt-2, opt-5")).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveTransfer transfer = new NaiveTransfer()
            .SetSourceFilterable()
            .SetTargetFilterable()
            .SetItems(
                [
                    new NaiveTransferItem("opt-1", "NaiveButton"),
                    new NaiveTransferItem("opt-2", "NaiveDataTable"),
                    new NaiveTransferItem("opt-3", "NaiveTree"),
                    new NaiveTransferItem("opt-4", "NaiveDrawer"),
                    new NaiveTransferItem("opt-5", "NaiveNotification"),
                    new NaiveTransferItem("opt-6", "NaiveTransfer"),
                    new NaiveTransferItem("opt-7", "NaiveDatePicker"),
                    new NaiveTransferItem("opt-8", "NaiveTimePicker"),
                    new NaiveTransferItem("opt-9", T("Disabled Option"), Disabled: true),
                ],
                initialTargetKeys: ["opt-2", "opt-5"]
            );
        transfer.TargetKeysChanged += keys =>
            transferReadout.Text = F("Target Keys: [{0}]", string.Join(", ", keys));

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack();
        basicBody.Add(transfer);
        basicBody.Add(transferReadout);
        page.Add(new NaiveCard(T("Basic & Filterable Transfer")).Body(basicBody));

        // 2. Custom Target Label.
        NaiveTransfer customLabelTransfer = new NaiveTransfer { Width = 520.0, Height = 260.0 }
            .SetTitles(T("Team"), T("Assignees"))
            .SetSourceFilterable()
            .SetRenderTargetLabel(item =>
            {
                string initials = item.Data as string ?? item.Label[..1];
                StackPanel row = new()
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8.0,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                row.Add(new NaiveAvatar(initials).Size(22.0).Round());
                row.Add(new NaiveText(item.Label) { VerticalAlignment = VerticalAlignment.Center });
                return row;
            })
            .SetItems(
                [
                    new NaiveTransferItem("u1", T("Ada Lovelace")) { Data = "AL" },
                    new NaiveTransferItem("u2", T("Grace Hopper")) { Data = "GH" },
                    new NaiveTransferItem("u3", T("Linus Torvalds")) { Data = "LT" },
                    new NaiveTransferItem("u4", T("Margaret Hamilton")) { Data = "MH" },
                    new NaiveTransferItem("u5", T("Ken Thompson"), Disabled: true) { Data = "KT" },
                ],
                initialTargetKeys: ["u1", "u2"]
            );
        page.Add(
            new NaiveCard(T("Custom Target Label (RenderTargetLabel)")).Body(customLabelTransfer)
        );

        // 3. Compact Small Size.
        NaiveTransfer smallTransfer = new NaiveTransfer { Width = 420.0, Height = 200.0 }
            .SetSize(NaiveSize.Small)
            .SetItems(
                [
                    new NaiveTransferItem("s1", T("Design Tokens")),
                    new NaiveTransferItem("s2", T("Dark Mode Palette")),
                    new NaiveTransferItem("s3", T("NativeAOT Trimming")),
                    new NaiveTransferItem("s4", T("VSync Animations")),
                ],
                initialTargetKeys: ["s1", "s3"]
            );
        page.Add(new NaiveCard(T("Small Size")).Body(smallTransfer));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTreeSelect"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTreeSelect(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("TreeSelect (NaiveTreeSelect)"),
            T(
                "Mirrors n-tree-select with hierarchical selection, tri-state cascading checkboxes, check strategies, path display, inline filtering, async OnLoad, and #header/#action slots."
            )
        );

        // 1. Basic single selection, ShowPath, ShowLine, and Clearable.
        NaiveText basicReadout = new NaiveText(
            F("Selected: {0} ({1})", T("Drive My Car"), "drive-my-car")
        ).SetDepth(NaiveTypographyDepth.Depth3);
        NaiveTreeSelect basicTree = new NaiveTreeSelect(T("Select a song or album"))
            .SetOptions(BuildSampleTreeSelectOptions())
            .ExpandAll()
            .Clearable()
            .SetValue("drive-my-car");
        basicTree.Width = 340.0;
        basicTree.ValueChanged += (key, opt) =>
            basicReadout.Text = opt is not null
                ? F("Selected: {0} ({1})", opt.Label, key)
                : T("Selected: (none)");

        NaiveSwitch showPathToggle = new(false);
        showPathToggle.CheckedChanged += on => basicTree.ShowPath = on;
        NaiveSwitch showLineToggle = new(false);
        showLineToggle.CheckedChanged += on => basicTree.ShowLine = on;

        StackPanel toggleRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        toggleRow.Add(new NaiveText(T("Show Path:")));
        toggleRow.Add(showPathToggle);
        toggleRow.Add(new NaiveText(T("Show Line:")));
        toggleRow.Add(showLineToggle);

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack();
        basicBody.Add(toggleRow);
        basicBody.Add(basicTree);
        basicBody.Add(basicReadout);
        page.Add(new NaiveCard(T("Basic, ShowPath, ShowLine & Clearable")).Body(basicBody));

        // 2. Multiple, Checkable, Cascade, CheckStrategy, and Responsive MaxTagCount.
        NaiveText multiReadout = new NaiveText(
            F("Effective Keys ({0}): [{1}]", T("All"), "drive-my-car, norwegian-wood")
        ).SetDepth(NaiveTypographyDepth.Depth3);

        NaiveTreeSelect checkableTree = new NaiveTreeSelect(T("Select multiple nodes"))
            .SetOptions(BuildSampleTreeSelectOptions())
            .Multiple()
            .Checkable()
            .Cascade()
            .ExpandAll()
            .Clearable()
            .SetValues(["drive-my-car", "norwegian-wood"]);
        checkableTree.Width = 420.0;

        void RefreshMultiReadout() =>
            multiReadout.Text = F(
                "Effective Keys ({0}): [{1}]",
                T(checkableTree.CheckStrategy.ToString()),
                string.Join(", ", checkableTree.Values)
            );

        checkableTree.ValuesChanged += (_, _) => RefreshMultiReadout();

        NaiveSwitch cascadeToggle = new(true);
        cascadeToggle.CheckedChanged += on =>
        {
            checkableTree.Cascade(on);
            RefreshMultiReadout();
        };

        NaiveButton strategyAll = new NaiveButton(T("All")).Size(NaiveSize.Tiny).Secondary();
        NaiveButton strategyParent = new NaiveButton(T("Parent")).Size(NaiveSize.Tiny).Secondary();
        NaiveButton strategyChild = new NaiveButton(T("Child")).Size(NaiveSize.Tiny).Secondary();
        strategyAll.Click += () =>
        {
            checkableTree.CheckStrategy = NaiveTreeSelectCheckStrategy.All;
            RefreshMultiReadout();
        };
        strategyParent.Click += () =>
        {
            checkableTree.CheckStrategy = NaiveTreeSelectCheckStrategy.Parent;
            RefreshMultiReadout();
        };
        strategyChild.Click += () =>
        {
            checkableTree.CheckStrategy = NaiveTreeSelectCheckStrategy.Child;
            RefreshMultiReadout();
        };

        StackPanel multiControls = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        multiControls.Add(new NaiveText(T("Cascade:")));
        multiControls.Add(cascadeToggle);
        multiControls.Add(new NaiveText(T("Strategy:")));
        multiControls.Add(
            new NaiveButtonGroup().Add(strategyAll).Add(strategyParent).Add(strategyChild)
        );

        NaiveTreeSelect responsiveTree = new NaiveTreeSelect(T("Responsive single-row tags"))
            .SetOptions(BuildSampleTreeSelectOptions())
            .Multiple()
            .Checkable()
            .ExpandAll()
            .ResponsiveMaxTagCount()
            .Clearable()
            .SetValues(["drive-my-car", "norwegian-wood", "nowhere-man", "michelle"]);
        responsiveTree.Width = 340.0;

        StackPanel multiBody = GalleryHelpers.CreateVerticalStack();
        multiBody.Add(multiControls);
        multiBody.Add(checkableTree);
        multiBody.Add(multiReadout);
        multiBody.Add(
            new NaiveText(T("Responsive MaxTagCount (single-row +N collapse):")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        multiBody.Add(responsiveTree);
        page.Add(new NaiveCard(T("Multiple, Checkable, Cascade & CheckStrategy")).Body(multiBody));

        // 3. Inline Filterable & Async Lazy Loading (OnLoad).
        NaiveTreeSelect filterableTree = new NaiveTreeSelect(T("Type to filter tree nodes..."))
            .SetOptions(BuildSampleTreeSelectOptions())
            .Filterable()
            .Clearable()
            .WithShowPath();
        filterableTree.Width = 340.0;

        NaiveTreeSelect asyncTree = new NaiveTreeSelect(T("Expand branches to lazy-load"))
            .SetOptions([
                new NaiveTreeSelectOption(
                    "region-cn",
                    T("China (Lazy)"),
                    isLeaf: false,
                    prefixIcon: NaiveIconKind.Info
                ),
                new NaiveTreeSelectOption(
                    "region-us",
                    T("United States (Lazy)"),
                    isLeaf: false,
                    prefixIcon: NaiveIconKind.Info
                ),
            ])
            .SetOnLoad(async node =>
            {
                await Task.Delay(500);
                if (node.Key == "region-cn")
                {
                    node.SetChildren([
                        new NaiveTreeSelectOption(
                            "cn-hz",
                            T("Hangzhou"),
                            prefixIcon: NaiveIconKind.File
                        ),
                        new NaiveTreeSelectOption(
                            "cn-sh",
                            T("Shanghai"),
                            prefixIcon: NaiveIconKind.File
                        ),
                        new NaiveTreeSelectOption(
                            "cn-sz",
                            T("Shenzhen"),
                            prefixIcon: NaiveIconKind.File
                        ),
                    ]);
                }
                else
                {
                    node.SetChildren([
                        new NaiveTreeSelectOption(
                            "us-sf",
                            T("San Francisco"),
                            prefixIcon: NaiveIconKind.File
                        ),
                        new NaiveTreeSelectOption(
                            "us-sea",
                            T("Seattle"),
                            prefixIcon: NaiveIconKind.File
                        ),
                    ]);
                }
            })
            .Clearable();
        asyncTree.Width = 340.0;

        WrapPanel filterAsyncRow = GalleryHelpers.CreateWrapRow();
        filterAsyncRow.Add(filterableTree);
        filterAsyncRow.Add(asyncTree);
        page.Add(new NaiveCard(T("Filterable & Async Lazy Loading (OnLoad)")).Body(filterAsyncRow));

        // 4. Override Node Click Behavior & Slots.
        NaiveTreeSelect leafOnlyTree = new NaiveTreeSelect(
            T("Click branches to expand, leaves to select")
        )
            .SetOptions(BuildSampleTreeSelectOptions())
            .WithShowLine()
            .Clearable()
            .SetOverrideNodeClickBehavior(opt =>
                opt.CanExpand
                    ? NaiveTreeSelectNodeClickAction.ToggleExpand
                    : NaiveTreeSelectNodeClickAction.ToggleSelect
            );
        leafOnlyTree.Width = 340.0;

        NaiveTreeSelect slottedTree = new NaiveTreeSelect(T("With #header & #action slots"))
            .SetOptions(BuildSampleTreeSelectOptions())
            .ExpandAll()
            .Multiple()
            .Checkable()
            .Cascade()
            .Clearable();
        slottedTree.Width = 340.0;

        NaiveButton expandAllBtn = new NaiveButton(T("Expand All"))
            .Size(NaiveSize.Tiny)
            .Secondary();
        expandAllBtn.Click += () => slottedTree.ExpandAllNodes();
        NaiveButton clearAllBtn = new NaiveButton(T("Clear"))
            .Size(NaiveSize.Tiny)
            .Type(NaiveButtonType.Warning)
            .Secondary();
        clearAllBtn.Click += () =>
        {
            slottedTree.Clear();
            NaiveMessage.Info(owner, T("Cleared TreeSelect selection"));
        };

        StackPanel actionFooter = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            Padding = new Thickness(10, 6, 10, 6),
        };
        actionFooter.Add(expandAllBtn);
        actionFooter.Add(clearAllBtn);

        slottedTree
            .SetHeader(
                new NaiveText(T("Catalog Tree"))
                {
                    Margin = new Thickness(10, 6, 10, 6),
                    FontWeight = FontWeight.SemiBold,
                }
            )
            .SetAction(actionFooter);

        WrapPanel behaviorRow = GalleryHelpers.CreateWrapRow();
        behaviorRow.Add(leafOnlyTree);
        behaviorRow.Add(slottedTree);
        page.Add(
            new NaiveCard(T("Override Node Click Behavior & #header / #action Slots")).Body(
                behaviorRow
            )
        );

        // 5. Sizes, Statuses, Disabled & InputGroup.
        WrapPanel sizeRow = GalleryHelpers.CreateWrapRow();
        foreach (NaiveSize sz in Enum.GetValues<NaiveSize>())
        {
            NaiveTreeSelect ts = new NaiveTreeSelect(F("{0} Size", T(sz.ToString())))
                .SetSize(sz)
                .SetOptions(BuildSampleTreeSelectOptions());
            ts.Width = 175.0;
            sizeRow.Add(ts);
        }

        WrapPanel statusRow = GalleryHelpers.CreateWrapRow();
        NaiveTreeSelect warnTree = new NaiveTreeSelect(T("Warning status"))
            .SetStatus(NaiveStatus.Warning)
            .SetOptions(BuildSampleTreeSelectOptions());
        warnTree.Width = 200.0;
        NaiveTreeSelect errTree = new NaiveTreeSelect(T("Error status"))
            .SetStatus(NaiveStatus.Error)
            .SetOptions(BuildSampleTreeSelectOptions());
        errTree.Width = 200.0;
        NaiveTreeSelect disabledTree = new NaiveTreeSelect(T("Disabled"))
            .SetOptions(BuildSampleTreeSelectOptions())
            .SetValue("drive-my-car")
            .Disabled();
        disabledTree.Width = 200.0;
        statusRow.Add(warnTree);
        statusRow.Add(errTree);
        statusRow.Add(disabledTree);

        NaiveTreeSelect groupTree = new NaiveTreeSelect(T("Select department"))
            .SetOptions(BuildSampleTreeSelectOptions())
            .ExpandAll();
        groupTree.Width = 240.0;
        NaiveInputGroup joinedGroup = new NaiveInputGroup()
            .Add(new NaiveInputGroupLabel(T("Dept")))
            .Add(groupTree)
            .Add(new NaiveButton(T("Apply")).Type(NaiveButtonType.Primary));

        StackPanel miscBody = GalleryHelpers.CreateVerticalStack();
        miscBody.Add(sizeRow);
        miscBody.Add(statusRow);
        miscBody.Add(
            new NaiveText(T("Joined inside NaiveInputGroup:")).SetDepth(NaiveTypographyDepth.Depth3)
        );
        miscBody.Add(joinedGroup);
        page.Add(new NaiveCard(T("Sizes, Statuses, Disabled & InputGroup")).Body(miscBody));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveUpload"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildUpload()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Upload (NaiveUpload)"),
            T(
                "File picker supporting Button and Dragger modes backed by native OS FileDialog via Aprillz.MewUI.Core."
            )
        );

        NaiveUpload buttonUpload = new() { ButtonText = T("Choose Files") };
        buttonUpload.AddFilePaths(["design-tokens.json", "naive-palette.json"]);
        page.Add(new NaiveCard(T("Button Mode & File List")).Body(buttonUpload));

        NaiveUpload draggerUpload = new NaiveUpload
        {
            DraggerTitle = T("Click to pick files for upload"),
            DraggerHint = T("Opens native OS FileDialog via Aprillz.MewUI.Core."),
        }.Dragger();
        page.Add(new NaiveCard(T("Dragger Area Mode")).Body(draggerUpload));

        return page;
    }

    /// <summary>
    /// Builds sample hierarchical region options for <see cref="NaiveCascader"/> and <see cref="NaiveForm"/> demos.
    /// </summary>
    /// <returns>
    /// Sample option hierarchy.
    /// </returns>
    private static IReadOnlyList<NaiveCascaderOption> BuildRegionOptions() =>
        [
            new NaiveCascaderOption(
                "cn",
                T("China"),
                [
                    new NaiveCascaderOption(
                        "zj",
                        T("Zhejiang"),
                        [
                            new NaiveCascaderOption("hz", T("Hangzhou")),
                            new NaiveCascaderOption("nb", T("Ningbo")),
                        ]
                    ),
                    new NaiveCascaderOption(
                        "sh",
                        T("Shanghai"),
                        [
                            new NaiveCascaderOption("pd", T("Pudong")),
                            new NaiveCascaderOption("xh", T("Xuhui")),
                        ]
                    ),
                ]
            ),
            new NaiveCascaderOption(
                "us",
                T("United States"),
                [
                    new NaiveCascaderOption(
                        "ca",
                        T("California"),
                        [
                            new NaiveCascaderOption("sf", T("San Francisco")),
                            new NaiveCascaderOption("sj", T("San Jose")),
                        ]
                    ),
                    new NaiveCascaderOption(
                        "wa",
                        T("Washington"),
                        [new NaiveCascaderOption("sea", T("Seattle"))]
                    ),
                ]
            ),
        ];

    /// <summary>
    /// Builds a hierarchical sample option tree used across <see cref="NaiveTreeSelect"/> demos.
    /// </summary>
    /// <returns>
    /// Root tree options.
    /// </returns>
    private static List<NaiveTreeSelectOption> BuildSampleTreeSelectOptions() =>
        [
            new NaiveTreeSelectOption(
                "rubber-soul",
                T("Rubber Soul"),
                [
                    new NaiveTreeSelectOption(
                        "side-a",
                        T("Side A"),
                        [
                            new NaiveTreeSelectOption(
                                "drive-my-car",
                                T("Drive My Car"),
                                prefixIcon: NaiveIconKind.Star
                            ),
                            new NaiveTreeSelectOption(
                                "norwegian-wood",
                                T("Norwegian Wood"),
                                prefixIcon: NaiveIconKind.Star
                            ),
                            new NaiveTreeSelectOption(
                                "nowhere-man",
                                T("Nowhere Man"),
                                prefixIcon: NaiveIconKind.Star
                            ),
                        ]
                    ),
                    new NaiveTreeSelectOption(
                        "side-b",
                        T("Side B"),
                        [
                            new NaiveTreeSelectOption("michelle", T("Michelle")),
                            new NaiveTreeSelectOption("in-my-life", T("In My Life")),
                            new NaiveTreeSelectOption(
                                "wait-disabled",
                                T("Wait (Disabled)"),
                                disabled: true
                            ),
                        ]
                    ),
                ]
            ),
            new NaiveTreeSelectOption(
                "revolver",
                T("Revolver"),
                [
                    new NaiveTreeSelectOption("taxman", T("Taxman")),
                    new NaiveTreeSelectOption("eleanor-rigby", T("Eleanor Rigby")),
                    new NaiveTreeSelectOption("yellow-submarine", T("Yellow Submarine")),
                ]
            ),
        ];

    /// <summary>
    /// Builds the dedicated <see cref="NaiveColorPicker"/> showcase page powered by MewUI's built-in <see cref="ColorPicker"/>.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildColorPicker(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Color Picker (NaiveColorPicker)"),
            T(
                "Mirrors n-color-picker using MewUI's native ColorPicker (Panel / Wheel / Both) with HEX/RGB/HSL/HSV input, alpha channel, preset swatches, preview, and Confirm/Clear actions."
            )
        );

        // 1. Basic & Preset Swatches
        StackPanel basicBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveText pickedLabel = new NaiveText(F("Selected: {0}", "#18A058")).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveColorPicker basicPicker = new NaiveColorPicker(Color.FromHex("#18A058"))
            .SetShowPreview(true)
            .SetSwatches(
                Color.FromHex("#18A058"),
                Color.FromHex("#2080F0"),
                Color.FromHex("#F0A020"),
                Color.FromHex("#D03050"),
                Color.FromHex("#722ED1"),
                Color.FromHex("#13C2C2"),
                Color.FromArgb(180, 24, 160, 88),
                Color.FromArgb(140, 32, 128, 240)
            );
        basicPicker.Width = 240.0;
        basicPicker.HorizontalAlignment = HorizontalAlignment.Left;
        basicPicker.ValueChanged += c =>
            pickedLabel.Text = c.HasValue
                ? F(
                    "Selected: {0}",
                    NaiveColorPicker.FormatColor(
                        c.Value,
                        basicPicker.ActiveMode,
                        basicPicker.ShowAlpha
                    )
                )
                : T("Selected: (cleared)");

        basicBody.Add(basicPicker);
        basicBody.Add(pickedLabel);
        page.Add(new NaiveCard(T("Basic, Swatches & Preview")).Body(basicBody));

        // 2. MewUI Native Picker Kinds (Panel, Wheel, Both)
        WrapPanel kindsRow = GalleryHelpers.CreateWrapRow(14.0);
        NaiveColorPicker panelPicker = new NaiveColorPicker(Color.FromHex("#2080F0"))
            .SetPickerKind(ColorPickerKind.Panel)
            .SetFormatLabel(c =>
                F(
                    "Panel · {0}",
                    c.HasValue ? NaiveColorPicker.FormatColor(c.Value, NaiveColorMode.Hex) : "-"
                )
            );
        panelPicker.Width = 200.0;

        NaiveColorPicker wheelPicker = new NaiveColorPicker(Color.FromHex("#722ED1"))
            .SetPickerKind(ColorPickerKind.Wheel)
            .SetFormatLabel(c =>
                F(
                    "Wheel · {0}",
                    c.HasValue ? NaiveColorPicker.FormatColor(c.Value, NaiveColorMode.Hex) : "-"
                )
            );
        wheelPicker.Width = 200.0;

        NaiveColorPicker bothPicker = new NaiveColorPicker(Color.FromHex("#EB2F96"))
            .SetPickerKind(ColorPickerKind.Both)
            .SetFormatLabel(c =>
                F(
                    "Both · {0}",
                    c.HasValue ? NaiveColorPicker.FormatColor(c.Value, NaiveColorMode.Hex) : "-"
                )
            );
        bothPicker.Width = 200.0;

        kindsRow.Add(panelPicker);
        kindsRow.Add(wheelPicker);
        kindsRow.Add(bothPicker);
        page.Add(new NaiveCard(T("MewUI Picker Kinds (Panel / Wheel / Both)")).Body(kindsRow));

        // 3. Actions (Confirm & Clear) + Alpha Disabled + Modes
        WrapPanel actionsRow = GalleryHelpers.CreateWrapRow(14.0);
        NaiveColorPicker confirmPicker = new NaiveColorPicker(Color.FromArgb(196, 24, 160, 88))
            .SetActions(NaiveColorPickerActions.ClearAndConfirm)
            .SetShowPreview(true);
        confirmPicker.Width = 220.0;
        confirmPicker.Confirmed += c =>
            NaiveMessage.Success(
                owner,
                c.HasValue
                    ? F(
                        "Confirmed: {0}",
                        NaiveColorPicker.FormatColor(c.Value, confirmPicker.ActiveMode, true)
                    )
                    : T("Cleared")
            );

        NaiveColorPicker opaquePicker = new NaiveColorPicker(Color.FromHex("#FA8C16"))
            .SetShowAlpha(false)
            .SetModes(NaiveColorMode.Hex, NaiveColorMode.Rgb);
        opaquePicker.Width = 200.0;

        actionsRow.Add(confirmPicker);
        actionsRow.Add(opaquePicker);
        page.Add(new NaiveCard(T("Confirm / Clear Actions & No-Alpha Mode")).Body(actionsRow));

        // 4. Sizes, Disabled & Validation Statuses
        WrapPanel sizeRow = GalleryHelpers.CreateWrapRow(12.0);
        NaiveColorPicker smallP = new NaiveColorPicker(Color.FromHex("#18A058")).SetSize(
            NaiveSize.Small
        );
        smallP.Width = 150.0;
        NaiveColorPicker medP = new NaiveColorPicker(Color.FromHex("#2080F0")).SetSize(
            NaiveSize.Medium
        );
        medP.Width = 160.0;
        NaiveColorPicker largeP = new NaiveColorPicker(Color.FromHex("#722ED1")).SetSize(
            NaiveSize.Large
        );
        largeP.Width = 170.0;
        NaiveColorPicker errP = new NaiveColorPicker(Color.FromHex("#D03050")).SetStatus(
            NaiveStatus.Error
        );
        errP.Width = 160.0;
        NaiveColorPicker disabledP = new NaiveColorPicker(Color.FromHex("#8C8C8C"))
        {
            IsEnabled = false,
        };
        disabledP.Width = 150.0;

        sizeRow.Add(smallP);
        sizeRow.Add(medP);
        sizeRow.Add(largeP);
        sizeRow.Add(errP);
        sizeRow.Add(disabledP);
        page.Add(new NaiveCard(T("Sizes, Validation Status & Disabled")).Body(sizeRow));

        return page;
    }
}
