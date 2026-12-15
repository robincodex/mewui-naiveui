using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using static MewUI.NaiveUI.Gallery.Localization.GalleryI18n;

namespace MewUI.NaiveUI.Gallery.Pages;

/// <summary>
/// Builds individual Gallery showcase pages for core Data Entry components
/// (AutoComplete, Input, InputNumber, Rate, Select, Slider, Switch, and Built-in MewUI Skins).
/// </summary>
internal static class DataEntryBasicPages
{
    /// <summary>
    /// Builds the dedicated <see cref="NaiveAutoComplete"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildAutoComplete()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("AutoComplete (NaiveAutoComplete)"),
            T(
                "Mirrors n-auto-complete with dynamic providers, grouped suggestions, custom option rendering, get-show predicates, clearable, loading, and validation statuses."
            )
        );

        // 1. Dynamic email suggestions.
        NaiveAutoComplete emailAc = new NaiveAutoComplete(T("Type your email (e.g. alice)..."))
            .Clearable()
            .SetPrefix(new NaiveIcon(NaiveIconKind.Search, 15.0))
            .SetOptionsProvider(input =>
            {
                string prefix = input.Split('@')[0];
                if (string.IsNullOrWhiteSpace(prefix))
                {
                    return
                    [
                        new NaiveAutoCompleteOption("alice@gmail.com", "alice@gmail.com"),
                        new NaiveAutoCompleteOption("bob@163.com", "bob@163.com"),
                        new NaiveAutoCompleteOption("team@naiveui.com", "team@naiveui.com"),
                    ];
                }

                string[] domains = ["@gmail.com", "@163.com", "@qq.com", "@outlook.com"];
                return domains
                    .Select(d =>
                    {
                        string full = prefix + d;
                        return new NaiveAutoCompleteOption(full, full);
                    })
                    .ToList();
            });
        emailAc.Width = 360.0;
        page.Add(new NaiveCard(T("Dynamic Email Suggestions")).Body(emailAc));

        // 2. Grouped & Custom Option Render.
        NaiveAutoComplete groupedAc = new NaiveAutoComplete(T("Grouped & Custom Option Render..."))
            .Clearable()
            .WithBlurAfterSelect()
            .SetGroupedOptions([
                new NaiveAutoCompleteGroupOption(
                    T("Desktop & UI"),
                    [
                        new NaiveAutoCompleteOption(
                            "Aprillz.MewUI",
                            "Aprillz.MewUI",
                            Tag: T("Core")
                        ),
                        new NaiveAutoCompleteOption(
                            "MewUI.NaiveUI",
                            "MewUI.NaiveUI",
                            Tag: T("Theme")
                        ),
                        new NaiveAutoCompleteOption(
                            T("Legacy WinForms (Disabled)"),
                            "WinForms",
                            Disabled: true,
                            Tag: T("Old")
                        ),
                    ]
                ),
                new NaiveAutoCompleteGroupOption(
                    T("Runtimes"),
                    [
                        new NaiveAutoCompleteOption(
                            ".NET 10 NativeAOT",
                            ".NET 10 NativeAOT",
                            Tag: "AOT"
                        ),
                        new NaiveAutoCompleteOption(".NET 8 LTS", ".NET 8 LTS", Tag: "LTS"),
                    ]
                ),
            ])
            .SetRenderOption(
                (opt, _) =>
                {
                    DockPanel row = new() { LastChildFill = true };
                    if (opt.Tag is string badge)
                    {
                        NaiveTag tag = new NaiveTag(
                            badge,
                            opt.Disabled ? NaiveStatus.Default : NaiveStatus.Primary
                        )
                            .SetSize(NaiveSize.Tiny)
                            .Round();
                        DockPanel.SetDock(tag, Dock.Right);
                        row.Add(tag);
                    }

                    row.Add(
                        new TextBlock
                        {
                            Text = opt.Label,
                            VerticalAlignment = VerticalAlignment.Center,
                            Foreground = opt.Disabled
                                ? NaiveTheme.CurrentPalette.TextDisabled
                                : NaiveTheme.CurrentPalette.Text2,
                        }
                    );
                    return row;
                }
            );
        groupedAc.Width = 360.0;
        page.Add(new NaiveCard(T("Grouped Options & Custom Option Renderer")).Body(groupedAc));

        // 3. Conditional GetShow.
        NaiveAutoComplete getShowAc = new NaiveAutoComplete(
            T("Shows suggestions only after typing '@'")
        )
            .SetGetShow(v => v.Contains('@'))
            .SetOptionsProvider(v =>
            {
                string prefix = v.Split('@')[0];
                return
                [
                    new NaiveAutoCompleteOption($"{prefix}@gmail.com", $"{prefix}@gmail.com"),
                    new NaiveAutoCompleteOption($"{prefix}@mewui.dev", $"{prefix}@mewui.dev"),
                ];
            });
        getShowAc.Width = 360.0;
        page.Add(new NaiveCard(T("Conditional Trigger (GetShow)")).Body(getShowAc));

        // 4. Sizes, Round, Loading, Statuses, and Disabled.
        WrapPanel variantsRow = GalleryHelpers.CreateWrapRow();
        NaiveAutoComplete smallAc = new NaiveAutoComplete(T("Small 28px"))
            .SetSize(NaiveSize.Small)
            .SetOptions([T("Apple"), T("Apricot"), T("Avocado")]);
        smallAc.Width = 175.0;

        NaiveAutoComplete roundLoadAc = new NaiveAutoComplete(T("Loading + Round"))
            .Round()
            .Loading()
            .SetOptions([T("Searching...")]);
        roundLoadAc.Width = 175.0;

        NaiveAutoComplete warnAc = new NaiveAutoComplete(T("Warning status"))
            .SetStatus(NaiveStatus.Warning)
            .SetOptions([T("Check value")]);
        warnAc.Width = 175.0;

        NaiveAutoComplete errAc = new NaiveAutoComplete(T("Error status"))
            .SetStatus(NaiveStatus.Error)
            .SetOptions([T("Fix error")]);
        errAc.Width = 175.0;

        NaiveAutoComplete disabledAc = new NaiveAutoComplete(T("Disabled"))
            .SetValue(T("Disabled autocomplete"))
            .Disabled();
        disabledAc.Width = 175.0;

        variantsRow.Add(smallAc);
        variantsRow.Add(roundLoadAc);
        variantsRow.Add(warnAc);
        variantsRow.Add(errAc);
        variantsRow.Add(disabledAc);
        page.Add(new NaiveCard(T("Sizes, Loading, Statuses & Disabled")).Body(variantsRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveInput"/> and <see cref="NaiveInputGroup"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildInput()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Input (NaiveInput & NaiveInputGroup)"),
            T(
                "Mirrors n-input with prefix/suffix slots, password reveal modes, live counters, allow-input filtering, pair inputs, textarea, and joined input groups."
            )
        );

        // 1. Basic, Prefix, Suffix & Clearable.
        StackPanel basicStack = GalleryHelpers.CreateVerticalStack(10.0);
        basicStack.Add(
            new NaiveInput(T("Search keywords..."))
                .Clearable()
                .SetPrefix(NaiveIconKind.Search)
                .SetValue("MewUI.NaiveUI")
        );
        basicStack.Add(
            new NaiveInput(T("Amount"))
                .Clearable()
                .SetPrefix("$")
                .SetSuffix("USD")
                .SetValue("128.00")
        );
        basicStack.Add(
            new NaiveInput(T("Loading state...")).Loading().SetValue(T("Checking availability"))
        );
        page.Add(new NaiveCard(T("Basic, Prefix/Suffix, Clearable & Loading")).Body(basicStack));

        // 2. Password Reveal Modes.
        StackPanel pwdStack = GalleryHelpers.CreateVerticalStack(10.0);
        pwdStack.Add(
            new NaiveInput(T("Password (click eye to toggle)"))
                .AsPassword(NaivePasswordRevealMode.Click)
                .Clearable()
                .SetValue("NaiveUI-2026")
        );
        pwdStack.Add(
            new NaiveInput(T("Password (hold eye to reveal)"))
                .AsPassword(NaivePasswordRevealMode.MouseDown)
                .SetValue("HoldToPeek!")
        );
        page.Add(new NaiveCard(T("Password Modes (Click & Hold Reveal)")).Body(pwdStack));

        // 3. MaxLength Counter, AllowInput, Pair & Textarea.
        StackPanel specialStack = GalleryHelpers.CreateVerticalStack(10.0);
        specialStack.Add(
            new NaiveInput(T("Max 30 characters with live counter"))
                .Clearable()
                .SetMaxLength(30)
                .ShowCounter()
                .SetValue(T("NativeAOT ready"))
        );
        specialStack.Add(
            new NaiveInput(T("Digits only (allow-input)"))
                .SetAllowInput(s => s.All(char.IsDigit))
                .SetValue("20261213")
        );
        specialStack.Add(new NaiveInput().AsPair("→", T("Start host"), T("End host")).Clearable());
        specialStack.Add(
            new NaiveInput(T("Write a multi-line note..."))
                .AsTextarea(rows: 3)
                .SetMaxLength(120)
                .ShowCounter()
                .SetValue(T("NaiveInput supports multi-line textareas with live character count."))
        );
        page.Add(new NaiveCard(T("Counter, AllowInput, Pair & Textarea")).Body(specialStack));

        // 4. Sizes, Round, Validation Status & Disabled.
        StackPanel stateStack = GalleryHelpers.CreateVerticalStack(12.0);
        WrapPanel sizesRow = GalleryHelpers.CreateWrapRow();
        sizesRow.Add(
            new NaiveInput(T("Small (28px)")) { Width = 180.0 }
                .SetSize(NaiveSize.Small)
                .Round()
        );
        sizesRow.Add(
            new NaiveInput(T("Medium (34px)")) { Width = 180.0 }
                .SetSize(NaiveSize.Medium)
                .Round()
        );
        sizesRow.Add(
            new NaiveInput(T("Large (40px)")) { Width = 180.0 }
                .SetSize(NaiveSize.Large)
                .Round()
        );

        WrapPanel statusesRow = GalleryHelpers.CreateWrapRow();
        statusesRow.Add(
            new NaiveInput(T("Warning status")) { Width = 180.0 }.SetStatus(NaiveStatus.Warning)
        );
        statusesRow.Add(
            new NaiveInput(T("Error status")) { Width = 180.0 }.SetStatus(NaiveStatus.Error)
        );
        statusesRow.Add(
            new NaiveInput { Width = 180.0 }
                .SetValue(T("Disabled"))
                .Disabled()
        );

        stateStack.Add(sizesRow);
        stateStack.Add(statusesRow);
        page.Add(new NaiveCard(T("Sizes, Round, Status & Disabled")).Body(stateStack));

        // 5. NaiveInputGroup & NaiveInputGroupLabel.
        WrapPanel groupRow = GalleryHelpers.CreateWrapRow(14.0);
        groupRow.Add(
            new NaiveInputGroup()
                .Add(new NaiveInputGroupLabel("https://"))
                .Add(new NaiveInput("naiveui") { Width = 180.0 }.SetValue("www.naiveui"))
                .Add(new NaiveInputGroupLabel(".com"))
        );
        groupRow.Add(
            new NaiveInputGroup()
                .Add(new NaiveInput(T("Search docs...")) { Width = 220.0 }.Clearable())
                .Add(new NaiveButton(T("Search")).Type(NaiveButtonType.Primary))
        );
        page.Add(new NaiveCard(T("NaiveInputGroup & NaiveInputGroupLabel")).Body(groupRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveInputNumber"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildInputNumber()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("InputNumber (NaiveInputNumber)"),
            T(
                "Mirrors n-input-number with nullable decimals, min/max bounds, precision, right/both stepper placements, custom format/parse, and validators."
            )
        );

        // 1. Basic, Step, Precision & Button Placements.
        WrapPanel row1 = GalleryHelpers.CreateWrapRow(12.0);
        row1.Add(new NaiveInputNumber(42).SetRange(0, 100).SetStep(1).Clearable());
        row1.Add(
            new NaiveInputNumber(12.50m)
                .SetRange(0, 100)
                .SetStep(0.25m)
                .SetPrecision(2)
                .SetButtonPlacement(NaiveInputNumberButtonPlacement.Both)
        );
        row1.Add(new NaiveInputNumber(100).ShowButtons(false).SetSuffix("kg").Clearable());
        page.Add(new NaiveCard(T("Basic, Button Placement & Suffix")).Body(row1));

        // 2. Custom Format/Parse & Validator.
        NaiveText readout = new NaiveText(F("Price: $ {0:N2}", 1250.50m)).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveInputNumber currencyNum = new NaiveInputNumber(1250.50m) { Width = 220.0 }
            .SetRange(0, 1000000)
            .SetStep(50)
            .SetPrecision(2)
            .SetPrefix("$")
            .SetFormatAndParse(
                v =>
                    v.HasValue
                        ? v.Value.ToString("N2", CultureInfo.InvariantCulture)
                        : string.Empty,
                raw =>
                {
                    string cleaned = raw.Replace(",", "").Replace("$", "").Trim();
                    return decimal.TryParse(
                        cleaned,
                        NumberStyles.Number,
                        CultureInfo.InvariantCulture,
                        out decimal d
                    )
                        ? d
                        : null;
                }
            );
        currencyNum.ValueChanged += v =>
            readout.Text = v.HasValue ? F("Price: $ {0:N2}", v.Value) : T("Price: (empty)");

        WrapPanel row2 = GalleryHelpers.CreateWrapRow(12.0);
        row2.Add(currencyNum);
        row2.Add(
            new NaiveInputNumber(4).SetStep(2).SetValidator(v => v % 2 == 0).SetSuffix(T("even"))
        );

        StackPanel formatBody = GalleryHelpers.CreateVerticalStack();
        formatBody.Add(row2);
        formatBody.Add(readout);
        page.Add(new NaiveCard(T("Custom Format/Parse & Even-Number Validator")).Body(formatBody));

        // 3. Sizes, Validation Statuses & Disabled.
        WrapPanel row3 = GalleryHelpers.CreateWrapRow(12.0);
        row3.Add(new NaiveInputNumber(10).SetSize(NaiveSize.Small).SetStatus(NaiveStatus.Warning));
        row3.Add(new NaiveInputNumber(50).SetSize(NaiveSize.Medium));
        row3.Add(new NaiveInputNumber(99).SetSize(NaiveSize.Large).SetStatus(NaiveStatus.Error));
        row3.Add(new NaiveInputNumber(7).Disabled());
        page.Add(new NaiveCard(T("Sizes, Statuses & Disabled")).Body(row3));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveRate"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildRate()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Rate (NaiveRate)"),
            T(
                "Star rating input supporting whole and half-star precision, hover preview, click-to-clear, custom colors, and read-only display."
            )
        );

        page.Add(
            new NaiveCard(T("Basic 5-Star Rating (Click Active Star to Clear)")).Body(
                new NaiveRate(4, 5)
            )
        );

        NaiveText rateReadout = new NaiveText(F("Half-Star Rating: {0:0.#} / 5", 3.5)).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveRate halfRate = new NaiveRate(3.5, 5).Half();
        halfRate.ValueChanged += v => rateReadout.Text = F("Half-Star Rating: {0:0.#} / 5", v);

        StackPanel halfBody = GalleryHelpers.CreateVerticalStack();
        halfBody.Add(halfRate);
        halfBody.Add(rateReadout);
        page.Add(new NaiveCard(T("Half-Star Precision")).Body(halfBody));

        WrapPanel customRow = GalleryHelpers.CreateWrapRow(24.0);
        customRow.Add(new NaiveRate(4.5, 5).Half().SetColor(Color.FromHex("#18A058")).ReadOnly());
        customRow.Add(new NaiveRate(3, 5).SetColor(Color.FromHex("#D03050")));
        page.Add(new NaiveCard(T("Custom Accent Color & Read-Only")).Body(customRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveSelect"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSelect()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Select (NaiveSelect)"),
            T(
                "Mirrors n-select with single & multiple tag modes, grouped options, responsive +N overflow, client/remote filtering, dynamic tags, and custom slots."
            )
        );

        // 1. Basic & Grouped Single Selection.
        NaiveText selectReadout = new NaiveText(
            T("Select an option above to inspect selected value.")
        ).SetDepth(NaiveTypographyDepth.Depth3);

        NaiveSelect basicSelect = new NaiveSelect(T("Select a song..."))
            .Clearable()
            .SetOptions([
                new NaiveSelectOption(T("Drive My Car"), "song0"),
                new NaiveSelectOption(T("Norwegian Wood"), "song1"),
                new NaiveSelectOption(T("You Won't See Me (Disabled)"), "song2", Disabled: true),
                new NaiveSelectOption(T("Nowhere Man"), "song3"),
                new NaiveSelectOption(T("Michelle"), "song4"),
                new NaiveSelectOption(T("In My Life"), "song5"),
                new NaiveSelectOption(T("Run For Your Life"), "song6"),
            ]);
        basicSelect.Width = 240.0;
        basicSelect.ValueChanged += (val, opt) =>
            selectReadout.Text = opt is not null
                ? F("Selected: {0} ({1})", opt.Label, val)
                : T("Selected: (none)");

        NaiveSelect groupedSelect = new NaiveSelect(T("Grouped Options..."))
            .Clearable()
            .SetGroupedOptions([
                new NaiveSelectGroupOption(
                    T("Frontend"),
                    [
                        new NaiveSelectOption("Aprillz.MewUI", "mewui"),
                        new NaiveSelectOption("MewUI.NaiveUI", "naiveui"),
                    ]
                ),
                new NaiveSelectGroupOption(
                    T("Runtimes"),
                    [
                        new NaiveSelectOption(".NET 10", "net10"),
                        new NaiveSelectOption(".NET 8 LTS", "net8"),
                        new NaiveSelectOption(
                            T(".NET Framework (Disabled)"),
                            "netfx",
                            Disabled: true
                        ),
                    ]
                ),
            ])
            .SetValue("naiveui");
        groupedSelect.Width = 240.0;

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack();
        WrapPanel basicRow = GalleryHelpers.CreateWrapRow(12.0);
        basicRow.Add(basicSelect);
        basicRow.Add(groupedSelect);
        basicBody.Add(basicRow);
        basicBody.Add(selectReadout);
        page.Add(new NaiveCard(T("Basic & Grouped Options")).Body(basicBody));

        // 2. Multiple, MaxTagCount & Responsive Tags.
        WrapPanel multiRow = GalleryHelpers.CreateWrapRow(12.0);
        NaiveSelect multiSelect = new NaiveSelect(T("Multiple tags..."))
            .Multiple()
            .Clearable()
            .SetOptions(["Vue 3", "React", "Solid", "MewUI", "Direct2D", "NativeAOT"])
            .SetValues(["MewUI", "Direct2D"]);
        multiSelect.Width = 250.0;

        NaiveSelect maxTagSelect = new NaiveSelect(T("MaxTagCount = 2..."))
            .Multiple()
            .Clearable()
            .SetMaxTagCount(2)
            .SetOptions([T("Alpha"), T("Beta"), T("Gamma"), T("Delta"), T("Epsilon")])
            .SetValues([T("Alpha"), T("Beta"), T("Gamma"), T("Delta")]);
        maxTagSelect.Width = 230.0;

        NaiveSelect responsiveSelect = new NaiveSelect(T("Responsive tags..."))
            .Multiple()
            .ResponsiveMaxTagCount()
            .Clearable()
            .SetOptions([
                T("Design System"),
                T("NaiveUI Theme"),
                T("Dark Mode"),
                T("Typography"),
                T("Vector Icons"),
            ])
            .SetValues([T("Design System"), T("NaiveUI Theme"), T("Dark Mode"), T("Typography")]);
        responsiveSelect.Width = 240.0;

        multiRow.Add(multiSelect);
        multiRow.Add(maxTagSelect);
        multiRow.Add(responsiveSelect);
        page.Add(new NaiveCard(T("Multiple Selection, MaxTagCount & Responsive")).Body(multiRow));

        // 3. Filterable, Dynamic Tag Creation & Remote Search.
        WrapPanel filterRow = GalleryHelpers.CreateWrapRow(12.0);
        NaiveSelect filterTagSelect = new NaiveSelect(T("Filterable + Create Tag..."))
            .Multiple()
            .Filterable()
            .Tag()
            .Clearable()
            .SetOptions(["C#", "F#", "NativeAOT", "Direct2D"])
            .SetValues(["C#"]);
        filterTagSelect.Width = 260.0;

        NaiveSelectOption[] remoteCatalog =
        [
            new(T("Alabama"), "al"),
            new(T("Alaska"), "ak"),
            new(T("Arizona"), "az"),
            new(T("California"), "ca"),
            new(T("Colorado"), "co"),
            new(T("Delaware"), "de"),
            new(T("Florida"), "fl"),
        ];
        NaiveSelect remoteSelect = new NaiveSelect(T("Remote search (type state)..."))
            .Filterable()
            .Remote()
            .Clearable()
            .SetOptions(remoteCatalog);
        remoteSelect.Width = 240.0;
        remoteSelect.Search += query =>
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                remoteSelect.SetOptions(remoteCatalog);
                return;
            }

            remoteSelect.SetOptions(
                remoteCatalog.Where(o =>
                    o.Label.Contains(query, StringComparison.OrdinalIgnoreCase)
                )
            );
        };

        filterRow.Add(filterTagSelect);
        filterRow.Add(remoteSelect);
        page.Add(new NaiveCard(T("Filterable, Dynamic Tags & Remote Search")).Body(filterRow));

        // 4. Custom RenderOption, RenderTag, #header & #action Slots.
        NaiveButton slotSelectAllBtn = new NaiveButton(T("Select All"))
            .Size(NaiveSize.Tiny)
            .Secondary();
        NaiveButton slotClearBtn = new NaiveButton(T("Clear")).Size(NaiveSize.Tiny).Quaternary();
        StackPanel slotActionRow = new() { Orientation = Orientation.Horizontal, Spacing = 8.0 };
        slotActionRow.Add(slotSelectAllBtn);
        slotActionRow.Add(slotClearBtn);

        NaiveSelect customSlotSelect = new NaiveSelect(
            T("Custom RenderOption, RenderTag, #header & #action...")
        )
            .Multiple()
            .Clearable()
            .SetOptions([
                new NaiveSelectOption(T("Core"), "core", Tag: T("Stable")),
                new NaiveSelectOption(T("Theme"), "theme", Tag: T("Light/Dark")),
                new NaiveSelectOption(T("Overlay"), "overlay", Tag: "VSync"),
                new NaiveSelectOption("AOT", "aot", Tag: "net10.0"),
            ])
            .SetValues(["core", "theme"])
            .SetHeader(
                new NaiveText(T("Quick Select Packages")).SetDepth(NaiveTypographyDepth.Depth3)
            )
            .SetAction(slotActionRow)
            .SetRenderOption(
                (opt, selected) =>
                {
                    DockPanel row = new() { LastChildFill = true };
                    if (opt.Tag is string badge)
                    {
                        NaiveTag badgeTag = new NaiveTag(
                            badge,
                            selected ? NaiveStatus.Success : NaiveStatus.Default
                        )
                            .SetSize(NaiveSize.Tiny)
                            .Round();
                        DockPanel.SetDock(badgeTag, Dock.Right);
                        row.Add(badgeTag);
                    }

                    row.Add(
                        new TextBlock
                        {
                            Text = opt.Label,
                            VerticalAlignment = VerticalAlignment.Center,
                            Foreground = selected
                                ? NaiveTheme.CurrentPalette.Primary
                                : NaiveTheme.CurrentPalette.Text2,
                        }
                    );
                    return row;
                }
            )
            .SetRenderTag(
                (opt, handleClose) =>
                {
                    NaiveTag tag = new NaiveTag(opt.Label, NaiveStatus.Info)
                        .SetSize(NaiveSize.Small)
                        .Closable();
                    tag.Closed += handleClose;
                    return tag;
                }
            );
        customSlotSelect.Width = 420.0;
        slotSelectAllBtn.Click += () =>
            customSlotSelect.SetValues(["core", "theme", "overlay", "aot"]);
        slotClearBtn.Click += customSlotSelect.Clear;
        page.Add(
            new NaiveCard(T("Custom Option/Tag Renderers & #header / #action Slots")).Body(
                customSlotSelect
            )
        );

        // 5. Sizes, Statuses, Loading, Disabled & InputGroup.
        StackPanel statesBody = GalleryHelpers.CreateVerticalStack();
        WrapPanel statesRow = GalleryHelpers.CreateWrapRow();

        NaiveSelect smallSelect = new NaiveSelect(T("Small 28px"))
            .SetSize(NaiveSize.Small)
            .SetShowCheckmark(false)
            .SetOptions([T("One"), T("Two"), T("Three")])
            .SetValue(T("One"));
        smallSelect.Width = 140.0;

        NaiveSelect warnSelect = new NaiveSelect(T("Warning"))
            .SetStatus(NaiveStatus.Warning)
            .SetOptions([T("Warning Option")]);
        warnSelect.Width = 140.0;

        NaiveSelect errSelect = new NaiveSelect(T("Error"))
            .SetStatus(NaiveStatus.Error)
            .SetOptions([T("Error Option")]);
        errSelect.Width = 140.0;

        NaiveSelect loadingSelect = new NaiveSelect(T("Loading...")).Loading();
        loadingSelect.Width = 140.0;

        NaiveSelect disabledSelect = new NaiveSelect(T("Disabled"))
            .SetOptions([T("Locked")])
            .SetValue(T("Locked"))
            .Disabled();
        disabledSelect.Width = 140.0;

        statesRow.Add(smallSelect);
        statesRow.Add(warnSelect);
        statesRow.Add(errSelect);
        statesRow.Add(loadingSelect);
        statesRow.Add(disabledSelect);

        NaiveSelect protocolSelect = new NaiveSelect()
            .SetOptions(["https://", "http://"])
            .SetValue("https://");
        protocolSelect.Width = 104.0;
        NaiveInput domainGroupInput = new("www.naiveui") { Width = 170.0 };
        NaiveInputGroup urlSelectGroup = new NaiveInputGroup()
            .Add(protocolSelect)
            .Add(domainGroupInput)
            .Add(new NaiveInputGroupLabel(".com"));

        statesBody.Add(statesRow);
        statesBody.Add(urlSelectGroup);
        page.Add(
            new NaiveCard(T("Sizes, Statuses, Loading, Disabled & InputGroup")).Body(statesBody)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveSlider"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast feedback on drag events.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSlider(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Slider (NaiveSlider)"),
            T(
                "Mirrors n-slider with single/range modes, smooth handle crossing, marks & step=\"mark\", scroll-aware tooltips, reverse & vertical orientations, and custom thumbs."
            )
        );

        // 1. Basic single-thumb slider synchronized with NaiveInputNumber + disabled preview.
        NaiveText basicReadout = new NaiveText(F("Value: {0:0.##}", 30.0)).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveSlider basicSlider = new NaiveSlider(30.0).SetStep(1.0);
        NaiveInputNumber syncedNumber = new NaiveInputNumber(30m)
            .SetRange(0m, 100m)
            .SetSize(NaiveSize.Small);
        syncedNumber.Width = 110.0;

        bool syncingBasic = false;
        basicSlider.ValueChanged += v =>
        {
            basicReadout.Text = F("Value: {0:0.##}", v);
            if (!syncingBasic)
            {
                syncingBasic = true;
                syncedNumber.Value = (decimal)v;
                syncingBasic = false;
            }
        };
        syncedNumber.ValueChanged += v =>
        {
            if (!syncingBasic && v.HasValue)
            {
                syncingBasic = true;
                basicSlider.Value = (double)v.Value;
                syncingBasic = false;
            }
        };

        StackPanel basicPair = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        basicSlider.Width = 360.0;
        basicPair.Add(basicSlider);
        basicPair.Add(syncedNumber);

        NaiveSlider disabledSlider = new NaiveSlider(42.0).Disabled();
        disabledSlider.Width = 360.0;

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack();
        basicBody.Add(basicPair);
        basicBody.Add(basicReadout);
        basicBody.Add(new NaiveText(T("Disabled:")).SetDepth(NaiveTypographyDepth.Depth3));
        basicBody.Add(disabledSlider);
        page.Add(new NaiveCard(T("Basic & InputNumber Sync")).Body(basicBody));

        // 2. Dual-thumb range selection.
        NaiveText rangeReadout = new NaiveText(
            F(
                "Range: [{0:0.##}, {1:0.##}]  |  Step 5 Range: [{2:0.##}, {3:0.##}]",
                20.0,
                70.0,
                15.0,
                85.0
            )
        ).SetDepth(NaiveTypographyDepth.Depth3);
        NaiveSlider rangeSlider = new((20.0, 70.0));
        rangeSlider.Width = 420.0;
        NaiveSlider steppedRangeSlider = new NaiveSlider((15.0, 85.0)).SetStep(5.0);
        steppedRangeSlider.Width = 420.0;

        void UpdateRangeReadout() =>
            rangeReadout.Text = F(
                "Range: [{0:0.##}, {1:0.##}]  |  Step 5 Range: [{2:0.##}, {3:0.##}]",
                rangeSlider.RangeStart,
                rangeSlider.RangeEnd,
                steppedRangeSlider.RangeStart,
                steppedRangeSlider.RangeEnd
            );

        rangeSlider.RangeValueChanged += (_, _) => UpdateRangeReadout();
        steppedRangeSlider.RangeValueChanged += (_, _) => UpdateRangeReadout();

        StackPanel rangeBody = GalleryHelpers.CreateVerticalStack();
        rangeBody.Add(rangeSlider);
        rangeBody.Add(steppedRangeSlider);
        rangeBody.Add(rangeReadout);
        page.Add(
            new NaiveCard(T("Range Selection (Dual Thumbs & Smooth Crossing)")).Body(rangeBody)
        );

        // 3. Marks, custom step, and step="mark" (StepToMarks).
        Dictionary<double, string> tempMarks = new()
        {
            [0.0] = "0°C",
            [20.0] = "20°C",
            [37.0] = "37°C",
            [100.0] = "100°C",
        };
        NaiveText marksReadout = new NaiveText(
            F("Step 10: {0:0}°C  |  Snap to Marks: {1:0}°C", 30.0, 37.0)
        ).SetDepth(NaiveTypographyDepth.Depth3);

        NaiveSlider markedSlider = new NaiveSlider(30.0)
            .SetStep(10.0)
            .SetMarks(tempMarks)
            .SetFormatTooltip(v => $"{v:0}°C");
        markedSlider.Width = 440.0;

        NaiveSlider markOnlySlider = new NaiveSlider(37.0)
            .SetMarks(tempMarks)
            .SnapToMarks()
            .SetFormatTooltip(v => $"{v:0}°C");
        markOnlySlider.Width = 440.0;

        void UpdateMarksReadout() =>
            marksReadout.Text = F(
                "Step 10: {0:0}°C  |  Snap to Marks: {1:0}°C",
                markedSlider.Value,
                markOnlySlider.Value
            );

        markedSlider.ValueChanged += _ => UpdateMarksReadout();
        markOnlySlider.ValueChanged += _ => UpdateMarksReadout();

        StackPanel marksBody = GalleryHelpers.CreateVerticalStack(14.0);
        marksBody.Add(
            new NaiveText(T("Step = 10 with temperature marks:")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        marksBody.Add(markedSlider);
        marksBody.Add(
            new NaiveText(T("StepToMarks (step=\"mark\") — snaps strictly to marks:")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        marksBody.Add(markOnlySlider);
        marksBody.Add(marksReadout);
        page.Add(new NaiveCard(T("Marks & Discrete Stepping")).Body(marksBody));

        // 4. Custom tooltips, always-visible tooltips, placement, and disabled tooltips.
        NaiveSlider formattedSlider = new NaiveSlider(65.0)
            .SetFormatTooltip(v => $"{v:0}%")
            .SetTooltipPlacement(NaiveSliderTooltipPlacement.Bottom);
        formattedSlider.Width = 420.0;

        NaiveSlider alwaysTipSlider = new NaiveSlider(50.0)
            .AlwaysShowTooltip(true)
            .SetFormatTooltip(v => $"{v:0}px");
        alwaysTipSlider.Width = 420.0;
        alwaysTipSlider.Margin = new Thickness(0, 28, 0, 0);

        NaiveSlider noTipSlider = new NaiveSlider(40.0).Tooltip(false);
        noTipSlider.Width = 420.0;

        StackPanel tooltipBody = GalleryHelpers.CreateVerticalStack();
        tooltipBody.Add(
            new NaiveText(T("FormatTooltip (\"%\") + Bottom Placement (hover or drag):")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        tooltipBody.Add(formattedSlider);
        tooltipBody.Add(
            new NaiveText(T("AlwaysShowTooltip = true (scroll-aware overlay):")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        tooltipBody.Add(alwaysTipSlider);
        tooltipBody.Add(
            new NaiveText(T("TooltipEnabled = false:")).SetDepth(NaiveTypographyDepth.Depth3)
        );
        tooltipBody.Add(noTipSlider);
        page.Add(new NaiveCard(T("Tooltips (Format, Placement & Always Show)")).Body(tooltipBody));

        // 5. Reverse direction.
        NaiveSlider reverseSingle = new NaiveSlider(35.0).Reverse();
        reverseSingle.Width = 420.0;
        NaiveSlider reverseRange = new NaiveSlider((20.0, 65.0)).Reverse();
        reverseRange.Width = 420.0;

        StackPanel reverseBody = GalleryHelpers.CreateVerticalStack();
        reverseBody.Add(
            new NaiveText(T("Reversed single & range (right-to-left):")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        reverseBody.Add(reverseSingle);
        reverseBody.Add(reverseRange);
        page.Add(new NaiveCard(T("Reverse Direction")).Body(reverseBody));

        // 6. Vertical sliders.
        Dictionary<double, string> verticalMarks = new()
        {
            [0.0] = "0%",
            [50.0] = "50%",
            [100.0] = "100%",
        };

        NaiveSlider vSingle = new NaiveSlider(45.0).Vertical();
        vSingle.Height = 170.0;
        NaiveSlider vRange = new NaiveSlider((20.0, 75.0)).Vertical();
        vRange.Height = 170.0;
        NaiveSlider vMarks = new NaiveSlider(60.0)
            .Vertical()
            .SetMarks(verticalMarks)
            .SetFormatTooltip(v => $"{v:0}%");
        vMarks.Height = 170.0;
        NaiveSlider vReverse = new NaiveSlider(30.0).Vertical().Reverse();
        vReverse.Height = 170.0;

        StackPanel verticalRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 44.0,
            Padding = new Thickness(12, 8, 12, 8),
        };
        verticalRow.Add(WrapVerticalDemo(T("Single"), vSingle));
        verticalRow.Add(WrapVerticalDemo(T("Range"), vRange));
        verticalRow.Add(WrapVerticalDemo(T("Marks"), vMarks));
        verticalRow.Add(WrapVerticalDemo(T("Reverse"), vReverse));
        page.Add(new NaiveCard(T("Vertical Orientation")).Body(verticalRow));

        // 7. Custom thumb (#thumb), semantic statuses, and drag lifecycle.
        NaiveSlider iconThumbSlider = new NaiveSlider(55.0).SetThumbIcon(NaiveIconKind.Star);
        iconThumbSlider.HandleSize = 22.0;
        iconThumbSlider.Width = 420.0;

        NaiveSlider customThumbSlider = new NaiveSlider(72.0)
            .SetStatus(NaiveStatus.Info)
            .SetRenderThumb(
                (ctx, rect, state) =>
                {
                    Color accent = state.Palette.Info;
                    ctx.FillRoundedRectangle(rect, 6.0, 6.0, accent);
                    double inner = rect.Width * 0.42;
                    Rect dot = new(
                        rect.X + (rect.Width - inner) * 0.5,
                        rect.Y + (rect.Height - inner) * 0.5,
                        inner,
                        inner
                    );
                    ctx.FillEllipse(dot, Color.FromHex("#FFFFFF"));
                }
            );
        customThumbSlider.HandleSize = 20.0;
        customThumbSlider.Width = 420.0;

        NaiveText dragStatus = new NaiveText(T("Drag lifecycle: idle (0 commits)")).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        int dragCommits = 0;
        NaiveSlider dragEventSlider = new NaiveSlider(40.0).SetStatus(NaiveStatus.Warning);
        dragEventSlider.Width = 420.0;
        dragEventSlider.DragStarted += () =>
            dragStatus.Text = F("Drag lifecycle: dragging... ({0} commits)", dragCommits);
        dragEventSlider.DragEnded += () =>
        {
            dragCommits++;
            dragStatus.Text = F(
                "Drag lifecycle: committed {0:0.##} ({1} commits)",
                dragEventSlider.Value,
                dragCommits
            );
            NaiveMessage.Info(owner, F("Slider committed value: {0:0.##}", dragEventSlider.Value));
        };

        StackPanel customBody = GalleryHelpers.CreateVerticalStack();
        customBody.Add(
            new NaiveText(T("ThumbIcon (NaiveIconKind.Star):")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        customBody.Add(iconThumbSlider);
        customBody.Add(
            new NaiveText(T("Custom RenderThumb (#thumb) + Info status:")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        customBody.Add(customThumbSlider);
        customBody.Add(
            new NaiveText(T("Warning status + DragStarted / DragEnded events:")).SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        customBody.Add(dragEventSlider);
        customBody.Add(dragStatus);
        page.Add(new NaiveCard(T("Custom Thumb, Semantic Status & Drag Events")).Body(customBody));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveSwitch"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSwitch()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Switch (NaiveSwitch)"),
            T(
                "Mirrors n-switch with VSync rubber-band thumb stretch, 280ms cubic-bezier glide, sizes, square shape, rail labels, thumb icons, and loading spinner."
            )
        );

        WrapPanel basicRow = GalleryHelpers.CreateWrapRow(14.0);
        basicRow.Add(new NaiveSwitch(true).Size(NaiveSize.Small));
        basicRow.Add(new NaiveSwitch(true).Size(NaiveSize.Medium));
        basicRow.Add(new NaiveSwitch(true).Size(NaiveSize.Large));
        basicRow.Add(new NaiveSwitch(false));
        basicRow.Add(new NaiveSwitch(true).Square());
        basicRow.Add(new NaiveSwitch(false).Square());
        basicRow.Add(new NaiveSwitch(true) { IsEnabled = false });
        basicRow.Add(new NaiveSwitch(false) { IsEnabled = false });
        page.Add(new NaiveCard(T("Sizes, Pill / Square Shapes & Disabled")).Body(basicRow));

        WrapPanel contentRow = GalleryHelpers.CreateWrapRow(14.0);
        contentRow.Add(new NaiveSwitch(true).SetRailText(T("ON"), T("OFF")));
        contentRow.Add(
            new NaiveSwitch(false).Size(NaiveSize.Large).SetRailText(T("Open"), T("Close"))
        );
        contentRow.Add(
            new NaiveSwitch(true)
                .Size(NaiveSize.Large)
                .SetThumbIcons(NaiveIconKind.Moon, NaiveIconKind.Sun)
        );
        contentRow.Add(
            new NaiveSwitch(true)
                .SetRailColors(Color.FromHex("#D03050"), Color.FromHex("#2080F0"))
                .SetRailText(T("Hot"), T("Cool"))
        );
        page.Add(new NaiveCard(T("Rail Labels, Thumb Icons & Custom Colors")).Body(contentRow));

        WrapPanel loadingRow = GalleryHelpers.CreateWrapRow(14.0);
        NaiveSwitch loadingSwitch = new NaiveSwitch(true).Loading(true);
        NaiveButton toggleLoadingBtn = new NaiveButton(T("Toggle Loading"))
            .Size(NaiveSize.Small)
            .Secondary();
        toggleLoadingBtn.Click += () => loadingSwitch.IsLoading = !loadingSwitch.IsLoading;
        loadingRow.Add(loadingSwitch);
        loadingRow.Add(toggleLoadingBtn);
        page.Add(new NaiveCard(T("Embedded Loading State")).Body(loadingRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated Built-in MewUI Skinned Inputs showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildBuiltInInputs()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Built-in MewUI Inputs (StyleSheet Skin)"),
            T(
                "Standard Aprillz.MewUI controls automatically themed by NaiveTheme StyleSheet and fluent extensions."
            )
        );

        StackPanel textStack = GalleryHelpers.CreateVerticalStack(10.0);
        textStack.Add(
            new TextBox { Placeholder = T("Small Input (28px)"), Width = 340.0 }.NaiveSize(
                NaiveSize.Small
            )
        );
        textStack.Add(
            new TextBox { Placeholder = T("Default Medium Input (34px)"), Width = 340.0 }.NaiveSize(
                NaiveSize.Medium
            )
        );
        textStack.Add(
            new TextBox { Placeholder = T("Large Round Input (40px)"), Width = 340.0 }
                .NaiveSize(NaiveSize.Large)
                .NaiveRound(NaiveSize.Large)
        );
        textStack.Add(
            new TextBox { Placeholder = T("Warning validation state"), Width = 340.0 }.NaiveStatus(
                NaiveStatus.Warning
            )
        );
        textStack.Add(
            new TextBox { Placeholder = T("Error validation state"), Width = 340.0 }.NaiveStatus(
                NaiveStatus.Error
            )
        );
        textStack.Add(
            new TextBox
            {
                Text = T("Disabled input"),
                IsEnabled = false,
                Width = 340.0,
            }
        );
        textStack.Add(new PasswordBox { Placeholder = T("Password input"), Width = 340.0 });
        textStack.Add(
            new MultiLineTextBox
            {
                Placeholder = T("Multi-line textarea..."),
                Width = 340.0,
                Height = 80.0,
            }
        );
        page.Add(new NaiveCard(T("TextBox, PasswordBox & MultiLineTextBox")).Body(textStack));

        StackPanel choiceStack = GalleryHelpers.CreateVerticalStack(14.0);
        WrapPanel numAndCombo = GalleryHelpers.CreateWrapRow();
        numAndCombo.Add(
            new NumericUpDown
            {
                Minimum = 0,
                Maximum = 100,
                Value = 42,
                Step = 1,
                Width = 160.0,
            }
        );
        numAndCombo.Add(
            new ComboBox
            {
                Width = 220.0,
                Placeholder = T("Select a song..."),
                ItemsSource = ItemsView.Create(
                    new[]
                    {
                        T("Drive My Car"),
                        T("Norwegian Wood"),
                        T("You Won't See Me"),
                        T("Nowhere Man"),
                        T("Michelle"),
                    }
                ),
                SelectedIndex = 0,
            }
        );
        choiceStack.Add(numAndCombo);

        WrapPanel checksRow = GalleryHelpers.CreateWrapRow(14.0);
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = T("Checked") },
                IsChecked = true,
            }
        );
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = T("Unchecked") },
                IsChecked = false,
            }
        );
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = T("Indeterminate") },
                IsThreeState = true,
                IsChecked = null,
            }
        );
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = T("Disabled") },
                IsChecked = true,
                IsEnabled = false,
            }
        );
        choiceStack.Add(checksRow);

        WrapPanel radiosRow = GalleryHelpers.CreateWrapRow(14.0);
        radiosRow.Add(
            new RadioButton
            {
                GroupName = "NaiveGalleryBuiltInRadio",
                Content = new TextBlock { Text = T("Option A") },
                IsChecked = true,
            }
        );
        radiosRow.Add(
            new RadioButton
            {
                GroupName = "NaiveGalleryBuiltInRadio",
                Content = new TextBlock { Text = T("Option B") },
            }
        );
        radiosRow.Add(
            new RadioButton
            {
                GroupName = "NaiveGalleryBuiltInRadio",
                Content = new TextBlock { Text = T("Disabled") },
                IsEnabled = false,
            }
        );
        choiceStack.Add(radiosRow);

        choiceStack.Add(
            new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = 45,
                Width = 300.0,
            }
        );
        page.Add(
            new NaiveCard(T("NumericUpDown, ComboBox, CheckBox, RadioButton & Slider")).Body(
                choiceStack
            )
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaivePopselect"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildPopselect(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Popselect (NaivePopselect)"),
            T(
                "Mirrors n-popselect with single & multiple selection, grouped options, size tiers, scrollable menus, directional pointer arrows, RenderLabel customization, and #header/#action/#empty slots."
            )
        );

        NaiveSelectOption[] songOptions =
        [
            new(T("Drive My Car"), "song1"),
            new(T("Norwegian Wood"), "song2"),
            new(T("You Won't See Me"), "song3", Disabled: true),
            new(T("Nowhere Man"), "song4"),
            new(T("Think For Yourself"), "song5"),
            new(T("The Word"), "song6"),
            new(T("Michelle"), "song7"),
        ];

        // 1. Basic Single & Multiple Popselect
        NaiveButton singleBtn = new NaiveButton(T("Drive My Car")).Secondary();
        NaivePopselect singlePop = new NaivePopselect(singleBtn, songOptions)
            .SetValue("song1")
            .SetPlacement(NaivePopoverPlacement.BottomStart);
        singlePop.ValueChanged += (_, opt) =>
        {
            singleBtn.Text = opt?.Label ?? T("Select Song");
            if (opt is not null)
            {
                NaiveMessage.Info(owner, F("Popselect chosen: {0}", opt.Label));
            }
        };

        NaiveButton multiBtn = new NaiveButton(F("Multiple ({0} selected)", 2))
            .Type(NaiveButtonType.Primary)
            .Secondary();
        NaivePopselect multiPop = new NaivePopselect(multiBtn, songOptions)
            .SetMultiple(true)
            .SetSelectedValues(["song1", "song4"])
            .SetPlacement(NaivePopoverPlacement.Bottom);
        multiPop.SelectedValuesChanged += vals =>
            multiBtn.Text =
                vals.Count == 0 ? T("Multiple (None)") : F("Multiple ({0} selected)", vals.Count);

        NaiveButton hoverBtn = new NaiveButton(T("Hover Trigger")).Dashed();
        NaivePopselect hoverPop = new NaivePopselect(hoverBtn, songOptions)
            .SetTrigger(NaivePopoverTrigger.Hover)
            .SetValue("song2");
        hoverPop.ValueChanged += (_, opt) =>
            hoverBtn.Text = opt is not null ? F("Hover: {0}", opt.Label) : T("Hover Trigger");

        WrapPanel basicRow = GalleryHelpers.CreateWrapRow(14.0);
        basicRow.Add(singlePop);
        basicRow.Add(multiPop);
        basicRow.Add(hoverPop);
        page.Add(new NaiveCard(T("Basic Single, Multiple & Hover Trigger")).Body(basicRow));

        // 2. Sizes, Scrollable Long List & Grouped Options
        NaiveButton smallBtn = new NaiveButton(T("Small Size")).Size(NaiveSize.Small);
        NaivePopselect smallPop = new NaivePopselect(smallBtn, songOptions)
            .SetSize(NaiveSize.Small)
            .SetValue("song1");
        smallPop.ValueChanged += (_, opt) => smallBtn.Text = opt?.Label ?? T("Small Size");

        NaiveButton largeBtn = new NaiveButton(T("Large Size")).Size(NaiveSize.Large);
        NaivePopselect largePop = new NaivePopselect(largeBtn, songOptions)
            .SetSize(NaiveSize.Large)
            .SetValue("song4");
        largePop.ValueChanged += (_, opt) => largeBtn.Text = opt?.Label ?? T("Large Size");

        List<NaiveSelectOption> manyOptions = [];
        for (int i = 1; i <= 24; i++)
        {
            manyOptions.Add(new NaiveSelectOption(F("Release Build v2.{0}.0", i), $"v2.{i}"));
        }

        NaiveButton scrollBtn = new NaiveButton(T("Scrollable (24 items)"))
            .Type(NaiveButtonType.Info)
            .Secondary();
        NaivePopselect scrollPop = new NaivePopselect(scrollBtn, manyOptions)
            .SetValue("v2.3")
            .SetScrollable(true, maxHeight: 196.0);
        scrollPop.ValueChanged += (_, opt) =>
            scrollBtn.Text = opt?.Label ?? T("Scrollable (24 items)");

        NaiveButton groupBtn = new NaiveButton(T("Grouped Options")).Secondary();
        NaivePopselect groupPop = new NaivePopselect(groupBtn)
            .SetGroups([
                new NaiveSelectGroupOption(
                    T("Rubber Soul"),
                    [
                        new NaiveSelectOption(T("Drive My Car"), "rs1"),
                        new NaiveSelectOption(T("In My Life"), "rs2"),
                    ]
                ),
                new NaiveSelectGroupOption(
                    T("Abbey Road"),
                    [
                        new NaiveSelectOption(T("Come Together"), "ar1"),
                        new NaiveSelectOption(T("Here Comes The Sun"), "ar2"),
                    ]
                ),
            ])
            .SetValue("ar2");
        groupPop.ValueChanged += (_, opt) => groupBtn.Text = opt?.Label ?? T("Grouped Options");

        WrapPanel sizeScrollRow = GalleryHelpers.CreateWrapRow(14.0);
        sizeScrollRow.Add(smallPop);
        sizeScrollRow.Add(largePop);
        sizeScrollRow.Add(scrollPop);
        sizeScrollRow.Add(groupPop);
        page.Add(new NaiveCard(T("Sizes, Scrollable Menu & Grouped Options")).Body(sizeScrollRow));

        // 3. Custom RenderLabel, Slots (#header / #action / #empty) & Arrow Toggle
        NaiveSelectOption[] envOptions =
        [
            new(T("Production"), "prod", Tag: Color.FromHex("#D03050")),
            new(T("Staging"), "staging", Tag: Color.FromHex("#F0A020")),
            new(T("Development"), "dev", Tag: Color.FromHex("#18A058")),
        ];
        NaiveButton customBtn = new NaiveButton(F("Environment: {0}", T("Staging")))
            .Type(NaiveButtonType.Warning)
            .Secondary();
        NaivePopselect customPop = null!;
        NaiveButton quickReset = new NaiveButton(T("Reset to Dev"))
            .Size(NaiveSize.Tiny)
            .Quaternary();
        quickReset.Click += () =>
        {
            customPop.SetValue("dev");
            customBtn.Text = F("Environment: {0}", T("Development"));
            customPop.Close();
        };

        customPop = new NaivePopselect(customBtn, envOptions)
            .SetValue("staging")
            .SetHeader(new NaiveText(T("Target Cluster")).Strong())
            .SetAction(quickReset)
            .SetRenderLabel(opt =>
            {
                Color dotColor = opt.Tag is Color c ? c : Color.FromHex("#2080F0");
                StackPanel row = new()
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8.0,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                row.Add(new NaiveBadge().Dot(true).SetShow(true).SetColor(dotColor));
                row.Add(new NaiveText(opt.Label));
                return row;
            });
        customPop.ValueChanged += (_, opt) =>
            customBtn.Text = opt is not null ? F("Environment: {0}", opt.Label) : T("Environment");

        NaivePopselect emptyPop = new NaivePopselect(
            new NaiveButton(T("Empty State (#empty)")).Dashed()
        ).SetEmptyText(T("No matching options"));

        NaiveButton noArrowBtn = new NaiveButton(T("No Arrow")).Quaternary();
        NaivePopselect noArrowPop = new NaivePopselect(noArrowBtn, songOptions)
            .SetShowArrow(false)
            .SetValue("song5");
        noArrowPop.ValueChanged += (_, opt) => noArrowBtn.Text = opt?.Label ?? T("No Arrow");

        WrapPanel slotRow = GalleryHelpers.CreateWrapRow(14.0);
        slotRow.Add(customPop);
        slotRow.Add(emptyPop);
        slotRow.Add(noArrowPop);
        page.Add(
            new NaiveCard(T("RenderLabel, #header / #action / #empty Slots & Arrow Toggle")).Body(
                slotRow
            )
        );

        return page;
    }

    /// <summary>
    /// Pairs a vertical slider with a caption label underneath.
    /// </summary>
    /// <param name="caption">
    /// Demo column caption.
    /// </param>
    /// <param name="slider">
    /// Vertical slider instance.
    /// </param>
    /// <returns>
    /// Vertical stack containing the slider and its caption.
    /// </returns>
    private static StackPanel WrapVerticalDemo(string caption, NaiveSlider slider)
    {
        StackPanel column = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 10.0,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        column.Add(slider);
        column.Add(new NaiveText(caption).SetDepth(NaiveTypographyDepth.Depth3));
        return column;
    }
}
