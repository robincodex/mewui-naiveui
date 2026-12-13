using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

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
    private sealed record SongRow(int No, string Title, string Album, string Length, int Rating);

    /// <summary>
    /// Builds the dedicated <see cref="NaiveBadge"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildBadge()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Badge (NaiveBadge)",
            "Displays numeric counters, max-value overflow pills, dot indicators, and semantic status badges."
        );

        WrapPanel attachedRow = GalleryHelpers.CreateWrapRow(22.0);
        attachedRow.Add(new NaiveBadge(5, new NaiveAvatar("NU").Colors(Color.FromHex("#18A058"))));
        attachedRow.Add(
            new NaiveBadge(
                128,
                new NaiveAvatar("MW").Round().Colors(Color.FromHex("#2080F0"))
            ).SetMax(99)
        );
        attachedRow.Add(new NaiveBadge(1, new NaiveButton("Inbox").Secondary()).Dot());
        page.Add(new NaiveCard("Attached Counters, Overflow & Dot").Body(attachedRow));

        WrapPanel standaloneRow = GalleryHelpers.CreateWrapRow(16.0);
        standaloneRow.Add(new NaiveBadge(9).SetStatus(NaiveStatus.Success));
        standaloneRow.Add(new NaiveBadge(24).SetStatus(NaiveStatus.Info));
        standaloneRow.Add(new NaiveBadge(42).SetStatus(NaiveStatus.Warning));
        standaloneRow.Add(new NaiveBadge(999).SetMax(99).SetStatus(NaiveStatus.Error));
        page.Add(new NaiveCard("Standalone Semantic Badges").Body(standaloneRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveCollapse"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildCollapse()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Collapse (NaiveCollapse)",
            "Expandable content panels supporting multi-expand and single-open accordion modes with header extras."
        );

        NaiveCollapse multiCollapse = new NaiveCollapse()
            .AddItem(
                "m1",
                "Light & Dark Tokens",
                new NaiveText(
                    "Every Naive* control resolves palette colors dynamically when switching themes."
                ),
                isExpanded: true
            )
            .AddItem(
                "m2",
                "Zero Reflection AOT",
                new NaiveText(
                    "Built with IsAotCompatible and IsTrimmable enabled across net8.0 and net10.0."
                ),
                isExpanded: true
            );
        page.Add(new NaiveCard("Basic Multi-Expand").Body(multiCollapse));

        NaiveCollapse accordion = new NaiveCollapse()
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
        page.Add(new NaiveCard("Accordion Mode & Header Extra").Body(accordion));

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
            "Countdown (NaiveCountdown)",
            "Mirrors n-countdown with monotonic Stopwatch timing, 0..3 decimal precision via VSync AnimationClock, pause/resume, reset, and custom renderers."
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
        mainCountdown.Finished += () => NaiveMessage.Success(owner, "Countdown finished!");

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
            seg.Add(new NaiveTag($"{t.Hours:00}h", NaiveStatus.Primary).Strong());
            seg.Add(new NaiveText(":"));
            seg.Add(new NaiveTag($"{t.Minutes:00}m", NaiveStatus.Info).Strong());
            seg.Add(new NaiveText(":"));
            seg.Add(new NaiveTag($"{t.Seconds:00}s", NaiveStatus.Success).Strong());
            return seg;
        });

        NaiveSwitch activeToggle = new(true);
        activeToggle.CheckedChanged += on =>
        {
            mainCountdown.Active = on;
            precisionCountdown.Active = on;
            customCountdown.Active = on;
        };

        NaiveButton resetBtn = new NaiveButton("Reset All").Size(NaiveSize.Small).Secondary();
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
        controlsRow.Add(new NaiveText("Active:"));
        controlsRow.Add(activeToggle);
        controlsRow.Add(resetBtn);

        StackPanel basicBody = GalleryHelpers.CreateVerticalStack(14.0);
        basicBody.Add(controlsRow);
        basicBody.Add(mainCountdown);
        page.Add(new NaiveCard("Basic Countdown & Active / Reset Controls").Body(basicBody));

        page.Add(
            new NaiveCard("Sub-Second Precision (Precision = 2, VSync AnimationClock)").Body(
                precisionCountdown
            )
        );
        page.Add(new NaiveCard("Custom Element Renderer (SetRender)").Body(customCountdown));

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
            "DataTable (NaiveDataTable<TItem>)",
            "NativeAOT-safe strongly typed data table supporting column sorting, zebra striping, vertical borders, and row selection."
        );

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

        WrapPanel tableOptions = GalleryHelpers.CreateWrapRow();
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

        StackPanel body = GalleryHelpers.CreateVerticalStack(10.0);
        body.Add(
            new NaiveText(
                "Click sortable column headers (No, Title, Album, Rating) or click any row."
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        body.Add(tableOptions);
        body.Add(table);
        page.Add(new NaiveCard("Sortable Striped DataTable").Body(body));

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
            "Empty (NaiveEmpty)",
            "Mirrors n-empty with four size tiers, pure-vector minimalist empty-tray icon, and #icon / #description / #extra slots."
        );

        WrapPanel sizesRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 36.0,
            Padding = new Thickness(8, 12, 8, 12),
        };
        sizesRow.Add(new NaiveEmpty("Small Empty").SetSize(NaiveEmptySize.Small));
        sizesRow.Add(new NaiveEmpty("Medium Empty").SetSize(NaiveEmptySize.Medium));
        sizesRow.Add(new NaiveEmpty("Large Empty").SetSize(NaiveEmptySize.Large));
        sizesRow.Add(new NaiveEmpty("Huge Empty").SetSize(NaiveEmptySize.Huge));
        page.Add(new NaiveCard("Size Tiers (Small / Medium / Large / Huge)").Body(sizesRow));

        NaiveButton findBtn = new NaiveButton("Explore Something New")
            .Size(NaiveSize.Small)
            .Type(NaiveButtonType.Primary)
            .Secondary();
        findBtn.Click += () => NaiveMessage.Info(owner, "Triggered NaiveEmpty extra action!");

        NaiveEmpty customEmpty = new NaiveEmpty("No matching search results found")
            .SetSize(NaiveEmptySize.Large)
            .SetIcon(NaiveIconKind.Search)
            .SetExtra(findBtn);
        page.Add(new NaiveCard("Custom Icon & #extra Action Slot").Body(customEmpty));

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
            "QR Code (NaiveQrCode)",
            "Pure-C#, zero-dependency ISO/IEC 18004 QR encoder (Versions 1–40, UTF-8 byte mode, L/M/Q/H Reed-Solomon EC) with custom colors and center logos."
        );

        // 1. Live editable payload & EC level switcher.
        NaiveQrCode liveQr = new("https://www.naiveui.com/", size: 136.0);
        NaiveInput qrInput = new NaiveInput("Enter text or URL to encode...")
            .SetValue("https://www.naiveui.com/")
            .Clearable();
        qrInput.Width = 340.0;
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

        StackPanel controls = GalleryHelpers.CreateVerticalStack(10.0);
        controls.VerticalAlignment = VerticalAlignment.Center;
        controls.Add(qrInput);
        StackPanel ecRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        ecRow.Add(new NaiveText("Error Correction:"));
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
        page.Add(new NaiveCard("Live Editable QR Code & Error Correction Levels").Body(liveRow));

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
        page.Add(new NaiveCard("Custom Colors, Center Icon, Monogram & UTF-8").Body(variantsRow));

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
            "Statistic (NaiveStatistic)",
            "Highlights key numeric metrics with prefix/suffix decorators and semantic accent colors."
        );

        WrapPanel statsRow = GalleryHelpers.CreateWrapRow(36.0);
        statsRow.Add(new NaiveStatistic("Total Components", "45+").SetSuffix("controls"));
        statsRow.Add(
            new NaiveStatistic("Active Subscribers", "1,234,567")
                .SetPrefix("+")
                .SetStatus(NaiveStatus.Success)
        );
        statsRow.Add(
            new NaiveStatistic("Avg Startup", "18.4").SetSuffix("ms").SetStatus(NaiveStatus.Info)
        );
        statsRow.Add(new NaiveStatistic("Build Warnings", "0").SetStatus(NaiveStatus.Success));
        page.Add(new NaiveCard("Dashboard KPI Row").Body(statsRow));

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
            "Timeline (NaiveTimeline)",
            "Displays chronological milestones with semantic status nodes and timestamps."
        );

        NaiveTimeline timeline = new NaiveTimeline()
            .AddItem(
                "Sketch Token Extraction",
                "Parsed 700 symbols and 86 vector icons into design/naive-tokens.json",
                "08:30",
                NaiveStatus.Info
            )
            .AddItem(
                "Core Theme & StyleSheet",
                "Implemented Light/Dark palettes, ThemeOverrides, and MewUI built-in skins",
                "08:50",
                NaiveStatus.Success
            )
            .AddItem(
                "Retained Surface Dark Switch",
                "Eliminated stale margins across retained frame surfaces during runtime theme toggles",
                "09:05",
                NaiveStatus.Warning
            )
            .AddItem(
                "Extended Components Suite",
                "Added Slider, TreeSelect, Empty, Countdown, and zero-dependency QR Code",
                "09:30",
                NaiveStatus.Success
            );
        page.Add(new NaiveCard("Vertical Semantic Timeline").Body(timeline));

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
            "Tree (NaiveTree)",
            "Hierarchical tree view supporting expand/collapse chevrons, cascading checkboxes, and disabled nodes."
        );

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
                        new NaiveTreeNode("pages", "Pages/DataDisplayPages.cs"),
                    ]
                ),
            ])
            .ExpandAll();
        tree.CheckedKeysChanged += keys => treeStatus.Text = $"Checked nodes: {keys.Count}";
        tree.NodeSelected += node => NaiveMessage.Info(owner, $"Selected node: {node.Label}");

        WrapPanel treeActions = GalleryHelpers.CreateWrapRow();
        NaiveButton expandBtn = new NaiveButton("Expand All").Size(NaiveSize.Small).Secondary();
        expandBtn.Click += () => tree.ExpandAll();
        NaiveButton collapseBtn = new NaiveButton("Collapse All").Size(NaiveSize.Small);
        collapseBtn.Click += () => tree.CollapseAll();
        treeActions.Add(expandBtn);
        treeActions.Add(collapseBtn);

        StackPanel body = GalleryHelpers.CreateVerticalStack(10.0);
        body.Add(treeActions);
        body.Add(tree);
        body.Add(treeStatus);
        page.Add(new NaiveCard("Checkable Hierarchical Tree").Body(body));

        return page;
    }
}
