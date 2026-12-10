using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery;

/// <summary>
/// Builds interactive Phase 2 showcase pages (Navigation, Data Display, Data Table &amp; Tree, and Result Pages).
/// </summary>
internal static class GalleryPhase2Sections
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
    private sealed record SongRow(int No, string Title, string Album, string Length, int Rating);

    /// <summary>
    /// Builds the Navigation showcase featuring Breadcrumb, Tabs, Steps, and Pagination.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildNavigation(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Navigation", 2).PrefixBar());

        // Breadcrumb demo.
        NaiveBreadcrumb breadcrumb = new NaiveBreadcrumb()
            .AddItem("Home", NaiveIconKind.User)
            .AddItem("Components")
            .AddItem("Navigation")
            .AddItem("Breadcrumb");
        breadcrumb.ItemClicked += (item, _) =>
            NaiveMessage.Info(owner, $"Breadcrumb navigated to: {item.Label}");

        NaiveBreadcrumb customSep = new NaiveBreadcrumb()
            .SetSeparator(">")
            .AddItem("Workspace")
            .AddItem("MewUI.NaiveUI")
            .AddItem("Phase 2");

        StackPanel bcStack = new() { Orientation = Orientation.Vertical, Spacing = 8.0 };
        bcStack.Add(breadcrumb);
        bcStack.Add(customSep);
        page.Add(new NaiveCard("NaiveBreadcrumb").Body(bcStack));

        // Tabs demos (Line, Segment, Card + Closable).
        NaiveTabs lineTabs = new NaiveTabs()
            .SetType(NaiveTabType.Line)
            .AddTab(
                "oasis",
                "Oasis",
                new NaiveText("Wonderwall — Line style tabs with 2px emerald active indicator.")
            )
            .AddTab(
                "beatles",
                "The Beatles",
                new NaiveText("Hey Jude — Instant content switching with keyboard-friendly layout.")
            )
            .AddTab(
                "jay",
                "Jay Chou",
                new NaiveText("Fantasy — Matches NaiveUI Sketch 导航组件/标签页 specifications.")
            );

        NaiveTabs segmentTabs = new NaiveTabs()
            .SetType(NaiveTabType.Segment)
            .AddTab("daily", "Daily", new NaiveText("Daily metrics view."))
            .AddTab("weekly", "Weekly", new NaiveText("Weekly aggregate report."))
            .AddTab("monthly", "Monthly", new NaiveText("Monthly overview dashboard."));

        NaiveTabs cardTabs = new NaiveTabs()
            .SetType(NaiveTabType.Card)
            .Closable()
            .AddTab("tab1", "Document 1", new NaiveText("Closable card tab #1."))
            .AddTab("tab2", "Document 2", new NaiveText("Closable card tab #2."))
            .AddTab("tab3", "Pinned", new NaiveText("Non-closable pinned tab."), closable: false);
        cardTabs.TabClosed += (pane, _) => NaiveMessage.Warning(owner, $"Closed tab: {pane.Title}");

        StackPanel tabStack = new() { Orientation = Orientation.Vertical, Spacing = 16.0 };
        tabStack.Add(lineTabs);
        tabStack.Add(new NaiveDivider("Segment Tabs"));
        tabStack.Add(segmentTabs);
        tabStack.Add(new NaiveDivider("Closable Card Tabs"));
        tabStack.Add(cardTabs);
        page.Add(new NaiveCard("NaiveTabs (Line, Segment & Card)").Body(tabStack));

        // Interactive Steps demo.
        NaiveSteps steps = new NaiveSteps()
            .AddStep("Design Tokens", "Extract Sketch specs")
            .AddStep("Theme Engine", "Wire MewUI StyleSheet")
            .AddStep("Components", "Build NaiveUI controls")
            .AddStep("Publish", "Ship NativeAOT package")
            .SetCurrent(2, NaiveStepStatus.Process);

        WrapPanel stepControls = CreateWrapRow();
        NaiveButton prevBtn = new NaiveButton("Prev").Size(NaiveSize.Small);
        prevBtn.Click += () =>
            steps.SetCurrent(Math.Max(1, steps.Current - 1), NaiveStepStatus.Process);
        NaiveButton nextBtn = new NaiveButton("Next")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        nextBtn.Click += () =>
            steps.SetCurrent(
                Math.Min(steps.Items.Count + 1, steps.Current + 1),
                NaiveStepStatus.Process
            );
        NaiveButton errBtn = new NaiveButton("Mark Error")
            .Type(NaiveButtonType.Error)
            .Secondary()
            .Size(NaiveSize.Small);
        errBtn.Click += () => steps.SetCurrent(steps.Current, NaiveStepStatus.Error);
        stepControls.Add(prevBtn);
        stepControls.Add(nextBtn);
        stepControls.Add(errBtn);

        StackPanel stepStack = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };
        stepStack.Add(steps);
        stepStack.Add(stepControls);
        page.Add(new NaiveCard("NaiveSteps").Body(stepStack));

        // Pagination demo.
        NaiveText pageReadout = new NaiveText("Current Page: 1 / 20").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaivePagination pagination = new(1, 20);
        pagination.PageChanged += p =>
            pageReadout.Text = $"Current Page: {p} / {pagination.PageCount}";

        StackPanel pagerStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };
        pagerStack.Add(pagination);
        pagerStack.Add(pageReadout);
        page.Add(new NaiveCard("NaivePagination").Body(pagerStack));

        return page;
    }

    /// <summary>
    /// Builds the Data Display showcase featuring Statistic, Timeline, Badge, and Collapse.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDataDisplay()
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Data Display & Utilities", 2).PrefixBar());

        // Statistics dashboard row.
        WrapPanel statsRow = new() { Orientation = Orientation.Horizontal, Spacing = 36.0 };
        statsRow.Add(new NaiveStatistic("Total Components", "29").SetSuffix("controls"));
        statsRow.Add(
            new NaiveStatistic("Active Subscribers", "1,234,567")
                .SetPrefix("+")
                .SetStatus(NaiveStatus.Success)
        );
        statsRow.Add(
            new NaiveStatistic("Avg Startup", "18.4").SetSuffix("ms").SetStatus(NaiveStatus.Info)
        );
        statsRow.Add(new NaiveStatistic("Build Warnings", "0").SetStatus(NaiveStatus.Success));
        page.Add(new NaiveCard("NaiveStatistic").Body(statsRow));

        // Badges wrapping Avatars, Buttons, and standalone pills.
        WrapPanel badgeRow = new() { Orientation = Orientation.Horizontal, Spacing = 20.0 };
        badgeRow.Add(new NaiveBadge(5, new NaiveAvatar("NU").Colors(Color.FromHex("#18A058"))));
        badgeRow.Add(
            new NaiveBadge(
                128,
                new NaiveAvatar("MW").Round().Colors(Color.FromHex("#2080F0"))
            ).SetMax(99)
        );
        badgeRow.Add(new NaiveBadge(1, new NaiveButton("Inbox").Secondary()).Dot());
        badgeRow.Add(new NaiveBadge(9).SetStatus(NaiveStatus.Success));
        badgeRow.Add(new NaiveBadge(42).SetStatus(NaiveStatus.Warning));
        badgeRow.Add(new NaiveBadge(999).SetMax(99).SetStatus(NaiveStatus.Error));
        page.Add(new NaiveCard("NaiveBadge").Body(badgeRow));

        // Timeline.
        NaiveTimeline timeline = new NaiveTimeline()
            .AddItem(
                "Sketch Token Extraction",
                "Parsed 700 symbols and 86 vector icons into design/naive-tokens.json",
                "08:30",
                NaiveStatus.Info
            )
            .AddItem(
                "Phase 1 Core Library",
                "NaiveTheme Light/Dark engine, StyleSheet, General & Feedback components",
                "08:50",
                NaiveStatus.Success
            )
            .AddItem(
                "Runtime Theme Switching Fix",
                "Avoided mutating ThemeManager.Default* after Application startup",
                "09:05",
                NaiveStatus.Warning
            )
            .AddItem(
                "Phase 2 Navigation & Data Display",
                "Added Breadcrumb, Tabs, Steps, Pagination, Menu, DataTable, Tree, Result",
                "09:20",
                NaiveStatus.Success
            );
        page.Add(new NaiveCard("NaiveTimeline").Body(timeline));

        // Collapse (Accordion mode).
        NaiveCollapse collapse = new NaiveCollapse()
            .Accordion()
            .AddItem(
                "c1",
                "NativeAOT & Trimming Ready",
                new NaiveText(
                    "MewUI.NaiveUI uses zero runtime reflection and builds cleanly under IsAotCompatible and IsTrimmable."
                ),
                isExpanded: true,
                headerExtra: new NaiveTag("AOT", NaiveStatus.Success).SetSize(NaiveSize.Small)
            )
            .AddItem(
                "c2",
                "Cross-Platform Core Package",
                new NaiveText(
                    "The library depends exclusively on Aprillz.MewUI.Core so Windows, macOS, and Linux hosts choose their preferred backend."
                )
            )
            .AddItem(
                "c3",
                "Dynamic ThemeOverrides",
                new NaiveText(
                    "Override primary, semantic colors, corner radius, and font family at startup or live at runtime."
                )
            );
        page.Add(new NaiveCard("NaiveCollapse (Accordion Mode)").Body(collapse));

        return page;
    }

    /// <summary>
    /// Builds the Empty, Countdown, and QR Code Data Display showcase section.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDataWidgetsShowcase(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Empty, Countdown & QR Code", 2).PrefixBar());

        // NaiveEmpty showcase (sizes, custom icon, description, and extra button slot).
        WrapPanel emptySizesRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 36.0,
            Padding = new Thickness(8, 12, 8, 12),
        };
        emptySizesRow.Add(new NaiveEmpty("Small Empty").SetSize(NaiveEmptySize.Small));
        emptySizesRow.Add(new NaiveEmpty("Medium Empty").SetSize(NaiveEmptySize.Medium));
        emptySizesRow.Add(new NaiveEmpty("Large Empty").SetSize(NaiveEmptySize.Large));
        emptySizesRow.Add(new NaiveEmpty("Huge Empty").SetSize(NaiveEmptySize.Huge));

        NaiveButton findBtn = new NaiveButton("Explore Something New")
            .Size(NaiveSize.Small)
            .Type(NaiveButtonType.Primary)
            .Secondary();
        findBtn.Click += () => NaiveMessage.Info(owner, "Triggered NaiveEmpty extra action!");

        NaiveEmpty customEmpty = new NaiveEmpty("No matching search results found")
            .SetSize(NaiveEmptySize.Large)
            .SetIcon(NaiveIconKind.Search)
            .SetExtra(findBtn);

        StackPanel emptyBody = new() { Orientation = Orientation.Vertical, Spacing = 18.0 };
        emptyBody.Add(emptySizesRow);
        emptyBody.Add(new NaiveDivider("Custom Icon & Extra Slot"));
        emptyBody.Add(customEmpty);
        page.Add(new NaiveCard("NaiveEmpty (n-empty)").Body(emptyBody));

        // NaiveCountdown showcase (basic, sub-second precision, pause/resume, reset, and custom segmented render).
        NaiveCountdown mainCountdown = new NaiveCountdown(
            TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(30),
            active: true,
            precision: 0
        )
        {
            TextFontSize = 22.0,
            TextFontWeight = FontWeight.SemiBold,
        };
        mainCountdown.Finished += () => NaiveMessage.Success(owner, "Countdown finished!");

        NaiveCountdown precisionCountdown = new NaiveCountdown(
            TimeSpan.FromSeconds(15),
            active: true,
            precision: 2
        )
        {
            TextFontSize = 18.0,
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
            seg.Add(new NaiveTag($"{t.Hours:00}h", NaiveStatus.Primary).Strong());
            seg.Add(new NaiveText(":"));
            seg.Add(new NaiveTag($"{t.Minutes:00}m", NaiveStatus.Info).Strong());
            seg.Add(new NaiveText(":"));
            seg.Add(new NaiveTag($"{t.Seconds:00}s", NaiveStatus.Success).Strong());
            return seg;
        });

        NaiveSwitch activeToggle = new NaiveSwitch(true);
        activeToggle.CheckedChanged += on =>
        {
            mainCountdown.Active = on;
            precisionCountdown.Active = on;
            customCountdown.Active = on;
        };

        NaiveButton resetCountdownBtn = new NaiveButton("Reset").Size(NaiveSize.Small).Secondary();
        resetCountdownBtn.Click += () =>
        {
            mainCountdown.Reset();
            precisionCountdown.Reset();
            customCountdown.Reset();
        };

        StackPanel countdownControls = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        countdownControls.Add(new NaiveText("Active:"));
        countdownControls.Add(activeToggle);
        countdownControls.Add(resetCountdownBtn);

        WrapPanel countdownRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 32.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        countdownRow.Add(mainCountdown);
        countdownRow.Add(precisionCountdown);
        countdownRow.Add(customCountdown);

        StackPanel countdownBody = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };
        countdownBody.Add(countdownControls);
        countdownBody.Add(countdownRow);
        page.Add(new NaiveCard("NaiveCountdown (n-countdown)").Body(countdownBody));

        // NaiveQrCode showcase (live editable value, error correction levels, custom colors, and center logo icon/monogram).
        NaiveQrCode liveQr = new NaiveQrCode("https://www.naiveui.com/", size: 132.0);
        NaiveInput qrInput = new NaiveInput("Enter text or URL to encode...")
            .SetValue("https://www.naiveui.com/")
            .Clearable();
        qrInput.Width = 320.0;
        qrInput.ValueChanged += text => liveQr.Value = text;

        NaiveText qrMeta = new NaiveText(
            $"Version {liveQr.Version} ({liveQr.ModuleCount}×{liveQr.ModuleCount} modules) — EC: M"
        ).SetDepth(NaiveTypographyDepth.Depth3);

        void UpdateQrMeta() =>
            qrMeta.Text =
                liveQr.Version > 0
                    ? $"Version {liveQr.Version} ({liveQr.ModuleCount}×{liveQr.ModuleCount} modules) — EC: {liveQr.ErrorCorrectionLevel}"
                    : "Empty payload";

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

        StackPanel liveQrControls = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        liveQrControls.Add(qrInput);
        StackPanel ecRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        ecRow.Add(new NaiveText("Error Correction:"));
        ecRow.Add(ecGroup);
        liveQrControls.Add(ecRow);
        liveQrControls.Add(qrMeta);

        StackPanel liveQrRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 20.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        liveQrRow.Add(liveQr);
        liveQrRow.Add(liveQrControls);

        // Variant QR gallery: NaiveUI green custom color, center Star icon, center "N" monogram, and Ocean theme.
        NaiveQrCode greenQr = new NaiveQrCode(
            "https://www.naiveui.com/zh-CN/components/qr-code",
            size: 112.0,
            NaiveQrCodeErrorCorrectionLevel.H
        )
            .SetColors(Color.FromHex("#18A058"), Color.FromHex("#F5F6F7"))
            .SetIcon(
                NaiveIconKind.Star,
                iconSize: 32.0,
                iconColor: Color.FromHex("#18A058"),
                backgroundColor: Color.FromHex("#FFFFFF"),
                borderRadius: 6.0
            );

        NaiveQrCode monogramQr = new NaiveQrCode(
            "MewUI.NaiveUI — NativeAOT QR Code",
            size: 112.0,
            NaiveQrCodeErrorCorrectionLevel.H
        )
            .SetColors(Color.FromHex("#2080F0"), Color.FromHex("#FFFFFF"))
            .SetIconText(
                "NU",
                iconSize: 32.0,
                textColor: Color.FromHex("#FFFFFF"),
                backgroundColor: Color.FromHex("#2080F0"),
                borderRadius: 6.0
            );

        NaiveQrCode compactQr = new NaiveQrCode("你好，NaiveUI!", size: 112.0)
            .SetPadding(10.0)
            .SetColors(Color.FromHex("#722ED1"), Color.FromHex("#F9F0FF"));

        WrapPanel qrVariantsRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 24.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        qrVariantsRow.Add(greenQr);
        qrVariantsRow.Add(monogramQr);
        qrVariantsRow.Add(compactQr);

        StackPanel qrBody = new() { Orientation = Orientation.Vertical, Spacing = 16.0 };
        qrBody.Add(liveQrRow);
        qrBody.Add(new NaiveDivider("Custom Colors, Center Icon & UTF-8 Monogram"));
        qrBody.Add(qrVariantsRow);
        page.Add(new NaiveCard("NaiveQrCode (n-qr-code)").Body(qrBody));

        return page;
    }

    /// <summary>
    /// Builds the interactive Data Table and Tree showcase section.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for selection notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDataTableAndTree(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Data Table & Tree", 2).PrefixBar());

        // Interactive sortable DataTable.
        NaiveDataTable<SongRow> table = new NaiveDataTable<SongRow>()
            .Striped()
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "no",
                    "No",
                    r => r.No.ToString(),
                    width: 64.0,
                    sortKeySelector: r => r.No
                )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "title",
                    "Title",
                    r => r.Title,
                    sortKeySelector: r => r.Title
                )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "album",
                    "Album",
                    r => r.Album,
                    sortKeySelector: r => r.Album
                )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "length",
                    "Length",
                    r => r.Length,
                    width: 96.0,
                    alignment: TextAlignment.Right
                )
            )
            .AddColumn(
                new NaiveTableColumn<SongRow>(
                    "rating",
                    "Rating",
                    r => $"{r.Rating} / 100",
                    width: 110.0,
                    sortKeySelector: r => r.Rating,
                    alignment: TextAlignment.Right
                )
            )
            .SetItems([
                new SongRow(1, "Wonderwall", "(What's the Story) Morning Glory?", "4:18", 96),
                new SongRow(
                    2,
                    "Don't Look Back in Anger",
                    "(What's the Story) Morning Glory?",
                    "4:48",
                    98
                ),
                new SongRow(
                    3,
                    "Champagne Supernova",
                    "(What's the Story) Morning Glory?",
                    "7:27",
                    94
                ),
                new SongRow(4, "Norwegian Wood", "Rubber Soul", "2:05", 92),
                new SongRow(5, "In My Life", "Rubber Soul", "2:27", 95),
            ]);
        table.RowSelected += (row, _) =>
            NaiveMessage.Info(owner, $"Selected track #{row.No}: {row.Title}");

        WrapPanel tableOptions = CreateWrapRow();
        NaiveButton stripeToggle = new NaiveButton("Toggle Striped")
            .Size(NaiveSize.Small)
            .Secondary();
        stripeToggle.Click += () => table.IsStriped = !table.IsStriped;
        NaiveButton vBorderToggle = new NaiveButton("Toggle Vertical Borders").Size(
            NaiveSize.Small
        );
        vBorderToggle.Click += () => table.ShowVerticalBorders = !table.ShowVerticalBorders;
        tableOptions.Add(stripeToggle);
        tableOptions.Add(vBorderToggle);

        StackPanel tableStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };
        tableStack.Add(
            new NaiveText(
                "Click sortable column headers (No, Title, Album, Rating) or click any row."
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        tableStack.Add(tableOptions);
        tableStack.Add(table);
        page.Add(new NaiveCard("NaiveDataTable<TItem>").Body(tableStack));

        // Interactive checkable Tree.
        NaiveText treeStatus = new NaiveText("Checked nodes: 0").SetDepth(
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
                        new NaiveTreeNode("sections", "GallerySections.cs"),
                    ]
                ),
            ])
            .ExpandAll();
        tree.CheckedKeysChanged += keys => treeStatus.Text = $"Checked nodes: {keys.Count}";
        tree.NodeSelected += node => NaiveMessage.Info(owner, $"Selected node: {node.Label}");

        WrapPanel treeActions = CreateWrapRow();
        NaiveButton expandBtn = new NaiveButton("Expand All").Size(NaiveSize.Small).Secondary();
        expandBtn.Click += () => tree.ExpandAll();
        NaiveButton collapseBtn = new NaiveButton("Collapse All").Size(NaiveSize.Small);
        collapseBtn.Click += () => tree.CollapseAll();
        treeActions.Add(expandBtn);
        treeActions.Add(collapseBtn);

        StackPanel treeStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };
        treeStack.Add(treeActions);
        treeStack.Add(tree);
        treeStack.Add(treeStatus);
        page.Add(new NaiveCard("NaiveTree (Checkable & Hierarchical)").Body(treeStack));

        return page;
    }

    /// <summary>
    /// Builds the interactive Result Page showcase supporting all semantic and HTTP presets.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for action button toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildResultShowcase(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Result Pages", 2).PrefixBar());

        NaiveButton actionBtn = new NaiveButton("Back to Overview").Type(NaiveButtonType.Primary);
        actionBtn.Click += () => NaiveMessage.Success(owner, "Result footer action clicked.");

        NaiveResult result = new NaiveResult(
            NaiveResultStatus.Http404,
            "404 Resource Not Found",
            "You know life is always ridiculous — switch status presets above to preview every NaiveResult state."
        ).SetFooter(actionBtn);

        WrapPanel presetRow = CreateWrapRow();
        (string Label, NaiveResultStatus Status, string Title, string Desc)[] presets =
        [
            (
                "404",
                NaiveResultStatus.Http404,
                "404 Not Found",
                "The requested resource could not be located."
            ),
            (
                "403",
                NaiveResultStatus.Http403,
                "403 Forbidden",
                "Some doors are always closed to you."
            ),
            (
                "500",
                NaiveResultStatus.Http500,
                "500 Server Error",
                "Server error may prove that you need hiring more developers."
            ),
            (
                "Success",
                NaiveResultStatus.Success,
                "Deployment Succeeded",
                "All NaiveUI components passed verification cleanly."
            ),
            (
                "Info",
                NaiveResultStatus.Info,
                "System Information",
                "Theme overrides can be updated dynamically without restarting."
            ),
            (
                "Warning",
                NaiveResultStatus.Warning,
                "Pending Review",
                "Double-check migration settings before continuing."
            ),
            (
                "Error",
                NaiveResultStatus.Error,
                "Submission Failed",
                "Please check the highlighted fields and try again."
            ),
        ];

        foreach ((string label, NaiveResultStatus status, string title, string desc) in presets)
        {
            NaiveButton btn = new NaiveButton(label).Size(NaiveSize.Small).Secondary();
            btn.Click += () =>
            {
                result.Status = status;
                result.Title = title;
                result.Description = desc;
            };
            presetRow.Add(btn);
        }

        StackPanel cardBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        cardBody.Add(presetRow);
        cardBody.Add(new NaiveDivider());
        cardBody.Add(result);
        page.Add(new NaiveCard("NaiveResult").Body(cardBody));

        return page;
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
}
