using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery;

/// <summary>
/// Builds interactive Phase 3 showcase pages (Overlays &amp; Popups, Page Header &amp; BackTop, and Advanced Inputs).
/// </summary>
internal static class GalleryPhase3Sections
{
    /// <summary>
    /// Builds the Overlays &amp; Popups showcase featuring Notification, Drawer, Popover, Popconfirm, and Dropdown.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for spawning overlays and toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildOverlaysAndPopups(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Overlays & Popups", 2).PrefixBar());

        // Notifications across corners and semantic statuses.
        WrapPanel notifRow = CreateWrapRow();
        notifRow.Add(
            CreateActionButton("Top-Right Success", NaiveButtonType.Success, secondary: true, () =>
                NaiveNotification.Create(
                    owner,
                    "Deployment Complete",
                    "MewUI.NaiveUI packages built with zero warnings across net8.0 and net10.0.",
                    NaiveStatus.Success,
                    meta: "2026-12-09 12:00",
                    placement: NaiveNotificationPlacement.TopRight
                )
            )
        );
        notifRow.Add(
            CreateActionButton("Top-Left Info", NaiveButtonType.Info, secondary: true, () =>
                NaiveNotification.Create(
                    owner,
                    "Theme Synchronized",
                    "Palette tokens automatically adapt between Light and Dark modes.",
                    NaiveStatus.Info,
                    meta: "Just now",
                    placement: NaiveNotificationPlacement.TopLeft
                )
            )
        );
        notifRow.Add(
            CreateActionButton(
                "Bottom-Right Warning",
                NaiveButtonType.Warning,
                secondary: true,
                () =>
                    NaiveNotification.Create(
                        owner,
                        "Quota Warning",
                        "Cache utilization has reached 85% of the configured budget.",
                        NaiveStatus.Warning,
                        placement: NaiveNotificationPlacement.BottomRight
                    )
            )
        );
        notifRow.Add(
            CreateActionButton("Bottom-Left Error", NaiveButtonType.Error, secondary: true, () =>
                NaiveNotification.Create(
                    owner,
                    "Sync Interrupted",
                    "Unable to connect to remote endpoint. Click close to dismiss.",
                    NaiveStatus.Error,
                    placement: NaiveNotificationPlacement.BottomLeft,
                    durationMs: 0
                )
            )
        );
        page.Add(new NaiveCard("NaiveNotification (Corner Stacks)").Body(notifRow));

        // Drawers docked to all 4 edges.
        WrapPanel drawerRow = CreateWrapRow();
        foreach (NaiveDrawerPlacement placement in Enum.GetValues<NaiveDrawerPlacement>())
        {
            NaiveDrawerPlacement edge = placement;
            drawerRow.Add(
                CreateActionButton(
                    $"Open {edge} Drawer",
                    NaiveButtonType.Primary,
                    secondary: edge != NaiveDrawerPlacement.Right,
                    () => OpenSampleDrawer(owner, edge)
                )
            );
        }

        page.Add(new NaiveCard("NaiveDrawer (Left / Right / Top / Bottom)").Body(drawerRow));

        // Popover, Tooltip, Popconfirm, and Dropdown.
        WrapPanel popupRow = CreateWrapRow();

        NaivePopover clickPopover = new(
            new NaiveButton("Click Popover").Type(NaiveButtonType.Info).Secondary(),
            "This floating NaivePopover is anchored inside Window.OverlayLayer. Click outside or press Escape to dismiss.",
            NaivePopoverTrigger.Click
        );

        NaivePopover hoverTooltip = new NaivePopover(
            new NaiveButton("Hover Tooltip").Dashed(),
            "Compact dark NaiveUI tooltip surface!",
            NaivePopoverTrigger.Hover
        ).TooltipStyle();

        NaivePopconfirm popconfirm = new(
            new NaiveButton("Delete Record").Type(NaiveButtonType.Error).Secondary(),
            "Are you sure you want to permanently delete this item?"
        )
        {
            Status = NaiveStatus.Error,
            PositiveText = "Delete",
            NegativeText = "Keep",
        };
        popconfirm.Confirmed += () => NaiveMessage.Error(owner, "Record deleted via Popconfirm.");
        popconfirm.Cancelled += () => NaiveMessage.Info(owner, "Deletion cancelled.");

        NaiveDropdown dropdown = new NaiveDropdown(
            new NaiveButton("Dropdown Menu")
                .Type(NaiveButtonType.Primary)
                .SetIcon(NaiveIconKind.ChevronDown)
        )
            .AddOption("profile", "User Profile", NaiveIconKind.User)
            .AddOption("search", "Quick Search", NaiveIconKind.Search)
            .AddOption("theme", "Toggle Theme", NaiveIconKind.Moon)
            .AddDivider()
            .AddOption("archive", "Archive (Disabled)", NaiveIconKind.Warning, disabled: true)
            .AddOption("logout", "Sign Out", NaiveIconKind.Close);
        dropdown.OptionSelected += opt =>
        {
            if (opt.Key == "theme")
            {
                NaiveTheme.ToggleDarkMode();
            }

            NaiveMessage.Success(owner, $"Dropdown selected: {opt.Label}");
        };

        popupRow.Add(clickPopover);
        popupRow.Add(hoverTooltip);
        popupRow.Add(popconfirm);
        popupRow.Add(dropdown);
        page.Add(new NaiveCard("NaivePopover, NaivePopconfirm & NaiveDropdown").Body(popupRow));

        return page;
    }

    /// <summary>
    /// Builds the PageHeader and BackTop showcase section.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for feedback messages.
    /// </param>
    /// <param name="contentScroll">
    /// Gallery scroll container bound to <see cref="NaiveBackTop"/>.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildPageHeaderAndBackTop(Window owner, ScrollViewer contentScroll)
    {
        StackPanel page = CreatePageStack();

        NaiveBreadcrumb bc = new NaiveBreadcrumb()
            .AddItem("Workspace")
            .AddItem("MewUI.NaiveUI")
            .AddItem("Components")
            .AddItem("PageHeader");
        bc.ItemClicked += (item, _) => NaiveMessage.Info(owner, $"Breadcrumb: {item.Label}");

        WrapPanel headerExtras = CreateWrapRow();
        headerExtras.Add(
            CreateActionButton("Refresh", NaiveButtonType.Default, secondary: false, () =>
                NaiveMessage.Info(owner, "Page data refreshed.")
            )
        );
        headerExtras.Add(
            CreateActionButton("Publish", NaiveButtonType.Primary, secondary: false, () =>
                NaiveMessage.Success(owner, "Release published!")
            )
        );

        WrapPanel summaryStats = new() { Orientation = Orientation.Horizontal, Spacing = 36.0 };
        summaryStats.Add(new NaiveStatistic("Phase 3 Controls", "10").SetSuffix("new"));
        summaryStats.Add(new NaiveStatistic("Total Controls", "39").SetStatus(NaiveStatus.Success));
        summaryStats.Add(new NaiveStatistic("Unit Tests", "37").SetStatus(NaiveStatus.Info));

        NaivePageHeader pageHeader = new NaivePageHeader("MewUI.NaiveUI", "Design System Overview")
            .SetHeader(bc)
            .SetAvatar(new NaiveAvatar("NU").Round().Colors(Color.FromHex("#18A058")))
            .SetExtra(headerExtras)
            .SetContent(summaryStats);
        pageHeader.BackClicked += () => NaiveMessage.Info(owner, "PageHeader back button clicked.");

        page.Add(new NaiveCard().Body(pageHeader));

        // BackTop demonstration block with scrollable spacer cards.
        StackPanel backTopContent = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        backTopContent.Add(
            new NaiveText(
                "Scroll down and click the circular 44×44 NaiveBackTop button below to jump straight back to the top of this page."
            ).SetDepth(NaiveTypographyDepth.Depth2)
        );

        NaiveBackTop backTop = new(contentScroll);
        backTop.HorizontalAlignment = HorizontalAlignment.Left;
        backTop.Clicked += () => NaiveMessage.Success(owner, "Scrolled back to top!");
        backTopContent.Add(backTop);

        page.Add(new NaiveCard("NaiveBackTop (44×44 Elevated Action)").Body(backTopContent));
        return page;
    }

    /// <summary>
    /// Builds the Advanced Inputs showcase featuring Rate, Transfer, and DynamicInput.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildAdvancedInputs()
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Advanced Data Entry", 2).PrefixBar());

        // Rate demos.
        NaiveText rateReadout = new NaiveText("Half-Star Rating: 3.5 / 5").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveRate halfRate = new NaiveRate(3.5, 5).Half();
        halfRate.ValueChanged += v => rateReadout.Text = $"Half-Star Rating: {v:0.#} / 5";

        StackPanel rateStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        rateStack.Add(new NaiveText("Standard 5-Star Rating (Click active star to clear):"));
        rateStack.Add(new NaiveRate(4, 5));
        rateStack.Add(new NaiveText("Half-Star Precision Rating:"));
        rateStack.Add(halfRate);
        rateStack.Add(rateReadout);
        rateStack.Add(new NaiveText("Custom Accent & Read-Only:"));
        rateStack.Add(new NaiveRate(4.5, 5).Half().SetColor(Color.FromHex("#18A058")).ReadOnly());
        page.Add(new NaiveCard("NaiveRate").Body(rateStack));

        // Transfer demos matching NaiveUI web n-transfer.
        NaiveText transferReadout = new NaiveText("Target Keys: [opt-2, opt-5]").SetDepth(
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
                    new NaiveTransferItem("opt-9", "Disabled Option", Disabled: true),
                ],
                initialTargetKeys: ["opt-2", "opt-5"]
            );
        transfer.TargetKeysChanged += keys =>
            transferReadout.Text = $"Target Keys: [{string.Join(", ", keys)}]";

        // Custom target label with Avatar + Name (NaiveUI web "Custom Label" demo).
        NaiveTransfer customLabelTransfer = new NaiveTransfer { Width = 520.0, Height = 260.0 }
            .SetTitles("Team", "Assignees")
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
                    new NaiveTransferItem("u1", "Ada Lovelace") { Data = "AL" },
                    new NaiveTransferItem("u2", "Grace Hopper") { Data = "GH" },
                    new NaiveTransferItem("u3", "Linus Torvalds") { Data = "LT" },
                    new NaiveTransferItem("u4", "Margaret Hamilton") { Data = "MH" },
                    new NaiveTransferItem("u5", "Ken Thompson", Disabled: true) { Data = "KT" },
                ],
                initialTargetKeys: ["u1", "u2"]
            );

        // Compact Small size & Disabled preview.
        NaiveTransfer smallTransfer = new NaiveTransfer { Width = 420.0, Height = 200.0 }
            .SetSize(NaiveSize.Small)
            .SetItems(
                [
                    new NaiveTransferItem("s1", "Design Tokens"),
                    new NaiveTransferItem("s2", "Dark Mode Palette"),
                    new NaiveTransferItem("s3", "NativeAOT Trimming"),
                    new NaiveTransferItem("s4", "VSync Animations"),
                ],
                initialTargetKeys: ["s1", "s3"]
            );

        StackPanel transferStack = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };
        transferStack.Add(
            new NaiveText(
                "Basic & Filterable (Check source items to add immediately; click × on target items to remove):"
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        transferStack.Add(transfer);
        transferStack.Add(transferReadout);
        transferStack.Add(new NaiveDivider("Custom Target Label (RenderTargetLabel)"));
        transferStack.Add(customLabelTransfer);
        transferStack.Add(new NaiveDivider("Small Size"));
        transferStack.Add(smallTransfer);
        page.Add(new NaiveCard("NaiveTransfer (NaiveUI Web Style)").Body(transferStack));

        // DynamicInput demos matching NaiveUI web n-dynamic-input.
        NaiveText dynamicReadout = new NaiveText("Entries (3): Alpha, Beta, Gamma").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveDynamicInput dynamicInput = new NaiveDynamicInput()
            .SetPlaceholder("Enter tag or keyword...")
            .SetRange(1, 6)
            .ShowSortButtons()
            .SetValues(["Alpha", "Beta", "Gamma"]);
        dynamicInput.ValuesChanged += vals =>
            dynamicReadout.Text = $"Entries ({vals.Count}): {string.Join(", ", vals)}";

        // Key-Value Pair preset.
        NaiveText pairReadout = new NaiveText("Pairs (2): HOST=localhost, PORT=8080").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveDynamicInput pairInput = new NaiveDynamicInput(NaiveDynamicInputPreset.Pair)
            .SetPairPlaceholders("Env Key", "Env Value")
            .SetRange(0, 6)
            .ShowSortButtons()
            .SetCreateButtonText("Add Variable")
            .SetPairs([
                new NaiveDynamicInputPair("HOST", "localhost"),
                new NaiveDynamicInputPair("PORT", "8080"),
            ]);
        pairInput.PairsChanged += pairs =>
            pairReadout.Text =
                $"Pairs ({pairs.Count}): {string.Join(", ", pairs.Select(p => $"{p.Key}={p.Value}"))}";

        // Custom typed row template (CheckBox + NumericUpDown + TextBox).
        NaiveDynamicInput<CustomDynamicRow> customDyn = new NaiveDynamicInput<CustomDynamicRow>()
            .SetRange(1, 5)
            .ShowSortButtons()
            .SetOnCreate(idx => new CustomDynamicRow(true, idx + 1, $"Rule #{idx + 1}"))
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
                    Placeholder = "Rule name...",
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
                new CustomDynamicRow(true, 10, "Primary Cluster"),
                new CustomDynamicRow(false, 20, "Canary Pool"),
            ]);

        StackPanel dynStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        dynStack.Add(
            new NaiveText("Basic Input Preset with Sort Buttons (Min=1, Max=6):").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        dynStack.Add(dynamicInput);
        dynStack.Add(dynamicReadout);
        dynStack.Add(new NaiveDivider("Key-Value Pair Preset (preset=\"pair\")"));
        dynStack.Add(pairInput);
        dynStack.Add(pairReadout);
        dynStack.Add(new NaiveDivider("Custom Row Content (NaiveDynamicInput<TItem>)"));
        dynStack.Add(customDyn);
        page.Add(new NaiveCard("NaiveDynamicInput (Input, Pair & Custom)").Body(dynStack));

        // DynamicTags demos matching NaiveUI web n-dynamic-tags.
        NaiveText dynTagsReadout = new NaiveText(
            "Tags (3): Teacher, Programmer, Designer"
        ).SetDepth(NaiveTypographyDepth.Depth3);
        NaiveDynamicTags basicDynTags = new NaiveDynamicTags([
            "Teacher",
            "Programmer",
            "Designer",
        ]).SetInputPlaceholder("New tag");
        basicDynTags.TagsChanged += tags =>
            dynTagsReadout.Text = $"Tags ({tags.Count}): {string.Join(", ", tags)}";

        NaiveDynamicTags roundMaxDynTags = new NaiveDynamicTags(["MewUI", "NaiveUI", "NativeAOT"])
            .SetType(NaiveStatus.Success)
            .Round()
            .SetMax(5)
            .SetInputPlaceholder("Add...");

        NaiveDynamicTags smallDynTags = new NaiveDynamicTags(["Small", "Compact", "22px"])
            .SetType(NaiveStatus.Info)
            .SetSize(NaiveSize.Small);

        NaiveDynamicTags largeDynTags = new NaiveDynamicTags(["Large", "34px"])
            .SetType(NaiveStatus.Primary)
            .SetSize(NaiveSize.Large);

        NaiveDynamicTags customColorDynTags = new NaiveDynamicTags([
            "Custom",
            "Violet",
            "Theme",
        ]).SetColor(
            background: Color.FromHex("#F3E8FF"),
            text: Color.FromHex("#722ED1"),
            border: Color.FromHex("#D3ADF7")
        );

        // Custom #input slot using NaiveAutoComplete + custom #trigger button.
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
                NaiveButton btn = new NaiveButton("Add Tag")
                    .SetIcon(NaiveIconKind.Plus)
                    .Dashed()
                    .Size(NaiveSize.Small);
                btn.IsEnabled = !ctx.Disabled;
                btn.Click += ctx.Activate;
                return btn;
            })
            .SetRenderInput(ctx =>
            {
                NaiveAutoComplete ac = new NaiveAutoComplete("Pick tag...")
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

        NaiveDynamicTags disabledDynTags = new NaiveDynamicTags(["Read-Only", "Locked"]).Disabled();

        StackPanel tagsStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        tagsStack.Add(
            new NaiveText("Basic (Click +, type & press Enter; click × to remove):").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        tagsStack.Add(basicDynTags);
        tagsStack.Add(dynTagsReadout);
        tagsStack.Add(new NaiveDivider("Semantic Type, Round & Max (Max = 5)"));
        tagsStack.Add(roundMaxDynTags);
        tagsStack.Add(new NaiveDivider("Sizes (Small & Large) & Custom Color"));
        tagsStack.Add(smallDynTags);
        tagsStack.Add(largeDynTags);
        tagsStack.Add(customColorDynTags);
        tagsStack.Add(new NaiveDivider("Custom Trigger & AutoComplete Input Slot"));
        tagsStack.Add(autoCompleteDynTags);
        tagsStack.Add(new NaiveDivider("Disabled"));
        tagsStack.Add(disabledDynTags);
        page.Add(new NaiveCard("NaiveDynamicTags (n-dynamic-tags)").Body(tagsStack));

        return page;
    }

    /// <summary>
    /// Opens an interactive sample <see cref="NaiveDrawer"/> docked to the requested window edge.
    /// </summary>
    /// <param name="owner">
    /// Host window.
    /// </param>
    /// <param name="placement">
    /// Target drawer edge.
    /// </param>
    private static void OpenSampleDrawer(Window owner, NaiveDrawerPlacement placement)
    {
        NaiveDrawerHandle? handle = null;
        StackPanel body = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        body.Add(
            new NaiveText($"Docked to {placement} edge inside Window.OverlayLayer.").SetDepth(
                NaiveTypographyDepth.Depth2
            )
        );
        body.Add(new TextBox { Placeholder = "Drawer input field..." });
        body.Add(
            new NaiveAlert(
                "Overlay Composition",
                "Click the translucent backdrop, press Escape, or click Close to dismiss.",
                NaiveStatus.Info
            )
        );

        StackPanel footer = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        NaiveButton closeBtn = new NaiveButton("Close").Size(NaiveSize.Small);
        closeBtn.Click += () => handle?.Close();
        NaiveButton saveBtn = new NaiveButton("Save")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        saveBtn.Click += () =>
        {
            handle?.Close();
            NaiveMessage.Success(owner, $"{placement} drawer saved!");
        };
        footer.Add(closeBtn);
        footer.Add(saveBtn);

        double size = placement is NaiveDrawerPlacement.Top or NaiveDrawerPlacement.Bottom
            ? 280.0
            : 380.0;

        handle = NaiveDrawer.Show(
            owner,
            new NaiveDrawerOptions
            {
                Title = $"{placement} Drawer",
                Placement = placement,
                Size = size,
                Content = body,
                Footer = footer,
            }
        );
    }

    /// <summary>
    /// Creates a configured <see cref="NaiveButton"/> wired to a click handler.
    /// </summary>
    /// <param name="text">
    /// Button text.
    /// </param>
    /// <param name="type">
    /// Semantic button variant.
    /// </param>
    /// <param name="secondary">
    /// Whether to apply secondary soft styling.
    /// </param>
    /// <param name="onClick">
    /// Click callback.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveButton"/>.
    /// </returns>
    private static NaiveButton CreateActionButton(
        string text,
        NaiveButtonType type,
        bool secondary,
        Action onClick
    )
    {
        NaiveButton button = new NaiveButton(text).Type(type).Secondary(secondary);
        button.Click += onClick;
        return button;
    }

    /// <summary>
    /// Creates a standard vertical page stack container.
    /// </summary>
    /// <returns>
    /// Configured <see cref="StackPanel"/>.
    /// </returns>
    private static StackPanel CreatePageStack() =>
        new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 18.0,
            Padding = new Thickness(28, 24, 28, 32),
        };

    /// <summary>
    /// Creates a standard wrapping horizontal showcase row.
    /// </summary>
    /// <returns>
    /// Configured <see cref="WrapPanel"/>.
    /// </returns>
    private static WrapPanel CreateWrapRow() =>
        new() { Orientation = Orientation.Horizontal, Spacing = 10.0 };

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
}
