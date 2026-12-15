using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using static MewUI.NaiveUI.Gallery.Localization.GalleryI18n;

namespace MewUI.NaiveUI.Gallery.Pages;

/// <summary>
/// Builds individual Gallery showcase pages for Data Display components
/// (Badge, Collapse, Countdown, DataTable, Empty, QrCode, Statistic, Timeline, and Tree).
/// </summary>
internal static class DataDisplayPages
{
    /// <summary>
    /// Sample song record displayed in the interactive <see cref="NaiveDataTable{TItem}"/> demo.
    /// </summary>
    /// <param name="No">
    /// Track number.
    /// </param>
    /// <param name="Title">
    /// Song title.
    /// </param>
    /// <param name="Album">
    /// Album name.
    /// </param>
    /// <param name="Length">
    /// Track duration string.
    /// </param>
    /// <param name="Rating">
    /// Numeric popularity score for sorting.
    /// </param>
    private sealed record SongRow(
        int No,
        string Title,
        string Album,
        string Length,
        int Rating,
        string Genre = "Rock",
        IReadOnlyList<SongRow>? Children = null
    );

    /// <summary>
    /// Sample telemetry row used in the 10,000-row big-data <see cref="NaiveDataTable{TItem}"/> showcase.
    /// </summary>
    /// <param name="Id">
    /// Sequential row identifier.
    /// </param>
    /// <param name="Node">
    /// Cluster node hostname.
    /// </param>
    /// <param name="Region">
    /// Cloud region identifier.
    /// </param>
    /// <param name="CpuPercent">
    /// CPU utilization percentage.
    /// </param>
    /// <param name="MemoryMb">
    /// Allocated memory in megabytes.
    /// </param>
    /// <param name="LatencyMs">
    /// P95 request latency in milliseconds.
    /// </param>
    private sealed record TelemetryRow(
        int Id,
        string Node,
        string Region,
        double CpuPercent,
        int MemoryMb,
        double LatencyMs
    );

    /// <summary>
    /// Sample order row used in the simulated remote async <see cref="NaiveDataTable{TItem}"/> showcase.
    /// </summary>
    /// <param name="OrderId">
    /// Order code.
    /// </param>
    /// <param name="Customer">
    /// Customer name.
    /// </param>
    /// <param name="Status">
    /// Fulfillment status.
    /// </param>
    /// <param name="Amount">
    /// Order total in USD.
    /// </param>
    /// <param name="UpdatedAt">
    /// Last updated timestamp string.
    /// </param>
    private sealed record RemoteOrderRow(
        string OrderId,
        string Customer,
        string Status,
        decimal Amount,
        string UpdatedAt
    );

    /// <summary>
    /// Builds the dedicated <see cref="NaiveBadge"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildBadge()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Badge (NaiveBadge)"),
            T(
                "Numeric counters, max overflow pills, string badges, VSync processing pulse ripples, ShowZero toggle, custom colors, and coordinate offsets."
            )
        );

        // 1. Interactive counter + ShowZero + Dot + Max Overflow
        NaiveBadge liveBadge = new(5, new NaiveAvatar("NU").Colors(Color.FromHex("#18A058")));
        NaiveBadge zeroBadge = new NaiveBadge(
            0,
            new NaiveAvatar("Z0").Colors(Color.FromHex("#2080F0"))
        ).SetShowZero(true);

        NaiveButton minusBtn = new NaiveButton("-1").Size(NaiveSize.Small);
        minusBtn.Click += () => liveBadge.Value = Math.Max(0, liveBadge.Value - 1);
        NaiveButton plusBtn = new NaiveButton("+1")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        plusBtn.Click += () => liveBadge.Value += 1;
        NaiveSwitch showZeroSwitch = new(true)
        {
            CheckedText = T("ShowZero"),
            UncheckedText = T("Hide 0"),
        };
        showZeroSwitch.CheckedChanged += show => zeroBadge.ShowZero = show;

        WrapPanel controls = GalleryHelpers.CreateWrapRow(10.0);
        controls.Add(minusBtn);
        controls.Add(plusBtn);
        controls.Add(showZeroSwitch);

        WrapPanel attachedRow = GalleryHelpers.CreateWrapRow(24.0);
        attachedRow.Add(liveBadge);
        attachedRow.Add(zeroBadge);
        attachedRow.Add(
            new NaiveBadge(
                128,
                new NaiveAvatar("MW").Round().Colors(Color.FromHex("#2080F0"))
            ).SetMax(99)
        );
        attachedRow.Add(new NaiveBadge(1, new NaiveButton(T("Inbox")).Secondary()).Dot());
        attachedRow.Add(
            new NaiveBadge(T("New"), new NaiveButton(T("Release Notes")).Secondary()).SetStatus(
                NaiveStatus.Success
            )
        );
        attachedRow.Add(
            new NaiveBadge(T("Hot"), new NaiveAvatar("UI").Colors(Color.FromHex("#F0A020")))
                .SetColor(Color.FromHex("#722ED1"))
                .SetOffset(-4.0, 4.0)
        );

        StackPanel attachedStack = GalleryHelpers.CreateVerticalStack(14.0);
        attachedStack.Add(controls);
        attachedStack.Add(attachedRow);
        page.Add(
            new NaiveCard(T("Attached Counters, ShowZero, Text Labels, Overflow & Offset")).Body(
                attachedStack
            )
        );

        // 2. Processing pulse ripple & standalone semantic badges
        WrapPanel processingRow = GalleryHelpers.CreateWrapRow(24.0);
        processingRow.Add(
            new NaiveBadge(1, new NaiveAvatar("ON").Colors(Color.FromHex("#18A058")))
                .Dot()
                .SetStatus(NaiveStatus.Success)
                .SetProcessing(true)
        );
        processingRow.Add(
            new NaiveBadge(12, new NaiveAvatar("PR").Colors(Color.FromHex("#2080F0")))
                .SetStatus(NaiveStatus.Info)
                .SetProcessing(true)
        );
        processingRow.Add(
            new NaiveBadge(3, new NaiveButton(T("Alerts")).Secondary())
                .SetStatus(NaiveStatus.Warning)
                .SetProcessing(true)
        );
        processingRow.Add(
            new NaiveBadge(1).Dot().SetStatus(NaiveStatus.Success).SetProcessing(true)
        );
        processingRow.Add(new NaiveBadge(9).SetStatus(NaiveStatus.Success));
        processingRow.Add(new NaiveBadge(24).SetStatus(NaiveStatus.Info));
        processingRow.Add(new NaiveBadge(42).SetStatus(NaiveStatus.Warning));
        processingRow.Add(new NaiveBadge(999).SetMax(99).SetStatus(NaiveStatus.Error));
        processingRow.Add(new NaiveBadge(T("VIP")).SetColor(Color.FromHex("#FAAD14")));
        page.Add(
            new NaiveCard(T("VSync Processing Pulse Ripple & Standalone Badges")).Body(
                processingRow
            )
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveMarquee"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildMarquee()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Marquee (NaiveMarquee)"),
            T(
                "Continuous VSync horizontal ticker supporting AutoFill seamless tiling, Left/Right direction, speed control, hover pause, and arbitrary MewUI components."
            )
        );

        // 1. Basic AutoFill text marquee with Pause/Resume & Direction controls
        NaiveMarquee basicMarquee = new NaiveMarquee(
            T("MewUI.NaiveUI brings NaiveUI design tokens to native .NET desktop apps"),
            T("Hardware-accelerated VSync rendering on Direct2D / OpenGL"),
            T("Multi-targeting net8.0 & net10.0 with NativeAOT & Trimming")
        ).SetSpeed(56.0);

        NaiveButton togglePauseBtn = new NaiveButton(T("Pause")).Size(NaiveSize.Small);
        togglePauseBtn.Click += () =>
        {
            basicMarquee.IsPaused = !basicMarquee.IsPaused;
            togglePauseBtn.Text = basicMarquee.IsPaused ? T("Resume") : T("Pause");
        };
        NaiveButton reverseBtn = new NaiveButton(T("Reverse Direction"))
            .Type(NaiveButtonType.Primary)
            .Secondary()
            .Size(NaiveSize.Small);
        reverseBtn.Click += () =>
            basicMarquee.Direction =
                basicMarquee.Direction == NaiveMarqueeDirection.Left
                    ? NaiveMarqueeDirection.Right
                    : NaiveMarqueeDirection.Left;
        NaiveButton slowBtn = new NaiveButton(T("Slow (28)")).Size(NaiveSize.Small).Quaternary();
        slowBtn.Click += () => basicMarquee.Speed = 28.0;
        NaiveButton fastBtn = new NaiveButton(T("Fast (110)")).Size(NaiveSize.Small).Quaternary();
        fastBtn.Click += () => basicMarquee.Speed = 110.0;

        WrapPanel controls = GalleryHelpers.CreateWrapRow();
        controls.Add(togglePauseBtn);
        controls.Add(reverseBtn);
        controls.Add(slowBtn);
        controls.Add(fastBtn);

        StackPanel basicStack = GalleryHelpers.CreateVerticalStack(12.0);
        basicStack.Add(controls);
        basicStack.Add(basicMarquee);
        page.Add(new NaiveCard(T("Basic AutoFill Marquee (Hover to Pause)")).Body(basicStack));

        // 2. Rich component ticker (Tags & Badges)
        NaiveMarquee richMarquee = new NaiveMarquee()
            .SetSpeed(44.0)
            .SetItemGap(20.0)
            .Add(new NaiveTag(T("Alert + Animation"), NaiveStatus.Success).Round())
            .Add(new NaiveTag(T("Badge + Pulse"), NaiveStatus.Info).Round())
            .Add(new NaiveTag(T("Popconfirm + Slots"), NaiveStatus.Warning).Round())
            .Add(new NaiveTag(T("Progress Dashboard"), NaiveStatus.Primary).Round())
            .Add(new NaiveTag(T("Skeleton Shimmer"), NaiveStatus.Default).Round())
            .Add(new NaiveTag(T("Split Panes"), NaiveStatus.Error).Round());
        page.Add(new NaiveCard(T("Rich Component Marquee")).Body(richMarquee));

        // 3. Single-pass (AutoFill = false) Right-to-Left & Left-to-Right
        NaiveMarquee singlePass = new NaiveMarquee(
            T("Single-pass ticker (AutoFill = false) scrolling rightwards across the container")
        )
            .SetAutoFill(false)
            .SetDirection(NaiveMarqueeDirection.Right)
            .SetSpeed(72.0);
        page.Add(new NaiveCard(T("Single-Pass & Rightward Direction")).Body(singlePass));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveCollapse"/> showcase page covering all official NaiveUI Collapse demos.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildCollapse(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Collapse (NaiveCollapse)"),
            T(
                "Mirrors n-collapse with smooth VSync expand/collapse animation, full-row clickable headers, accordion mode, arrow placement, trigger areas, nested panels, and custom slots."
            )
        );

        // 1. Basic multi-expand with full-row click + programmatic ExpandAll / CollapseAll
        StackPanel basicBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveCollapse basicCollapse = new NaiveCollapse()
            .AddItem(
                "bronze",
                T("Bronze — Light & Dark Tokens"),
                new NaiveText(
                    T(
                        "Every Naive* control resolves palette colors dynamically when switching themes, and clicking anywhere across the full header row smoothly animates the panel."
                    )
                ),
                isExpanded: true
            )
            .AddItem(
                "silver",
                T("Silver — Zero Reflection NativeAOT"),
                new NaiveText(
                    T(
                        "Built with IsAotCompatible and IsTrimmable enabled across net8.0 and net10.0 with zero runtime reflection."
                    )
                )
            )
            .AddItem(
                "gold",
                T("Gold — VSync 60/120 FPS Motion"),
                new NaiveText(
                    T(
                        "Height reveal, opacity fade, and 90-degree chevron rotation run in lockstep on MewUI's VSync AnimationClock using cubic-bezier(0.4, 0, 0.2, 1)."
                    )
                )
            );

        WrapPanel basicControls = GalleryHelpers.CreateWrapRow();
        basicControls.Add(
            GalleryHelpers.CreateActionButton(
                T("Expand All"),
                NaiveButtonType.Primary,
                secondary: true,
                () => basicCollapse.ExpandAll()
            )
        );
        basicControls.Add(
            GalleryHelpers.CreateActionButton(
                T("Collapse All"),
                NaiveButtonType.Default,
                secondary: false,
                () => basicCollapse.CollapseAll()
            )
        );
        basicBody.Add(basicControls);
        basicBody.Add(basicCollapse);
        page.Add(new NaiveCard(T("Basic (Full-Row Click & Smooth Animation)")).Body(basicBody));

        // 2. Accordion mode with header extra & interactive action button
        NaiveButton editExtraBtn = new NaiveButton(T("Action"))
            .Size(NaiveSize.Tiny)
            .Secondary()
            .Type(NaiveButtonType.Primary);
        editExtraBtn.Click += () =>
            NaiveMessage.Info(
                owner,
                T("Clicked interactive #header-extra button without toggling!")
            );

        StackPanel mixedExtra = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        mixedExtra.Add(new NaiveTag(T("AOT"), NaiveStatus.Success).SetSize(NaiveSize.Small));
        mixedExtra.Add(editExtraBtn);

        NaiveCollapse accordion = new NaiveCollapse()
            .Accordion()
            .AddItem(
                "acc1",
                T("NativeAOT & Trimming Ready"),
                new NaiveText(
                    T(
                        "Opening another panel automatically collapses this one simultaneously with smooth synchronized motion."
                    )
                ),
                isExpanded: true,
                headerExtra: mixedExtra
            )
            .AddItem(
                "acc2",
                T("Cross-Platform Core Package"),
                new NaiveText(
                    T(
                        "The library depends exclusively on Aprillz.MewUI.Core so Windows, macOS, and Linux hosts choose their preferred backend."
                    )
                ),
                headerExtra: new NaiveText(T("Core Only")).SetDepth(NaiveTypographyDepth.Depth3)
            )
            .AddItem(
                "acc3",
                T("Dynamic ThemeOverrides"),
                new NaiveText(
                    T(
                        "Override primary, semantic colors, corner radius, and font family at startup or live at runtime."
                    )
                ),
                headerExtra: new NaiveTag(T("Live"), NaiveStatus.Info).SetSize(NaiveSize.Small)
            );
        page.Add(new NaiveCard(T("Accordion Mode & Header Extra")).Body(accordion));

        // 3. Arrow placement (Left vs Right)
        StackPanel placementBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveCollapse placementCollapse = new NaiveCollapse()
            .SetArrowPlacement(NaiveCollapseArrowPlacement.Right)
            .AddItem(
                "p1",
                T("Right-Placed Chevron"),
                new NaiveText(
                    T(
                        "Setting ArrowPlacement to Right places the rotating chevron directly to the right of the header title, matching NaiveUI arrow-placement=\"right\"."
                    )
                ),
                isExpanded: true,
                headerExtra: new NaiveText(T("Extra Info")).SetDepth(NaiveTypographyDepth.Depth3)
            )
            .AddItem(
                "p2",
                T("Second Right-Arrow Item"),
                new NaiveText(
                    T("Clicking anywhere across the full row still expands or collapses smoothly.")
                ),
                headerExtra: new NaiveTag(T("Right"), NaiveStatus.Default).SetSize(NaiveSize.Small)
            );

        WrapPanel placementToggleRow = GalleryHelpers.CreateWrapRow();
        placementToggleRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Arrow: Left"),
                NaiveButtonType.Default,
                secondary: false,
                () => placementCollapse.ArrowPlacement = NaiveCollapseArrowPlacement.Left
            )
        );
        placementToggleRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Arrow: Right"),
                NaiveButtonType.Primary,
                secondary: true,
                () => placementCollapse.ArrowPlacement = NaiveCollapseArrowPlacement.Right
            )
        );
        placementBody.Add(placementToggleRow);
        placementBody.Add(placementCollapse);
        page.Add(new NaiveCard(T("Arrow Placement (Left / Right)")).Body(placementBody));

        // 4. Trigger Areas (Main / Arrow / Extra)
        StackPanel triggerBody = GalleryHelpers.CreateVerticalStack(10.0);
        CheckBox mainAreaCheck = new()
        {
            Content = new TextBlock { Text = T("Main") },
            IsChecked = true,
        };
        CheckBox arrowAreaCheck = new()
        {
            Content = new TextBlock { Text = T("Arrow") },
            IsChecked = true,
        };
        CheckBox extraAreaCheck = new()
        {
            Content = new TextBlock { Text = T("Extra") },
            IsChecked = false,
        };

        NaiveCollapse triggerCollapse = new NaiveCollapse()
            .SetTriggerAreas(NaiveCollapseTriggerAreas.Main | NaiveCollapseTriggerAreas.Arrow)
            .AddItem(
                "ta1",
                T("Configurable Trigger Areas"),
                new NaiveText(
                    T(
                        "Toggle the checkboxes above to restrict which regions (Main row, Arrow icon, or Extra slot) respond to clicks and show the hand cursor."
                    )
                ),
                isExpanded: true,
                headerExtra: new NaiveTag(T("Extra Area"), NaiveStatus.Warning).SetSize(
                    NaiveSize.Small
                )
            )
            .AddItem(
                "ta2",
                T("Try Arrow-Only Mode"),
                new NaiveText(
                    T("Uncheck Main and Extra to require clicking directly on the chevron icon.")
                ),
                headerExtra: new NaiveText(T("Click Extra")).SetDepth(NaiveTypographyDepth.Depth3)
            );

        void SyncTriggerAreas()
        {
            NaiveCollapseTriggerAreas mask = NaiveCollapseTriggerAreas.None;
            if (mainAreaCheck.IsChecked == true)
            {
                mask |= NaiveCollapseTriggerAreas.Main;
            }

            if (arrowAreaCheck.IsChecked == true)
            {
                mask |= NaiveCollapseTriggerAreas.Arrow;
            }

            if (extraAreaCheck.IsChecked == true)
            {
                mask |= NaiveCollapseTriggerAreas.Extra;
            }

            triggerCollapse.TriggerAreas = mask;
        }

        mainAreaCheck.CheckedChanged += _ => SyncTriggerAreas();
        arrowAreaCheck.CheckedChanged += _ => SyncTriggerAreas();
        extraAreaCheck.CheckedChanged += _ => SyncTriggerAreas();

        WrapPanel triggerCheckRow = GalleryHelpers.CreateWrapRow(14.0);
        triggerCheckRow.Add(mainAreaCheck);
        triggerCheckRow.Add(arrowAreaCheck);
        triggerCheckRow.Add(extraAreaCheck);
        triggerBody.Add(triggerCheckRow);
        triggerBody.Add(triggerCollapse);
        page.Add(new NaiveCard(T("Trigger Areas (Main / Arrow / Extra)")).Body(triggerBody));

        // 5. Nested Collapse
        NaiveCollapse innerCollapse = new NaiveCollapse()
            .AddItem(
                "inner-1",
                T("Nested Panel A — Smooth Parent Resize"),
                new NaiveText(
                    T(
                        "When this nested panel opens or closes, the outer panel automatically adapts its height smoothly."
                    )
                ),
                isExpanded: true
            )
            .AddItem(
                "inner-2",
                T("Nested Panel B — Independent State"),
                new NaiveText(T("Inner items maintain their own accordion/multi-expand rules."))
            );
        innerCollapse.Margin = new Thickness(16.0, 0.0, 0.0, 0.0);

        NaiveCollapse nestedOuter = new NaiveCollapse()
            .AddItem(
                "outer-1",
                T("Outer Group (Contains Nested Collapse)"),
                innerCollapse,
                isExpanded: true
            )
            .AddItem(
                "outer-2",
                T("Sibling Outer Section"),
                new NaiveText(
                    T("Collapsing the outer group smoothly hides the nested tree beneath it.")
                )
            );
        page.Add(new NaiveCard(T("Nested Collapse")).Body(nestedOuter));

        // 6. Custom #header, dynamic #arrow="{ collapsed }", Disabled item & Event telemetry
        StackPanel customBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveText eventStatus = new NaiveText(
            T("Click any header below to inspect events.")
        ).SetDepth(NaiveTypographyDepth.Depth3);

        StackPanel customHeader = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        customHeader.Add(new NaiveIcon(NaiveIconKind.Star, 15.0));
        customHeader.Add(new NaiveText(T("Custom #header Slot")).Strong());
        customHeader.Add(new NaiveTag(T("Custom"), NaiveStatus.Primary).SetSize(NaiveSize.Small));

        NaiveCollapse customCollapse = new NaiveCollapse()
            .SetDisplayDirective(NaiveCollapseDisplayDirective.If)
            .AddItem(
                new NaiveCollapseItem(
                    "custom-1",
                    T("Custom Header & Arrow"),
                    new NaiveText(
                        T(
                            "Uses a custom #header element, a dynamic ArrowBuilder (Plus when collapsed, Minus when expanded), and DisplayDirective.If."
                        )
                    ),
                    isExpanded: true
                )
                    .SetHeaderContent(customHeader)
                    .SetArrowBuilder(collapsed => new NaiveIcon(
                        collapsed ? NaiveIconKind.Plus : NaiveIconKind.Minus,
                        14.0
                    ))
            )
            .AddItem(
                new NaiveCollapseItem(
                    "custom-2",
                    T("Disabled Panel (Cannot Toggle)"),
                    new NaiveText(T("This content stays collapsed because IsDisabled is true."))
                ).SetDisabled(true)
            )
            .AddItem(
                new NaiveCollapseItem(
                    "custom-3",
                    T("Header Without Arrow (ShowArrow = false)"),
                    new NaiveText(T("Useful for minimal list-style disclosure rows."))
                ).SetShowArrow(false)
            );

        customCollapse.ItemHeaderClicked += args =>
        {
            eventStatus.Text = F(
                "Last header click: key=\"{0}\", expanded={1} | Open: [{2}]",
                args.Key,
                args.Expanded,
                string.Join(", ", customCollapse.ExpandedKeys)
            );
            NaiveMessage.Info(
                owner,
                F(
                    "Collapse \"{0}\" -> {1}",
                    args.Key,
                    args.Expanded ? T("Expanded") : T("Collapsed")
                )
            );
        };

        customBody.Add(eventStatus);
        customBody.Add(customCollapse);
        page.Add(
            new NaiveCard(T("Custom Slots (#header / #arrow), Disabled & Events")).Body(customBody)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveCountdown"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for finish toast notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildCountdown(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Countdown (NaiveCountdown)"),
            T(
                "Mirrors n-countdown with monotonic Stopwatch timing, 0..3 decimal precision via VSync AnimationClock, pause/resume, reset, and custom renderers."
            )
        );

        NaiveCountdown mainCountdown = new NaiveCountdown(
            TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(30),
            active: true,
            precision: 0
        )
        {
            TextFontSize = 24.0,
            TextFontWeight = FontWeight.SemiBold,
        };
        mainCountdown.Finished += () => NaiveMessage.Success(owner, T("Countdown finished!"));

        NaiveCountdown precisionCountdown = new NaiveCountdown(
            TimeSpan.FromSeconds(15),
            active: true,
            precision: 2
        )
        {
            TextFontSize = 20.0,
            Status = NaiveStatus.Primary,
        };

        NaiveCountdown customCountdown = new NaiveCountdown(
            new TimeSpan(2, 14, 36),
            active: true,
            precision: 0
        ).SetRender(t =>
        {
            StackPanel seg = new()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6.0,
                VerticalAlignment = VerticalAlignment.Center,
            };
            seg.Add(new NaiveTag(F("{0:00}h", t.Hours), NaiveStatus.Primary).Strong());
            seg.Add(new NaiveText(":"));
            seg.Add(new NaiveTag(F("{0:00}m", t.Minutes), NaiveStatus.Info).Strong());
            seg.Add(new NaiveText(":"));
            seg.Add(new NaiveTag(F("{0:00}s", t.Seconds), NaiveStatus.Success).Strong());
            return seg;
        });

        NaiveSwitch activeToggle = new(true);
        activeToggle.CheckedChanged += on =>
        {
            mainCountdown.Active = on;
            precisionCountdown.Active = on;
            customCountdown.Active = on;
        };

        NaiveButton resetBtn = new NaiveButton(T("Reset All")).Size(NaiveSize.Small).Secondary();
        resetBtn.Click += () =>
        {
            mainCountdown.Reset();
            precisionCountdown.Reset();
            customCountdown.Reset();
        };

        StackPanel controlsRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        controlsRow.Add(new NaiveText(T("Active:")));
        controlsRow.Add(activeToggle);
        controlsRow.Add(resetBtn);

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack(14.0);
        basicBody.Add(controlsRow);
        basicBody.Add(mainCountdown);
        page.Add(new NaiveCard(T("Basic Countdown & Active / Reset Controls")).Body(basicBody));

        page.Add(
            new NaiveCard(T("Sub-Second Precision (Precision = 2, VSync AnimationClock)")).Body(
                precisionCountdown
            )
        );
        page.Add(new NaiveCard(T("Custom Element Renderer (SetRender)")).Body(customCountdown));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveDataTable{TItem}"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for row selection notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDataTable(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("DataTable (NaiveDataTable<TItem>)"),
            T(
                "Mirrors n-data-table with checkbox/radio selection, multi-column priority sorting, filter popovers, custom RenderCell tags & actions, expandable detail rows, tree data, grouped headers, resizable/fixed columns, summary rows, loading overlay, and integrated NaivePagination."
            )
        );

        SongRow[] catalog =
        [
            new(1, "Wonderwall", "Morning Glory", "4:18", 96, "Britpop"),
            new(2, "Don't Look Back in Anger", "Morning Glory", "4:48", 98, "Britpop"),
            new(3, "Champagne Supernova", "Morning Glory", "7:27", 94, "Britpop"),
            new(4, "Norwegian Wood", "Rubber Soul", "2:05", 92, "Folk Rock"),
            new(5, "In My Life", "Rubber Soul", "2:27", 95, "Folk Rock"),
            new(6, "Come Together", "Abbey Road", "4:19", 97, "Rock"),
            new(7, "Here Comes The Sun", "Abbey Road", "3:05", 99, "Folk Rock"),
            new(8, "Something", "Abbey Road", "3:02", 95, "Rock"),
            new(9, "Drive My Car", "Rubber Soul", "2:25", 90, "Rock"),
            new(10, "Let It Be", "Let It Be", "4:03", 96, "Rock"),
            new(11, "Across The Universe", "Let It Be", "3:48", 93, "Folk Rock"),
            new(12, "Supersonic", "Definitely Maybe", "4:43", 91, "Britpop"),
        ];

        // 1. Full-featured DataTable (Selection + Expand + Multi-Sort + Filter + RenderCell + Summary + Pagination + Loading)
        NaiveText selectionStatus = new NaiveText(T("Checked rows: 0")).SetDepth(
            NaiveTypographyDepth.Depth3
        );

        NaiveDataTable<SongRow> mainTable = new NaiveDataTable<SongRow>()
            .Striped()
            .SetSelectionMode(NaiveDataTableSelectionMode.Multiple, r => r.No.ToString())
            .SetRowCheckDisabled(r => r.No == 3)
            .SetExpandable(r =>
            {
                StackPanel detail = new() { Orientation = Orientation.Vertical, Spacing = 4.0 };
                detail.Add(
                    new NaiveText(F("Track #{0}: {1} ({2})", r.No, r.Title, r.Length)).Strong()
                );
                detail.Add(
                    new NaiveText(
                        F("Album: {0} · Genre: {1} · Score: {2}/100", r.Album, T(r.Genre), r.Rating)
                    ).SetDepth(NaiveTypographyDepth.Depth3)
                );
                return detail;
            })
            .SetPagination(pageSize: 5, showSizePicker: true, pageSizes: [5, 10, 20])
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "no",
                    T("No."),
                    r => r.No.ToString(),
                    width: 68.0,
                    sortKeySelector: r => r.No
                ).SetSummary(_ => T("Summary"))
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "title",
                    T("Title"),
                    r => r.Title,
                    sortKeySelector: r => r.Title
                ).SetResizable(true)
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "genre",
                    T("Genre"),
                    (r, _) =>
                    {
                        NaiveStatus st = r.Genre switch
                        {
                            "Britpop" => NaiveStatus.Info,
                            "Folk Rock" => NaiveStatus.Success,
                            _ => NaiveStatus.Warning,
                        };
                        return new NaiveTag(T(r.Genre), st).SetSize(NaiveSize.Small).Round();
                    },
                    width: 118.0
                ).SetFilters(
                    [
                        new NaiveDataTableFilterOption(T("Britpop"), "Britpop"),
                        new NaiveDataTableFilterOption(T("Folk Rock"), "Folk Rock"),
                        new NaiveDataTableFilterOption(T("Rock"), "Rock"),
                    ],
                    (val, row) => row.Genre == val
                )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "album",
                    T("Album"),
                    r => r.Album,
                    sortKeySelector: r => r.Album
                ).SetSorter(r => r.Album, priority: 2)
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "rating",
                    T("Rating"),
                    r => $"{r.Rating} / 100",
                    width: 108.0,
                    alignment: TextAlignment.Right
                )
                    .SetSorter(r => r.Rating, priority: 1)
                    .SetSummary(rows =>
                        rows.Count == 0 ? "-" : F("Avg {0:0.0}", rows.Average(x => x.Rating))
                    )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "action",
                    T("Action"),
                    (r, _) =>
                    {
                        NaiveButton playBtn = new NaiveButton(T("Play"))
                            .Type(NaiveButtonType.Primary)
                            .Size(NaiveSize.Tiny)
                            .Secondary();
                        playBtn.Click += () =>
                            NaiveMessage.Success(owner, F("Playing {0}", r.Title));
                        return playBtn;
                    },
                    width: 82.0,
                    alignment: TextAlignment.Center
                )
            )
            .SetItems(catalog);

        mainTable.CheckedRowKeysChanged += keys =>
            selectionStatus.Text =
                keys.Count == 0
                    ? T("Checked rows: 0")
                    : F("Checked rows ({0}): #{1}", keys.Count, string.Join(", #", keys));

        WrapPanel toolbar = GalleryHelpers.CreateWrapRow(8.0);
        NaiveButton stripeToggle = new NaiveButton(T("Striped")).Size(NaiveSize.Small).Secondary();
        stripeToggle.Click += () => mainTable.IsStriped = !mainTable.IsStriped;
        NaiveButton vBorderToggle = new NaiveButton(T("SingleLine (Grid)")).Size(NaiveSize.Small);
        vBorderToggle.Click += () => mainTable.SingleLine = !mainTable.SingleLine;
        NaiveButton singleColToggle = new NaiveButton(T("SingleColumn")).Size(NaiveSize.Small);
        singleColToggle.Click += () => mainTable.SingleColumn = !mainTable.SingleColumn;
        NaiveButton loadingToggle = new NaiveButton(T("Toggle Loading"))
            .Size(NaiveSize.Small)
            .Dashed();
        loadingToggle.Click += () =>
            mainTable.SetLoading(!mainTable.Loading, T("Syncing tracks..."));
        NaiveButton clearFilterBtn = new NaiveButton(T("Clear Filters & Sorters")).Size(
            NaiveSize.Small
        );
        clearFilterBtn.Click += () =>
        {
            mainTable.ClearFilters();
            mainTable.ClearSorters();
        };
        toolbar.Add(stripeToggle);
        toolbar.Add(vBorderToggle);
        toolbar.Add(singleColToggle);
        toolbar.Add(loadingToggle);
        toolbar.Add(clearFilterBtn);

        StackPanel mainBody = GalleryHelpers.CreateVerticalStack(10.0);
        mainBody.Add(
            new NaiveText(
                T(
                    "Row #3 checkbox is disabled · Filter by Genre · Multi-sort Album + Rating · Expand rows with chevron · Resize Title column edge."
                )
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        mainBody.Add(toolbar);
        mainBody.Add(mainTable);
        mainBody.Add(selectionStatus);
        page.Add(
            new NaiveCard(
                T("Selection, Expand, Filter, Multi-Sort, RenderCell, Summary & Pagination")
            ).Body(mainBody)
        );

        // 2. Grouped Headers + Fixed Left/Right Columns + Sticky Header Vertical/Horizontal Scroll
        NaiveDataTable<SongRow> fixedTable = new NaiveDataTable<SongRow>()
            .SetBorders(bordered: true, singleLine: false, singleColumn: false)
            .SetScroll(maxHeight: 230.0, scrollX: 980.0)
            .SetRowBackground((r, _) => r.Rating >= 98 ? Color.FromArgb(20, 24, 160, 88) : null)
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "no",
                    T("No."),
                    r => r.No.ToString(),
                    width: 68.0
                ).SetFixed(NaiveDataTableFixedSide.Left)
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "title",
                    T("Title"),
                    r => r.Title,
                    width: 200.0
                ).SetFixed(NaiveDataTableFixedSide.Left)
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "release-meta",
                    T("Release Metadata"),
                    [
                        new NaiveTableColumn<SongRow>(
                            "album",
                            T("Album"),
                            r => r.Album,
                            width: 190.0
                        ),
                        new NaiveTableColumn<SongRow>(
                            "genre",
                            T("Genre"),
                            r => T(r.Genre),
                            width: 140.0
                        ),
                        new NaiveTableColumn<SongRow>(
                            "length",
                            T("Length"),
                            r => r.Length,
                            width: 110.0,
                            alignment: TextAlignment.Right
                        ),
                    ]
                )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "notes",
                    T("Catalog Notes"),
                    r => F("Remastered Studio Edition · {0}", r.Album),
                    width: 240.0
                )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "rating",
                    T("Rating"),
                    r => F("{0} pts", r.Rating),
                    width: 100.0,
                    alignment: TextAlignment.Right
                ).SetFixed(NaiveDataTableFixedSide.Right)
            )
            .SetItems(catalog);

        page.Add(
            new NaiveCard(
                T("Grouped Headers, Fixed Left/Right Columns & Sticky Scroll (MaxHeight + ScrollX)")
            ).Body(fixedTable)
        );

        // 3. Tree Data Table
        SongRow[] treeItems =
        [
            new(
                100,
                T("Morning Glory (Album)"),
                "Oasis",
                "50:06",
                97,
                "Britpop",
                [
                    new(101, "Wonderwall", T("Track 03"), "4:18", 96, "Britpop"),
                    new(102, "Don't Look Back in Anger", T("Track 04"), "4:48", 98, "Britpop"),
                ]
            ),
            new(
                200,
                T("Abbey Road (Album)"),
                "The Beatles",
                "47:23",
                98,
                "Rock",
                [
                    new(201, "Come Together", T("Side A · 01"), "4:19", 97, "Rock"),
                    new(202, "Here Comes The Sun", T("Side B · 01"), "3:05", 99, "Folk Rock"),
                ]
            ),
        ];

        NaiveDataTable<SongRow> treeTable = new NaiveDataTable<SongRow>()
            .SetRowKey(r => r.No.ToString())
            .SetTreeData(r => r.Children, indent: 18.0)
            .SetSize(NaiveSize.Small)
            .AddColumn(new NaiveTableColumn<SongRow>("title", T("Title"), r => r.Title))
            .AddColumn(
                new NaiveTableColumn<SongRow>("album", T("Details"), r => r.Album, width: 160.0)
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "length",
                    T("Length"),
                    r => r.Length,
                    width: 90.0,
                    alignment: TextAlignment.Right
                )
            )
            .SetItems(treeItems)
            .SetExpandedRowKeys(["100"]);

        WrapPanel treeActions = GalleryHelpers.CreateWrapRow(8.0);
        NaiveButton expandAllBtn = new NaiveButton(T("Expand All"))
            .Size(NaiveSize.Small)
            .Secondary();
        expandAllBtn.Click += () => treeTable.ExpandAll();
        NaiveButton collapseAllBtn = new NaiveButton(T("Collapse All")).Size(NaiveSize.Small);
        collapseAllBtn.Click += () => treeTable.CollapseAll();
        treeActions.Add(expandAllBtn);
        treeActions.Add(collapseAllBtn);

        StackPanel treeBody = GalleryHelpers.CreateVerticalStack(10.0);
        treeBody.Add(treeActions);
        treeBody.Add(treeTable);
        page.Add(new NaiveCard(T("Tree Data (ChildrenSelector) & Small Size")).Body(treeBody));

        // 4. Big Data Showcase (10,000 Rows with O(log N) Viewport Culling)
        string[] regions = ["us-east-1", "eu-west-1", "ap-northeast-1", "us-west-2"];
        static List<TelemetryRow> GenerateBigData(int count, string[] regionPool)
        {
            List<TelemetryRow> list = new(count);
            for (int i = 1; i <= count; i++)
            {
                string region = regionPool[(i - 1) % regionPool.Length];
                double cpu = Math.Round(12.0 + ((i * 37) % 850) * 0.1, 1);
                int mem = 512 + ((i * 193) % 15872);
                double latency = Math.Round(4.5 + ((i * 53) % 1800) * 0.1, 1);
                list.Add(new TelemetryRow(i, $"node-{region}-{i:D5}", region, cpu, mem, latency));
            }

            return list;
        }

        NaiveText bigDataStats = new NaiveText(
            T(
                "Loaded 10,000 rows · Viewport-culled rendering draws only ~7 visible rows per scroll frame."
            )
        ).SetDepth(NaiveTypographyDepth.Depth3);

        NaiveDataTable<TelemetryRow> bigDataTable = new NaiveDataTable<TelemetryRow>()
            .Striped()
            .SetSize(NaiveSize.Small)
            .SetScroll(maxHeight: 280.0)
            .AddColumn(
                new NaiveTableColumn<TelemetryRow>(
                    "id",
                    T("ID"),
                    r => r.Id.ToString(),
                    width: 82.0,
                    sortKeySelector: r => r.Id
                ).SetSummary(_ => T("Total"))
            )
            .AddColumn(
                new NaiveTableColumn<TelemetryRow>(
                    "node",
                    T("Cluster Node"),
                    r => r.Node,
                    sortKeySelector: r => r.Node
                ).SetSummary(rows => F("{0:N0} rows", rows.Count))
            )
            .AddColumn(
                new NaiveTableColumn<TelemetryRow>(
                    "region",
                    T("Region"),
                    r => r.Region,
                    width: 136.0
                ).SetFilters(
                    [
                        new NaiveDataTableFilterOption("us-east-1", "us-east-1"),
                        new NaiveDataTableFilterOption("eu-west-1", "eu-west-1"),
                        new NaiveDataTableFilterOption("ap-northeast-1", "ap-northeast-1"),
                        new NaiveDataTableFilterOption("us-west-2", "us-west-2"),
                    ],
                    (v, r) => r.Region == v
                )
            )
            .AddColumn(
                new NaiveTableColumn<TelemetryRow>(
                    "cpu",
                    T("CPU %"),
                    r => $"{r.CpuPercent:0.0}%",
                    width: 108.0,
                    sortKeySelector: r => r.CpuPercent,
                    alignment: TextAlignment.Right
                ).SetSummary(rows =>
                    rows.Count == 0 ? "-" : F("Avg {0:0.0}%", rows.Average(x => x.CpuPercent))
                )
            )
            .AddColumn(
                new NaiveTableColumn<TelemetryRow>(
                    "mem",
                    T("Memory"),
                    r => $"{r.MemoryMb:N0} MB",
                    width: 112.0,
                    sortKeySelector: r => r.MemoryMb,
                    alignment: TextAlignment.Right
                )
            )
            .AddColumn(
                new NaiveTableColumn<TelemetryRow>(
                    "latency",
                    T("P95 Latency"),
                    r => $"{r.LatencyMs:0.0} ms",
                    width: 112.0,
                    sortKeySelector: r => r.LatencyMs,
                    alignment: TextAlignment.Right
                )
            )
            .SetItems(GenerateBigData(10_000, regions));

        WrapPanel bigDataToolbar = GalleryHelpers.CreateWrapRow(8.0);
        foreach (int preset in new[] { 1_000, 10_000, 50_000 })
        {
            int count = preset;
            NaiveButton loadBtn = new NaiveButton(F("Load {0:N0} Rows", count))
                .Size(NaiveSize.Small)
                .Secondary();
            loadBtn.Click += () =>
            {
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                bigDataTable.SetItems(GenerateBigData(count, regions));
                sw.Stop();
                bigDataStats.Text = F(
                    "Loaded {0:N0} rows in {1} ms · Scroll wheel or drag scrollbar smoothly.",
                    count,
                    sw.ElapsedMilliseconds
                );
            };
            bigDataToolbar.Add(loadBtn);
        }

        StackPanel bigDataBody = GalleryHelpers.CreateVerticalStack(10.0);
        bigDataBody.Add(bigDataToolbar);
        bigDataBody.Add(bigDataTable);
        bigDataBody.Add(bigDataStats);
        page.Add(
            new NaiveCard(T("Big Data (10,000+ Rows · Viewport-Culled Virtual Scroll)")).Body(
                bigDataBody
            )
        );

        // 5. Simulated Remote Async Fetch (Remote = true, Pagination Locked During Loading)
        string[] customers =
        [
            "Acme Corp",
            "Northwind",
            "Contoso Labs",
            "Globex Cloud",
            "Initech Systems",
            "Stark Foundry",
        ];
        string[] orderStatuses = ["Paid", "Pending", "Shipped", "Refunded"];
        List<RemoteOrderRow> mockServerDb = new(128);
        for (int i = 1; i <= 128; i++)
        {
            mockServerDb.Add(
                new RemoteOrderRow(
                    $"ORD-{2026000 + i}",
                    customers[(i - 1) % customers.Length],
                    orderStatuses[(i - 1) % orderStatuses.Length],
                    Math.Round(49.50m + ((i * 73) % 940) + (i % 9) * 0.25m, 2),
                    $"2026-12-{1 + (i % 28):D2} {8 + (i % 12):D2}:{(i * 7) % 60:D2}"
                )
            );
        }

        NaiveText remoteLog = new NaiveText(
            T("Ready — click any page, sort, or filter to simulate a 600ms remote fetch.")
        ).SetDepth(NaiveTypographyDepth.Depth3);

        NaiveDataTable<RemoteOrderRow> remoteTable = new NaiveDataTable<RemoteOrderRow>()
            .Striped()
            .SetPagination(pageSize: 5, showSizePicker: true, pageSizes: [5, 10, 20]);
        remoteTable.Remote = true;
        remoteTable.RemoteItemCount = mockServerDb.Count;

        remoteTable
            .AddColumn(
                new NaiveTableColumn<RemoteOrderRow>(
                    "orderId",
                    T("Order ID"),
                    r => r.OrderId,
                    width: 142.0,
                    sortKeySelector: r => r.OrderId
                )
            )
            .AddColumn(
                new NaiveTableColumn<RemoteOrderRow>(
                    "customer",
                    T("Customer"),
                    r => r.Customer,
                    sortKeySelector: r => r.Customer
                )
            )
            .AddColumn(
                new NaiveTableColumn<RemoteOrderRow>(
                    "status",
                    T("Status"),
                    (r, _) =>
                    {
                        NaiveStatus st = r.Status switch
                        {
                            "Paid" => NaiveStatus.Success,
                            "Shipped" => NaiveStatus.Info,
                            "Pending" => NaiveStatus.Warning,
                            _ => NaiveStatus.Error,
                        };
                        return new NaiveTag(T(r.Status), st).SetSize(NaiveSize.Small).Round();
                    },
                    width: 112.0
                ).SetFilters(
                    [
                        new NaiveDataTableFilterOption(T("Paid"), "Paid"),
                        new NaiveDataTableFilterOption(T("Pending"), "Pending"),
                        new NaiveDataTableFilterOption(T("Shipped"), "Shipped"),
                        new NaiveDataTableFilterOption(T("Refunded"), "Refunded"),
                    ],
                    (v, r) => r.Status == v
                )
            )
            .AddColumn(
                new NaiveTableColumn<RemoteOrderRow>(
                    "amount",
                    T("Amount"),
                    r => $"${r.Amount:N2}",
                    width: 118.0,
                    sortKeySelector: r => r.Amount,
                    alignment: TextAlignment.Right
                )
            )
            .AddColumn(
                new NaiveTableColumn<RemoteOrderRow>(
                    "updated",
                    T("Updated At"),
                    r => r.UpdatedAt,
                    width: 156.0
                )
            );

        DispatcherTimer? remoteTimer = null;
        int remoteRequestSeq = 0;

        void QueryRemoteServer(int delayMs)
        {
            remoteTimer?.Stop();
            remoteTimer = null;

            int seq = ++remoteRequestSeq;
            int reqPage = remoteTable.Page;
            int reqSize = remoteTable.PageSize;
            string? sortCol = remoteTable.SortColumnKey;
            bool sortAsc = remoteTable.SortAscending;
            IReadOnlyCollection<string> statusFilter = remoteTable.GetColumnFilterValues("status");

            string sortDesc = string.IsNullOrEmpty(sortCol)
                ? "none"
                : $"{sortCol}:{(sortAsc ? "asc" : "desc")}";
            string filterDesc = statusFilter.Count == 0 ? "all" : string.Join(",", statusFilter);

            void ApplyResult()
            {
                if (seq != remoteRequestSeq)
                {
                    return;
                }

                IEnumerable<RemoteOrderRow> q = mockServerDb;
                if (statusFilter.Count > 0)
                {
                    HashSet<string> allowed = new(statusFilter, StringComparer.Ordinal);
                    q = q.Where(r => allowed.Contains(r.Status));
                }

                q = sortCol switch
                {
                    "orderId" => sortAsc
                        ? q.OrderBy(r => r.OrderId, StringComparer.Ordinal)
                        : q.OrderByDescending(r => r.OrderId, StringComparer.Ordinal),
                    "customer" => sortAsc
                        ? q.OrderBy(r => r.Customer, StringComparer.Ordinal)
                        : q.OrderByDescending(r => r.Customer, StringComparer.Ordinal),
                    "amount" => sortAsc
                        ? q.OrderBy(r => r.Amount)
                        : q.OrderByDescending(r => r.Amount),
                    _ => q,
                };

                List<RemoteOrderRow> filtered = q.ToList();
                int totalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)reqSize));
                int safePage = Math.Clamp(reqPage, 1, totalPages);
                List<RemoteOrderRow> slice = filtered
                    .Skip((safePage - 1) * reqSize)
                    .Take(reqSize)
                    .ToList();

                remoteTable.RemoteItemCount = filtered.Count;
                remoteTable.Page = safePage;
                remoteTable.SetItems(slice);
                remoteTable.SetLoading(false);
                remoteLog.Text = F(
                    "GET /api/orders?page={0}&size={1}&sort={2}&status={3} -> {4} rows ({5} total, {6}ms)",
                    safePage,
                    reqSize,
                    sortDesc,
                    filterDesc,
                    slice.Count,
                    filtered.Count,
                    delayMs
                );
            }

            if (delayMs <= 0 || !Application.IsRunning)
            {
                ApplyResult();
                return;
            }

            // Lock pagination & table interaction while simulated remote request is in flight.
            remoteTable.SetLoading(true, F("Fetching page {0}...", reqPage));
            remoteLog.Text = F(
                "Loading GET /api/orders?page={0}&size={1}&sort={2}&status={3} (pagination locked)...",
                reqPage,
                reqSize,
                sortDesc,
                filterDesc
            );

            DispatcherTimer timer = new(TimeSpan.FromMilliseconds(delayMs));
            timer.Tick += () =>
            {
                timer.Stop();
                if (ReferenceEquals(remoteTimer, timer))
                {
                    remoteTimer = null;
                }

                ApplyResult();
            };
            remoteTimer = timer;
            timer.Start();
        }

        remoteTable.PageChanged += _ => QueryRemoteServer(600);
        remoteTable.PageSizeChanged += _ => QueryRemoteServer(600);
        remoteTable.SortChanged += (_, _) => QueryRemoteServer(600);
        remoteTable.FilterChanged += (_, _) => QueryRemoteServer(600);
        owner.Closed += () => remoteTimer?.Stop();

        // Initial synchronous load so the showcase opens populated immediately.
        QueryRemoteServer(0);

        WrapPanel remoteToolbar = GalleryHelpers.CreateWrapRow(8.0);
        NaiveButton refreshBtn = new NaiveButton(T("Simulate Remote Fetch (600ms)"))
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small)
            .Secondary();
        refreshBtn.Click += () => QueryRemoteServer(600);
        NaiveButton slowBtn = new NaiveButton(T("Simulate Slow Fetch (1500ms)"))
            .Size(NaiveSize.Small)
            .Dashed();
        slowBtn.Click += () => QueryRemoteServer(1500);
        remoteToolbar.Add(refreshBtn);
        remoteToolbar.Add(slowBtn);

        StackPanel remoteBody = GalleryHelpers.CreateVerticalStack(10.0);
        remoteBody.Add(
            new NaiveText(
                T(
                    "Remote = true delegates paging, sorting, and filtering to the server. Pagination and page-size controls automatically disable while Loading = true."
                )
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        remoteBody.Add(remoteToolbar);
        remoteBody.Add(remoteTable);
        remoteBody.Add(remoteLog);
        page.Add(
            new NaiveCard(T("Simulated Remote Async Fetch (Pagination Locked While Loading)")).Body(
                remoteBody
            )
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveEmpty"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for extra action toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildEmpty(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Empty (NaiveEmpty)"),
            T(
                "Mirrors n-empty with four size tiers, pure-vector minimalist empty-tray icon, and #icon / #description / #extra slots."
            )
        );

        WrapPanel sizesRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 36.0,
            Padding = new Thickness(8, 12, 8, 12),
        };
        sizesRow.Add(new NaiveEmpty(T("Small Empty")).SetSize(NaiveEmptySize.Small));
        sizesRow.Add(new NaiveEmpty(T("Medium Empty")).SetSize(NaiveEmptySize.Medium));
        sizesRow.Add(new NaiveEmpty(T("Large Empty")).SetSize(NaiveEmptySize.Large));
        sizesRow.Add(new NaiveEmpty(T("Huge Empty")).SetSize(NaiveEmptySize.Huge));
        page.Add(new NaiveCard(T("Size Tiers (Small / Medium / Large / Huge)")).Body(sizesRow));

        NaiveButton findBtn = new NaiveButton(T("Explore Something New"))
            .Size(NaiveSize.Small)
            .Type(NaiveButtonType.Primary)
            .Secondary();
        findBtn.Click += () => NaiveMessage.Info(owner, T("Triggered NaiveEmpty extra action!"));

        NaiveEmpty customEmpty = new NaiveEmpty(T("No matching search results found"))
            .SetSize(NaiveEmptySize.Large)
            .SetIcon(NaiveIconKind.Search)
            .SetExtra(findBtn);
        page.Add(new NaiveCard(T("Custom Icon & #extra Action Slot")).Body(customEmpty));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveQrCode"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildQrCode()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("QR Code (NaiveQrCode)"),
            T(
                "Pure-C#, zero-dependency ISO/IEC 18004 QR encoder (Versions 1–40, UTF-8 byte mode, L/M/Q/H Reed-Solomon EC) with custom colors and center logos."
            )
        );

        // 1. Live editable payload & EC level switcher.
        NaiveQrCode liveQr = new("https://www.naiveui.com/", size: 136.0);
        NaiveInput qrInput = new NaiveInput(T("Enter text or URL to encode..."))
            .SetValue("https://www.naiveui.com/")
            .Clearable();
        qrInput.Width = 340.0;
        qrInput.ValueChanged += text => liveQr.Value = text;

        NaiveText qrMeta = new NaiveText(
            F(
                "Version {0} ({1}×{2} modules) — EC: {3}",
                liveQr.Version,
                liveQr.ModuleCount,
                liveQr.ModuleCount,
                liveQr.ErrorCorrectionLevel
            )
        ).SetDepth(NaiveTypographyDepth.Depth3);

        void UpdateQrMeta() =>
            qrMeta.Text =
                liveQr.Version > 0
                    ? F(
                        "Version {0} ({1}×{2} modules) — EC: {3}",
                        liveQr.Version,
                        liveQr.ModuleCount,
                        liveQr.ModuleCount,
                        liveQr.ErrorCorrectionLevel
                    )
                    : T("Empty payload");

        qrInput.ValueChanged += _ => UpdateQrMeta();

        NaiveButtonGroup ecGroup = new();
        foreach (
            NaiveQrCodeErrorCorrectionLevel level in Enum.GetValues<NaiveQrCodeErrorCorrectionLevel>()
        )
        {
            NaiveQrCodeErrorCorrectionLevel ec = level;
            NaiveButton ecBtn = new NaiveButton(ec.ToString()).Size(NaiveSize.Tiny).Secondary();
            ecBtn.Click += () =>
            {
                liveQr.ErrorCorrectionLevel = ec;
                UpdateQrMeta();
            };
            ecGroup.Add(ecBtn);
        }

        StackPanel controls = GalleryHelpers.CreateVerticalStack(10.0);
        controls.VerticalAlignment = VerticalAlignment.Center;
        controls.Add(qrInput);
        StackPanel ecRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        ecRow.Add(new NaiveText(T("Error Correction:")));
        ecRow.Add(ecGroup);
        controls.Add(ecRow);
        controls.Add(qrMeta);

        StackPanel liveRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 22.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        liveRow.Add(liveQr);
        liveRow.Add(controls);
        page.Add(new NaiveCard(T("Live Editable QR Code & Error Correction Levels")).Body(liveRow));

        // 2. Custom Colors, Center Vector Icon, Center Monogram & UTF-8 CJK.
        NaiveQrCode greenQr = new NaiveQrCode(
            "https://www.naiveui.com/zh-CN/components/qr-code",
            size: 120.0,
            NaiveQrCodeErrorCorrectionLevel.H
        )
            .SetColors(Color.FromHex("#18A058"), Color.FromHex("#F5F6F7"))
            .SetIcon(
                NaiveIconKind.Star,
                iconSize: 34.0,
                iconColor: Color.FromHex("#18A058"),
                backgroundColor: Color.FromHex("#FFFFFF"),
                borderRadius: 6.0
            );

        NaiveQrCode monogramQr = new NaiveQrCode(
            "MewUI.NaiveUI — NativeAOT QR Code",
            size: 120.0,
            NaiveQrCodeErrorCorrectionLevel.H
        )
            .SetColors(Color.FromHex("#2080F0"), Color.FromHex("#FFFFFF"))
            .SetIconText(
                "NU",
                iconSize: 34.0,
                textColor: Color.FromHex("#FFFFFF"),
                backgroundColor: Color.FromHex("#2080F0"),
                borderRadius: 6.0
            );

        NaiveQrCode utf8Qr = new NaiveQrCode("你好，NaiveUI!", size: 120.0)
            .SetPadding(10.0)
            .SetColors(Color.FromHex("#722ED1"), Color.FromHex("#F9F0FF"));

        WrapPanel variantsRow = GalleryHelpers.CreateWrapRow(24.0);
        variantsRow.Add(greenQr);
        variantsRow.Add(monogramQr);
        variantsRow.Add(utf8Qr);
        page.Add(
            new NaiveCard(T("Custom Colors, Center Icon, Monogram & UTF-8")).Body(variantsRow)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveStatistic"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildStatistic()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Statistic (NaiveStatistic)"),
            T(
                "Highlights key numeric metrics with prefix/suffix decorators and semantic accent colors."
            )
        );

        WrapPanel statsRow = GalleryHelpers.CreateWrapRow(36.0);
        statsRow.Add(new NaiveStatistic(T("Total Components"), "45+").SetSuffix(T("controls")));
        statsRow.Add(
            new NaiveStatistic(T("Active Subscribers"), "1,234,567")
                .SetPrefix("+")
                .SetStatus(NaiveStatus.Success)
        );
        statsRow.Add(
            new NaiveStatistic(T("Avg Startup"), "18.4").SetSuffix("ms").SetStatus(NaiveStatus.Info)
        );
        statsRow.Add(new NaiveStatistic(T("Build Warnings"), "0").SetStatus(NaiveStatus.Success));
        page.Add(new NaiveCard(T("Dashboard KPI Row")).Body(statsRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTimeline"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTimeline()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Timeline (NaiveTimeline)"),
            T("Displays chronological milestones with semantic status nodes and timestamps.")
        );

        NaiveTimeline timeline = new NaiveTimeline()
            .AddItem(
                T("Sketch Token Extraction"),
                T("Parsed 700 symbols and 86 vector icons into design/naive-tokens.json"),
                "08:30",
                NaiveStatus.Info
            )
            .AddItem(
                T("Core Theme & StyleSheet"),
                T("Implemented Light/Dark palettes, ThemeOverrides, and MewUI built-in skins"),
                "08:50",
                NaiveStatus.Success
            )
            .AddItem(
                T("Retained Surface Dark Switch"),
                T(
                    "Eliminated stale margins across retained frame surfaces during runtime theme toggles"
                ),
                "09:05",
                NaiveStatus.Warning
            )
            .AddItem(
                T("Extended Components Suite"),
                T("Added Slider, TreeSelect, Empty, Countdown, and zero-dependency QR Code"),
                "09:30",
                NaiveStatus.Success
            );
        page.Add(new NaiveCard(T("Vertical Semantic Timeline")).Body(timeline));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTree"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for node selection notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTree(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Tree (NaiveTree)"),
            T(
                "Hierarchical tree view supporting expand/collapse chevrons, cascading checkboxes, and disabled nodes."
            )
        );

        NaiveText treeStatus = new NaiveText(T("Checked nodes: 0")).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveTree tree = new NaiveTree()
            .Checkable()
            .SetNodes([
                new NaiveTreeNode(
                    "src",
                    "src/MewUI.NaiveUI",
                    [
                        new NaiveTreeNode(
                            "theme",
                            "Theme",
                            [
                                new NaiveTreeNode("palette", "NaivePalette.cs"),
                                new NaiveTreeNode("theme-cs", "NaiveTheme.cs"),
                                new NaiveTreeNode("sheet", "NaiveStyleSheetBuilder.cs"),
                            ]
                        ),
                        new NaiveTreeNode(
                            "controls",
                            "Controls",
                            [
                                new NaiveTreeNode("btn", "NaiveButton.cs"),
                                new NaiveTreeNode("table", "NaiveDataTable.cs"),
                                new NaiveTreeNode("tree", "NaiveTree.cs"),
                                new NaiveTreeNode("readonly", "Locked.cs", disabled: true),
                            ]
                        ),
                    ]
                ),
                new NaiveTreeNode(
                    "samples",
                    "samples/MewUI.NaiveUI.Gallery",
                    [
                        new NaiveTreeNode("prog", "Program.cs"),
                        new NaiveTreeNode("pages", "Pages/DataDisplayPages.cs"),
                    ]
                ),
            ])
            .ExpandAll();
        tree.CheckedKeysChanged += keys => treeStatus.Text = F("Checked nodes: {0}", keys.Count);
        tree.NodeSelected += node => NaiveMessage.Info(owner, F("Selected node: {0}", node.Label));

        WrapPanel treeActions = GalleryHelpers.CreateWrapRow();
        NaiveButton expandBtn = new NaiveButton(T("Expand All")).Size(NaiveSize.Small).Secondary();
        expandBtn.Click += () => tree.ExpandAll();
        NaiveButton collapseBtn = new NaiveButton(T("Collapse All")).Size(NaiveSize.Small);
        collapseBtn.Click += () => tree.CollapseAll();
        treeActions.Add(expandBtn);
        treeActions.Add(collapseBtn);

        StackPanel body = GalleryHelpers.CreateVerticalStack(10.0);
        body.Add(treeActions);
        body.Add(tree);
        body.Add(treeStatus);
        page.Add(new NaiveCard(T("Checkable Hierarchical Tree")).Body(body));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveWatermark"/> showcase page covering scoped, multi-line,
    /// cross-staggered, debug, vector icon, and fullscreen overlay watermarks.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for fullscreen overlay mounting and feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildWatermark(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Watermark (NaiveWatermark)"),
            T(
                "Mirrors n-watermark with scoped and fullscreen click-through overlays, multi-line text, cross staggering, tile/global rotation, vector icons, and debug grids."
            )
        );

        // 1. Basic scoped watermark wrapping interactive content
        StackPanel protectedDoc = GalleryHelpers.CreateVerticalStack(12.0);
        protectedDoc.Margin = new Thickness(12.0);
        protectedDoc.Add(new NaiveHeading(T("Confidential Q4 Architecture Review"), level: 4));
        protectedDoc.Add(
            new NaiveText(
                T(
                    "All controls underneath a NaiveWatermark remain 100% interactive — try clicking the button below. The tiled pattern is clipped cleanly to this card's bounds."
                )
            ).SetDepth(NaiveTypographyDepth.Depth2)
        );
        protectedDoc.Add(
            new NaiveAlert(
                T("Click-Through Verified"),
                T(
                    "Pointers pass directly through the tiled watermark to underlying inputs, tables, and buttons."
                ),
                NaiveStatus.Info
            )
        );
        protectedDoc.Add(
            GalleryHelpers.CreateActionButton(
                T("Click Beneath Watermark"),
                NaiveButtonType.Primary,
                secondary: true,
                () => NaiveMessage.Success(owner, T("Underlying button clicked cleanly!"))
            )
        );

        NaiveWatermark basicWatermark = new NaiveWatermark(T("NaiveUI Confidential"), protectedDoc)
            .SetCross(true)
            .SetRotate(-15.0)
            .SetTileSize(210.0, 110.0)
            .SetFont(fontSize: 15.0);
        page.Add(new NaiveCard(T("Basic Scoped Watermark (Click-Through)")).Body(basicWatermark));

        // 2. Multi-line text & text-align
        StackPanel multiLineHost = GalleryHelpers.CreateVerticalStack(10.0);
        StackPanel multiLineInner = GalleryHelpers.CreateVerticalStack(8.0);
        multiLineInner.Height = 190.0;
        multiLineInner.Margin = new Thickness(12.0);
        multiLineInner.Add(
            new NaiveText(
                T("Multi-line watermark separated by '\\n' with configurable TextAlign.")
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );

        NaiveWatermark multiLineWatermark = new NaiveWatermark(
            T("MewUI.NaiveUI\nInternal Preview\n2026-12-13"),
            multiLineInner
        )
            .SetCross(true)
            .SetRotate(-15.0)
            .SetTileSize(220.0, 130.0)
            .SetFont(fontSize: 13.0, lineHeight: 18.0, textAlign: TextAlignment.Center);

        WrapPanel alignRow = GalleryHelpers.CreateWrapRow();
        alignRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Align: Left"),
                NaiveButtonType.Default,
                secondary: false,
                () => multiLineWatermark.TextAlign = TextAlignment.Left
            )
        );
        alignRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Align: Center"),
                NaiveButtonType.Primary,
                secondary: true,
                () => multiLineWatermark.TextAlign = TextAlignment.Center
            )
        );
        alignRow.Add(
            GalleryHelpers.CreateActionButton(
                T("Align: Right"),
                NaiveButtonType.Default,
                secondary: false,
                () => multiLineWatermark.TextAlign = TextAlignment.Right
            )
        );

        multiLineHost.Add(alignRow);
        multiLineHost.Add(multiLineWatermark);
        page.Add(new NaiveCard(T("Multi-line Text & Alignment")).Body(multiLineHost));

        // 3. Interactive playground (Text, Cross, Debug, Rotate, GlobalRotate, FontSize)
        StackPanel playHost = GalleryHelpers.CreateVerticalStack(12.0);
        StackPanel playCanvas = GalleryHelpers.CreateVerticalStack(8.0);
        playCanvas.Height = 220.0;
        playCanvas.Margin = new Thickness(12.0);
        playCanvas.Add(
            new NaiveText(
                T(
                    "Adjust the controls above to live-update rotation, cross-stagger, font size, and debug tile borders."
                )
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );

        NaiveWatermark liveWatermark = new NaiveWatermark(T("Top Secret · MewUI"), playCanvas)
            .SetCross(true)
            .SetRotate(-18.0)
            .SetTileSize(210.0, 110.0)
            .SetFont(fontSize: 15.0);

        NaiveInput wmTextInput = new NaiveInput(T("Watermark text"))
        {
            Value = T("Top Secret · MewUI"),
            Width = 220.0,
        };
        wmTextInput.ValueChanged += txt => liveWatermark.Text = txt;

        NaiveSwitch crossSwitch = new() { IsChecked = true };
        crossSwitch.CheckedChanged += v => liveWatermark.Cross = v;
        NaiveSwitch debugSwitch = new() { IsChecked = false };
        debugSwitch.CheckedChanged += v => liveWatermark.Debug = v;

        WrapPanel toggleRow = GalleryHelpers.CreateWrapRow(14.0);
        toggleRow.Add(wmTextInput);
        toggleRow.Add(new NaiveText(T("Cross:")));
        toggleRow.Add(crossSwitch);
        toggleRow.Add(new NaiveText(T("Debug Grid:")));
        toggleRow.Add(debugSwitch);

        NaiveText rotateLabel = new NaiveText(F("Rotate: {0:0}°", -18.0)).SetDepth(
            NaiveTypographyDepth.Depth2
        );
        NaiveSlider rotateSlider = new()
        {
            Minimum = -45.0,
            Maximum = 45.0,
            Step = 1.0,
            Value = -18.0,
            Width = 180.0,
        };
        rotateSlider.ValueChanged += v =>
        {
            liveWatermark.Rotate = v;
            rotateLabel.Text = F("Rotate: {0:0}°", v);
        };

        NaiveText globalRotateLabel = new NaiveText(F("GlobalRotate: {0:0}°", 0.0)).SetDepth(
            NaiveTypographyDepth.Depth2
        );
        NaiveSlider globalRotateSlider = new()
        {
            Minimum = -45.0,
            Maximum = 45.0,
            Step = 1.0,
            Value = 0.0,
            Width = 180.0,
        };
        globalRotateSlider.ValueChanged += v =>
        {
            liveWatermark.GlobalRotate = v;
            globalRotateLabel.Text = F("GlobalRotate: {0:0}°", v);
        };

        WrapPanel sliderRow = GalleryHelpers.CreateWrapRow(14.0);
        sliderRow.Add(rotateLabel);
        sliderRow.Add(rotateSlider);
        sliderRow.Add(globalRotateLabel);
        sliderRow.Add(globalRotateSlider);

        playHost.Add(toggleRow);
        playHost.Add(sliderRow);
        playHost.Add(liveWatermark);
        page.Add(
            new NaiveCard(T("Interactive Playground (Cross, Rotate, GlobalRotate & Debug)")).Body(
                playHost
            )
        );

        // 4. Fullscreen overlay toggle
        StackPanel fullscreenBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveWatermark fullscreenWatermark = new NaiveWatermark(T("NaiveUI Fullscreen Watermark"))
            .SetCross(true)
            .SetRotate(-18.0)
            .SetTileSize(260.0, 150.0)
            .SetFont(fontSize: 16.0)
            .SetShow(false)
            .SetFullscreen(true, owner);

        NaiveSwitch fullscreenSwitch = new() { IsChecked = false };
        fullscreenSwitch.CheckedChanged += enabled =>
        {
            fullscreenWatermark.Show = enabled;
            NaiveMessage.Info(
                owner,
                enabled ? T("Fullscreen watermark enabled") : T("Fullscreen watermark disabled")
            );
        };

        WrapPanel fsRow = GalleryHelpers.CreateWrapRow(12.0);
        fsRow.Add(new NaiveText(T("Enable Fullscreen Watermark:")));
        fsRow.Add(fullscreenSwitch);
        fullscreenBody.Add(fsRow);
        fullscreenBody.Add(
            new NaiveText(
                T(
                    "Mounts a click-through overlay in Window.OverlayLayer and automatically cleans up when toggled off or when leaving this page."
                )
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        fullscreenBody.Add(fullscreenWatermark);
        page.Add(new NaiveCard(T("Fullscreen Watermark")).Body(fullscreenBody));

        // 5. Vector icon & branded custom color watermark
        StackPanel iconCanvas = GalleryHelpers.CreateVerticalStack(8.0);
        iconCanvas.Height = 180.0;
        iconCanvas.Margin = new Thickness(12.0);
        iconCanvas.Add(
            new NaiveText(
                T(
                    "Vector icons from NaiveIcons can be tiled standalone or paired with text at any DPI."
                )
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );

        NaiveWatermark iconWatermark = new NaiveWatermark(T("NaiveUI Pro"), iconCanvas)
            .SetIcon(NaiveIconKind.Star, size: 18.0, opacity: 0.9)
            .SetCross(true)
            .SetRotate(-15.0)
            .SetTileSize(210.0, 110.0)
            .SetFont(
                fontSize: 14.0,
                fontWeight: FontWeight.Medium,
                fontStyle: FontStyle.Italic,
                fontColor: Color.FromArgb(64, 24, 160, 88)
            );
        page.Add(new NaiveCard(T("Vector Icon, Italic Style & Custom Tint")).Body(iconWatermark));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveImage"/> and <see cref="NaiveImageGroup"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for preview event toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildImage(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Image (NaiveImage & NaiveImageGroup)"),
            T(
                "Mirrors n-image and n-image-group with object-fit modes, rounded corners, error fallbacks, and an interactive fullscreen lightbox preview (zoom, rotate, flip, pan, and gallery navigation)."
            )
        );

        ImageSource auroraArt = CreateProceduralArtwork(
            320,
            200,
            Color.FromHex("#18A058"),
            Color.FromHex("#2080F0"),
            Color.FromHex("#63E2B7")
        );
        ImageSource sunsetArt = CreateProceduralArtwork(
            320,
            200,
            Color.FromHex("#D03050"),
            Color.FromHex("#FA8C16"),
            Color.FromHex("#FFD666")
        );
        ImageSource twilightArt = CreateProceduralArtwork(
            320,
            200,
            Color.FromHex("#722ED1"),
            Color.FromHex("#13C2C2"),
            Color.FromHex("#95DE64")
        );
        ImageSource fallbackArt = CreateProceduralArtwork(
            200,
            140,
            Color.FromHex("#6B7280"),
            Color.FromHex("#9CA3AF"),
            Color.FromHex("#E5E7EB")
        );

        // 1. Basic & Preview Lightbox
        WrapPanel basicRow = GalleryHelpers.CreateWrapRow(16.0);
        NaiveImage basicImg = new NaiveImage(auroraArt, 180.0, 120.0)
            .SetFit(NaiveImageFit.Cover)
            .SetCornerRadius(6.0)
            .SetAlt(T("Aurora Landscape (Click to Preview)"))
            .SetShowToolbar(true, showTooltip: true);
        basicImg.PreviewOpened += () =>
            NaiveMessage.Info(
                owner,
                T("Opened lightbox — scroll to zoom, drag to pan, Esc to close")
            );

        NaiveImage noPreviewImg = new NaiveImage(sunsetArt, 180.0, 120.0)
            .SetFit(NaiveImageFit.Cover)
            .SetCornerRadius(6.0)
            .SetPreviewDisabled(true)
            .SetAlt(T("Preview Disabled"));

        basicRow.Add(basicImg);
        basicRow.Add(noPreviewImg);
        page.Add(new NaiveCard(T("Basic Click-to-Preview & Preview Disabled")).Body(basicRow));

        // 2. NaiveImageGroup Gallery
        NaiveImageGroup galleryGroup = new NaiveImageGroup()
            .SetShowToolbar(true, showTooltip: true)
            .AddImage(
                new NaiveImage(auroraArt, 150.0, 100.0)
                    .SetFit(NaiveImageFit.Cover)
                    .SetCornerRadius(4.0)
                    .SetAlt(T("1 · Aurora Gradient"))
            )
            .AddImage(
                new NaiveImage(sunsetArt, 150.0, 100.0)
                    .SetFit(NaiveImageFit.Cover)
                    .SetCornerRadius(4.0)
                    .SetAlt(T("2 · Sunset Horizon"))
            )
            .AddImage(
                new NaiveImage(twilightArt, 150.0, 100.0)
                    .SetFit(NaiveImageFit.Cover)
                    .SetCornerRadius(4.0)
                    .SetAlt(T("3 · Twilight Prism"))
            );
        page.Add(
            new NaiveCard(T("Image Group (Click Any Thumbnail for Prev/Next Lightbox)")).Body(
                galleryGroup
            )
        );

        // 3. ObjectFit Modes
        WrapPanel fitRow = GalleryHelpers.CreateWrapRow(14.0);
        foreach (
            NaiveImageFit fit in new[]
            {
                NaiveImageFit.Contain,
                NaiveImageFit.Cover,
                NaiveImageFit.Fill,
                NaiveImageFit.ScaleDown,
            }
        )
        {
            StackPanel cell = GalleryHelpers.CreateVerticalStack(6.0);
            cell.Add(
                new NaiveImage(twilightArt, 130.0, 110.0)
                    .SetFit(fit)
                    .SetCornerRadius(4.0)
                    .SetAlt($"ObjectFit.{fit}")
            );
            cell.Add(new NaiveText(fit.ToString()).SetDepth(NaiveTypographyDepth.Depth3));
            fitRow.Add(cell);
        }

        page.Add(
            new NaiveCard(T("ObjectFit Modes (Contain / Cover / Fill / ScaleDown)")).Body(fitRow)
        );

        // 4. Error State & FallbackSource
        WrapPanel fallbackRow = GalleryHelpers.CreateWrapRow(16.0);
        NaiveImage brokenImg = new NaiveImage("__missing_asset__.png", 160.0, 110.0)
            .SetCornerRadius(6.0)
            .SetAlt(T("Broken Image"));
        NaiveImage recoveredImg = new NaiveImage("__missing_asset__.png", 160.0, 110.0)
            .SetFallbackSource(fallbackArt)
            .SetFit(NaiveImageFit.Cover)
            .SetCornerRadius(6.0)
            .SetAlt(T("Recovered via FallbackSource"));

        fallbackRow.Add(brokenImg);
        fallbackRow.Add(recoveredImg);
        page.Add(new NaiveCard(T("Load Error Placeholder & FallbackSource")).Body(fallbackRow));

        return page;
    }

    /// <summary>
    /// Generates a crisp procedural BGRA gradient + geometric circle artwork <see cref="ImageSource"/> for Gallery previews without shipping binary image assets.
    /// </summary>
    /// <param name="width">
    /// Bitmap pixel width.
    /// </param>
    /// <param name="height">
    /// Bitmap pixel height.
    /// </param>
    /// <param name="c1">
    /// Top-left gradient color.
    /// </param>
    /// <param name="c2">
    /// Bottom-right gradient color.
    /// </param>
    /// <param name="accent">
    /// Soft glowing orb accent color.
    /// </param>
    /// <returns>
    /// Decoded <see cref="ImageSource"/> ready for <see cref="NaiveImage"/>.
    /// </returns>
    private static ImageSource CreateProceduralArtwork(
        int width,
        int height,
        Color c1,
        Color c2,
        Color accent
    )
    {
        byte[] bgra = new byte[width * height * 4];
        double orbX = width * 0.72;
        double orbY = height * 0.34;
        double orbR = Math.Min(width, height) * 0.34;

        for (int y = 0; y < height; y++)
        {
            double ty = y / (double)Math.Max(1, height - 1);
            for (int x = 0; x < width; x++)
            {
                double tx = x / (double)Math.Max(1, width - 1);
                double t = (tx * 0.65 + ty * 0.35);

                double r = c1.R + (c2.R - c1.R) * t;
                double g = c1.G + (c2.G - c1.G) * t;
                double b = c1.B + (c2.B - c1.B) * t;

                // Soft glowing sun/orb highlight.
                double dx = x - orbX;
                double dy = y - orbY;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < orbR)
                {
                    double w = 1.0 - dist / orbR;
                    double blend = w * w * 0.75;
                    r = r + (accent.R - r) * blend;
                    g = g + (accent.G - g) * blend;
                    b = b + (accent.B - b) * blend;
                }

                // Layered translucent mountain silhouette near the bottom.
                double ridge =
                    height * 0.72
                    + Math.Sin(x * 0.032) * height * 0.09
                    + Math.Cos(x * 0.075) * height * 0.04;
                if (y > ridge)
                {
                    r *= 0.68;
                    g *= 0.68;
                    b *= 0.74;
                }

                int idx = (y * width + x) * 4;
                bgra[idx] = (byte)Math.Clamp(Math.Round(b), 0.0, 255.0);
                bgra[idx + 1] = (byte)Math.Clamp(Math.Round(g), 0.0, 255.0);
                bgra[idx + 2] = (byte)Math.Clamp(Math.Round(r), 0.0, 255.0);
                bgra[idx + 3] = 255;
            }
        }

        return ImageSource.FromBgraPixels(width, height, bgra, hasAlpha: false);
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveList"/>, <see cref="NaiveListItem"/>, and <see cref="NaiveThing"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for click feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildList(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("List (NaiveList, NaiveListItem & NaiveThing)"),
            T(
                "Mirrors n-list and n-thing with bordered cards, header/footer slots, hoverable & clickable rows, prefix/suffix slots, and indented rich content."
            )
        );

        // 1. Bordered list with Header, Footer, Prefix & Suffix
        NaiveList basicList = new NaiveList()
            .SetBordered(true)
            .SetHeader(T("Release Checklist"))
            .SetFooter(T("3 items · Updated just now"))
            .AddItem(
                new NaiveThing(
                    T("NativeAOT & Trimming"),
                    T("Zero runtime reflection across net8.0 and net10.0")
                ),
                prefix: new NaiveTag(T("Core"), NaiveStatus.Primary).SetSize(NaiveSize.Small),
                suffix: new NaiveButton(T("Inspect")).Size(NaiveSize.Small).Secondary()
            )
            .AddItem(
                new NaiveThing(
                    T("Direct2D & Skia Rendering"),
                    T("Hardware-accelerated vector icons and VSync AnimationClock")
                ),
                prefix: new NaiveTag(T("GFX"), NaiveStatus.Info).SetSize(NaiveSize.Small),
                suffix: new NaiveButton(T("Inspect")).Size(NaiveSize.Small).Secondary()
            )
            .AddItem(
                new NaiveThing(
                    T("Light & Dark Palettes"),
                    T("Dynamic ThemeOverrides and live accent switching")
                ),
                prefix: new NaiveTag(T("Theme"), NaiveStatus.Success).SetSize(NaiveSize.Small),
                suffix: new NaiveButton(T("Inspect")).Size(NaiveSize.Small).Secondary()
            );
        page.Add(
            new NaiveCard(T("Bordered List with Header, Footer, Prefix & Suffix")).Body(basicList)
        );

        // 2. Hoverable & Clickable list with NaiveThing (Avatar + ContentIndented + Tags + Footer)
        NaiveList interactiveList = new NaiveList()
            .SetBordered(true)
            .SetHoverable(true)
            .SetClickable(true);

        (string Name, string Role, string Bio, string TagLabel, NaiveStatus Status)[] rows =
        [
            (
                "Lin Wei",
                T("Design Systems"),
                T("Maintains Sketch design token extraction and NaiveUI Light/Dark parity."),
                T("Maintainer"),
                NaiveStatus.Success
            ),
            (
                "Alex Rivera",
                T("Rendering & Motion"),
                T("Owns VSync AnimationClock transitions and retained-surface repaint guards."),
                T("Core"),
                NaiveStatus.Info
            ),
            (
                "Hana Sato",
                T("Accessibility & QA"),
                T("Verifies keyboard navigation, DPI scaling, and headless xUnit coverage."),
                T("QA"),
                NaiveStatus.Warning
            ),
        ];

        foreach (
            (string name, string role, string bio, string tagLabel, NaiveStatus status) in rows
        )
        {
            NaiveThing thing = new NaiveThing(
                name,
                role,
                new NaiveText(bio).SetDepth(NaiveTypographyDepth.Depth2)
            )
                .SetAvatar(new NaiveAvatar(name[..1]).SetSize(NaiveSize.Medium))
                .SetHeaderExtra(new NaiveTag(tagLabel, status).SetSize(NaiveSize.Small))
                .SetContentIndented(true);
            interactiveList.AddItem(thing);
        }

        interactiveList.ItemClicked += (idx, _) =>
            NaiveMessage.Info(owner, F("Clicked list row #{0}: {1}", idx + 1, rows[idx].Name));

        page.Add(
            new NaiveCard(T("Hoverable & Clickable List with Indented NaiveThing")).Body(
                interactiveList
            )
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveNumberAnimation"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for completion toast notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildNumberAnimation(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Number Animation (NaiveNumberAnimation)"),
            T(
                "Mirrors n-number-animation with VSync smooth numeric interpolation, decimal precision, thousands separators, affixes, and manual Play/Reset controls."
            )
        );

        // 1. Basic animated counter with Play / Reset
        StackPanel basicBody = GalleryHelpers.CreateVerticalStack(12.0);
        NaiveNumberAnimation basicAnim = new NaiveNumberAnimation(0.0, 12039.0, durationMs: 2200.0)
            .SetShowSeparator(true)
            .SetStatus(NaiveStatus.Primary);
        basicAnim.TextFontSize = 32.0;
        basicAnim.Finished += () => NaiveMessage.Success(owner, T("Number animation finished!"));

        WrapPanel basicBtns = GalleryHelpers.CreateWrapRow();
        basicBtns.Add(
            GalleryHelpers.CreateActionButton(
                T("Play"),
                NaiveButtonType.Primary,
                secondary: true,
                () => basicAnim.Play()
            )
        );
        basicBtns.Add(
            GalleryHelpers.CreateActionButton(
                T("Reset"),
                NaiveButtonType.Default,
                secondary: false,
                () => basicAnim.Reset()
            )
        );
        basicBody.Add(
            new NaiveText(T("Monthly Active Desktop Users")).SetDepth(NaiveTypographyDepth.Depth3)
        );
        basicBody.Add(basicAnim);
        basicBody.Add(basicBtns);
        page.Add(new NaiveCard(T("Basic & Manual Playback")).Body(basicBody));

        // 2. Precision, Separator & Semantic Affixes
        WrapPanel metricRow = GalleryHelpers.CreateWrapRow(28.0);
        NaiveNumberAnimation revAnim = new NaiveNumberAnimation(0.0, 98456.75, durationMs: 2600.0)
            .SetPrecision(2)
            .SetShowSeparator(true)
            .SetAffixes("$", " USD")
            .SetStatus(NaiveStatus.Success);

        NaiveNumberAnimation uptimeAnim = new NaiveNumberAnimation(90.0, 99.985, durationMs: 1800.0)
            .SetPrecision(3)
            .SetAffixes(suffix: "%")
            .SetStatus(NaiveStatus.Info);

        NaiveNumberAnimation latencyAnim = new NaiveNumberAnimation(120.0, 14.2, durationMs: 1600.0)
            .SetPrecision(1)
            .SetAffixes(suffix: " ms")
            .SetStatus(NaiveStatus.Warning);

        StackPanel m1 = GalleryHelpers.CreateVerticalStack(4.0);
        m1.Add(new NaiveText(T("Quarterly Revenue")).SetDepth(NaiveTypographyDepth.Depth3));
        m1.Add(revAnim);

        StackPanel m2 = GalleryHelpers.CreateVerticalStack(4.0);
        m2.Add(new NaiveText(T("Service Uptime")).SetDepth(NaiveTypographyDepth.Depth3));
        m2.Add(uptimeAnim);

        StackPanel m3 = GalleryHelpers.CreateVerticalStack(4.0);
        m3.Add(new NaiveText(T("P99 Frame Latency")).SetDepth(NaiveTypographyDepth.Depth3));
        m3.Add(latencyAnim);

        metricRow.Add(m1);
        metricRow.Add(m2);
        metricRow.Add(m3);

        StackPanel precisionCardBody = GalleryHelpers.CreateVerticalStack(12.0);
        precisionCardBody.Add(metricRow);
        precisionCardBody.Add(
            GalleryHelpers.CreateActionButton(
                T("Replay All Metrics"),
                NaiveButtonType.Info,
                secondary: true,
                () =>
                {
                    revAnim.Play();
                    uptimeAnim.Play();
                    latencyAnim.Play();
                }
            )
        );
        page.Add(new NaiveCard(T("Precision, Separators & Affixes")).Body(precisionCardBody));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveHighlight"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildHighlight()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Highlight (NaiveHighlight)"),
            T(
                "Mirrors n-highlight with multi-pattern substring or regex matching, case-sensitivity toggle, and customizable highlight pill styles."
            )
        );

        // 1. Basic multi-keyword highlight
        NaiveHighlight basicHighlight = new(
            T(
                "MewUI.NaiveUI brings NaiveUI's clean Light and Dark design system to native .NET desktop apps with NativeAOT and zero reflection."
            ),
            T("NaiveUI"),
            T("NativeAOT"),
            T("Light"),
            T("Dark")
        );
        page.Add(new NaiveCard(T("Basic Multi-Pattern Highlight")).Body(basicHighlight));

        // 2. Interactive live search & case-sensitivity toggle
        StackPanel liveBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveHighlight liveHighlight = new(
            T(
                "In NativeAOT desktop apps, NaiveHighlight wraps prose cleanly across lines and highlights every keyword match in real time (NaiveUI / naiveui)."
            ),
            T("Naive")
        );
        NaiveInput queryInput = new NaiveInput(T("Type comma-separated keywords..."))
        {
            Value = T("Naive, desktop"),
            Width = 280.0,
        };
        NaiveSwitch caseSwitch = new() { IsChecked = false };

        void UpdateLivePatterns()
        {
            string[] tokens = (queryInput.Value ?? string.Empty).Split(
                ',',
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
            );
            liveHighlight.Patterns = tokens;
            liveHighlight.CaseSensitive = caseSwitch.IsChecked;
        }

        queryInput.ValueChanged += _ => UpdateLivePatterns();
        caseSwitch.CheckedChanged += _ => UpdateLivePatterns();
        UpdateLivePatterns();

        WrapPanel controls = GalleryHelpers.CreateWrapRow(12.0);
        controls.Add(queryInput);
        controls.Add(new NaiveText(T("Case Sensitive:")));
        controls.Add(caseSwitch);

        liveBody.Add(controls);
        liveBody.Add(liveHighlight);
        page.Add(new NaiveCard(T("Live Search & Case Sensitivity")).Body(liveBody));

        // 3. Custom highlight pill styling & Regex mode (AutoEscape = false)
        StackPanel styledBody = GalleryHelpers.CreateVerticalStack(12.0);
        NaiveHighlight customStyleHighlight = new NaiveHighlight(
            T("Build succeeded in 1.24s — 95 passed, 0 failed across net8.0 and net10.0."),
            T("1.24s"),
            T("95 passed"),
            T("net10.0")
        ).SetHighlightStyle(
            background: Color.FromHex("#18A058"),
            foreground: Color.FromRgb(255, 255, 255),
            cornerRadius: 4.0,
            fontWeight: FontWeight.SemiBold
        );

        NaiveHighlight regexHighlight = new NaiveHighlight(
            T(
                "Release tags: v0.22.1, v1.4.0, and v2.0.0-preview (matched via regex AutoEscape = false)."
            ),
            @"v\d+\.\d+\.\d+(?:-[a-z0-9]+)?"
        )
            .SetAutoEscape(false)
            .SetHighlightStyle(
                background: Color.FromArgb(64, 240, 160, 32),
                cornerRadius: 3.0,
                fontWeight: FontWeight.Medium
            );

        styledBody.Add(customStyleHighlight);
        styledBody.Add(regexHighlight);
        page.Add(
            new NaiveCard(T("Custom Pill Style & Regex Mode (AutoEscape = false)")).Body(styledBody)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveHeatmap"/> contribution calendar showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for cell click toast notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildHeatmap(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Heatmap (NaiveHeatmap)"),
            T(
                "Mirrors n-heatmap with 5 built-in Light/Dark color themes, custom active color ramps, configurable first day of week, hover tooltips, loading skeleton, and click events."
            )
        );

        DateOnly end = new(2026, 12, 13);
        DateOnly start = end.AddDays(-240);
        List<NaiveHeatmapDataPoint> sampleData = [];
        Random rng = new(20261213);
        for (DateOnly d = start; d <= end; d = d.AddDays(1))
        {
            double roll = rng.NextDouble();
            double? val = roll < 0.25 ? 0 : Math.Round(roll * roll * 16.0);
            sampleData.Add(new NaiveHeatmapDataPoint(d, val));
        }

        // 1. Basic Green Heatmap with interactive color theme & loading switcher
        StackPanel mainBody = GalleryHelpers.CreateVerticalStack(12.0);
        NaiveHeatmap mainHeatmap = new NaiveHeatmap()
            .SetDateRange(start, end)
            .SetData(sampleData)
            .SetColorTheme(NaiveHeatmapColorTheme.Green);
        mainHeatmap.FormatTooltip = pt =>
            F("{0:yyyy-MM-dd} · {1:0} commits", pt.Date, pt.Value ?? 0);
        mainHeatmap.CellClicked += pt =>
            NaiveMessage.Info(owner, F("{0:yyyy-MM-dd}: {1:0} commits", pt.Date, pt.Value ?? 0));

        WrapPanel themeBtns = GalleryHelpers.CreateWrapRow();
        foreach (
            NaiveHeatmapColorTheme theme in new[]
            {
                NaiveHeatmapColorTheme.Green,
                NaiveHeatmapColorTheme.Blue,
                NaiveHeatmapColorTheme.Orange,
                NaiveHeatmapColorTheme.Purple,
                NaiveHeatmapColorTheme.Red,
            }
        )
        {
            NaiveHeatmapColorTheme captured = theme;
            themeBtns.Add(
                GalleryHelpers.CreateActionButton(
                    T(captured.ToString()),
                    NaiveButtonType.Default,
                    secondary: false,
                    () =>
                    {
                        mainHeatmap.ActiveColors = null;
                        mainHeatmap.ColorTheme = captured;
                    }
                )
            );
        }

        NaiveSwitch loadingSwitch = new() { IsChecked = false };
        loadingSwitch.CheckedChanged += v => mainHeatmap.Loading = v;
        themeBtns.Add(new NaiveText(T("Loading:")));
        themeBtns.Add(loadingSwitch);

        ScrollViewer mainScroll = new()
        {
            HorizontalScroll = ScrollMode.Auto,
            VerticalScroll = ScrollMode.Disabled,
            Content = mainHeatmap,
        };
        mainBody.Add(themeBtns);
        mainBody.Add(mainScroll);
        page.Add(
            new NaiveCard(T("Activity Calendar, Color Themes & Loading Skeleton")).Body(mainBody)
        );

        // 2. Sizes, Sunday-First & Custom ActiveColors
        StackPanel customBody = GalleryHelpers.CreateVerticalStack(12.0);
        DateOnly compactStart = end.AddDays(-139);
        NaiveHeatmap customHeatmap = new NaiveHeatmap()
            .SetDateRange(compactStart, end)
            .SetData(sampleData.Where(p => p.Date >= compactStart))
            .SetFirstDayOfWeek(DayOfWeek.Sunday)
            .SetSize(NaiveSize.Large)
            .SetActiveColors(
                Color.FromHex("#CFFAFE"),
                Color.FromHex("#67E8F9"),
                Color.FromHex("#06B6D4"),
                Color.FromHex("#0E7490")
            );
        ScrollViewer customScroll = new()
        {
            HorizontalScroll = ScrollMode.Auto,
            VerticalScroll = ScrollMode.Disabled,
            Content = customHeatmap,
        };
        customBody.Add(
            new NaiveText(
                T("Large 15px cells · FirstDayOfWeek = Sunday · Custom Cyan ActiveColors")
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        customBody.Add(customScroll);
        page.Add(
            new NaiveCard(T("Custom ActiveColors, Large Size & Sunday Start")).Body(customBody)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveCarousel"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildCarousel()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            T("Carousel (NaiveCarousel)"),
            T(
                "Mirrors n-carousel with Slide / Fade / Card effects, horizontal & vertical directions, multi-slide viewports, autoplay, drag/wheel/keyboard navigation, built-in arrows & dots, and custom #arrow/#dots slots."
            )
        );

        static Element MakeBannerSlide(string title, string subtitle, Color bg, NaiveIconKind icon)
        {
            StackPanel stack = new()
            {
                Orientation = Orientation.Vertical,
                Spacing = 6.0,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            stack.Add(
                new NaiveIcon(icon, 32.0)
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                }.SetColor(Color.FromHex("#FFFFFF"))
            );
            stack.Add(
                new TextBlock
                {
                    Text = title,
                    FontSize = 20.0,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = Color.FromHex("#FFFFFF"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                }
            );
            stack.Add(
                new TextBlock
                {
                    Text = subtitle,
                    FontSize = 13.0,
                    Foreground = Color.FromArgb(220, 255, 255, 255),
                    HorizontalAlignment = HorizontalAlignment.Center,
                }
            );

            return new Border
            {
                Background = bg,
                CornerRadius = 6.0,
                Padding = new Thickness(20),
                Child = stack,
            };
        }

        static Element[] BuildSampleSlides() =>
            [
                MakeBannerSlide(
                    T("01 · Alpine Forest"),
                    T("Hardware-accelerated Direct2D VSync transitions"),
                    Color.FromHex("#18A058"),
                    NaiveIconKind.Star
                ),
                MakeBannerSlide(
                    T("02 · Pacific Horizon"),
                    T("Drag, scroll wheel, keyboard arrows, or autoplay"),
                    Color.FromHex("#2080F0"),
                    NaiveIconKind.Sun
                ),
                MakeBannerSlide(
                    T("03 · Midnight Violet"),
                    T("Zero layout mutations during 60/120Hz animation"),
                    Color.FromHex("#722ED1"),
                    NaiveIconKind.Moon
                ),
                MakeBannerSlide(
                    T("04 · Sunset Amber"),
                    T("Seamless circular loop wrap-around across all effects"),
                    Color.FromHex("#D97706"),
                    NaiveIconKind.Calendar
                ),
            ];

        // 1. Interactive Playground (Effect / Direction / DotType / DotPlacement / Autoplay / Arrow)
        NaiveCarousel playground = new NaiveCarousel(BuildSampleSlides())
            .SetShowArrow(true)
            .SetDraggable(true)
            .SetKeyboard(true)
            .SetBorderRadius(6.0);
        playground.Height = 220.0;

        NaiveText indexLabel = new NaiveText(
            F("Active slide: {0} / {1}", 1, playground.Slides.Count)
        ).SetDepth(NaiveTypographyDepth.Depth3);
        playground.CurrentIndexChanged += (cur, _) =>
            indexLabel.Text = F("Active slide: {0} / {1}", cur + 1, playground.Slides.Count);

        WrapPanel effectRow = GalleryHelpers.CreateWrapRow(8.0);
        foreach (NaiveCarouselEffect eff in Enum.GetValues<NaiveCarouselEffect>())
        {
            NaiveCarouselEffect captured = eff;
            NaiveButton btn = new NaiveButton(F("Effect: {0}", T(captured.ToString()))).Size(
                NaiveSize.Small
            );
            btn.Click += () => playground.Effect = captured;
            effectRow.Add(btn);
        }

        foreach (NaiveCarouselDotType dt in Enum.GetValues<NaiveCarouselDotType>())
        {
            NaiveCarouselDotType captured = dt;
            NaiveButton btn = new NaiveButton(F("Dot: {0}", T(captured.ToString())))
                .Size(NaiveSize.Small)
                .Secondary();
            btn.Click += () => playground.DotType = captured;
            effectRow.Add(btn);
        }

        NaiveSwitch autoplaySwitch = new(false)
        {
            CheckedText = T("Autoplay"),
            UncheckedText = T("Manual"),
        };
        autoplaySwitch.CheckedChanged += on => playground.SetAutoplay(on, 2400);
        effectRow.Add(autoplaySwitch);

        StackPanel playgroundBody = GalleryHelpers.CreateVerticalStack(10.0);
        playgroundBody.Add(effectRow);
        playgroundBody.Add(playground);
        playgroundBody.Add(indexLabel);
        page.Add(
            new NaiveCard(T("Interactive Carousel (Slide / Fade / Card, Drag & Autoplay)")).Body(
                playgroundBody
            )
        );

        // 2. Card Effect (3D focus + clickable flanking side cards)
        NaiveCarousel cardCarousel = new NaiveCarousel(BuildSampleSlides())
            .SetEffect(NaiveCarouselEffect.Card)
            .SetShowArrow(true)
            .SetDraggable(true)
            .SetDotType(NaiveCarouselDotType.Line)
            .SetBorderRadius(6.0);
        cardCarousel.Height = 220.0;
        page.Add(new NaiveCard(T("Card Effect (Click Side Cards or Drag)")).Body(cardCarousel));

        // 3. Multi-Slide Viewport (SlidesPerView = 3, SpaceBetween = 16)
        NaiveCarousel multiCarousel = new NaiveCarousel(BuildSampleSlides())
            .SetSlidesPerView(3, spaceBetween: 16.0)
            .SetShowArrow(true)
            .SetDraggable(true)
            .SetBorderRadius(6.0);
        multiCarousel.Height = 180.0;
        page.Add(
            new NaiveCard(
                T("Multiple Slides Per View (SlidesPerView = 3, SpaceBetween = 16)")
            ).Body(multiCarousel)
        );

        // 4. Vertical Direction with Mousewheel & Right Line Dots
        NaiveCarousel verticalCarousel = new NaiveCarousel(BuildSampleSlides())
            .SetDirection(NaiveCarouselDirection.Vertical)
            .SetDotType(NaiveCarouselDotType.Line)
            .SetDotPlacement(NaiveCarouselDotPlacement.Right)
            .SetMousewheel(true)
            .SetShowArrow(true)
            .SetBorderRadius(6.0);
        verticalCarousel.Height = 200.0;
        page.Add(
            new NaiveCard(T("Vertical Carousel (Mousewheel + Right Line Dots)")).Body(
                verticalCarousel
            )
        );

        return page;
    }
}
