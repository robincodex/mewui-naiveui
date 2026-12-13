using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery.Pages;

/// <summary>
/// Builds individual Gallery showcase pages for Navigation components
/// (BackTop, Breadcrumb, Menu, PageHeader, Pagination, Steps, and Tabs).
/// </summary>
internal static class NavigationPages
{
    /// <summary>
    /// Builds the dedicated <see cref="NaiveBackTop"/> showcase page with scrollable sections.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for feedback toasts.
    /// </param>
    /// <param name="contentScroll">
    /// Gallery main scroll container bound to <see cref="NaiveBackTop"/>.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildBackTop(Window owner, ScrollViewer contentScroll)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "BackTop (NaiveBackTop)",
            "Elevated 44×44 circular jump-to-top button bound directly to a ScrollViewer."
        );

        page.Add(
            new NaiveAlert(
                "Scroll Down to Test",
                "Scroll to the bottom of this page and click the NaiveBackTop button to smoothly jump back to the top.",
                NaiveStatus.Info
            )
        );

        for (int i = 1; i <= 5; i++)
        {
            page.Add(
                new NaiveCard($"Scrollable Section #{i}").Body(
                    new NaiveText(
                        $"Sample content block #{i} providing vertical scroll distance so you can verify NaiveBackTop scrolling behavior and sidebar switch scroll-reset."
                    ).SetDepth(NaiveTypographyDepth.Depth2)
                )
            );
        }

        StackPanel triggerStack = GalleryHelpers.CreateVerticalStack();
        triggerStack.Add(
            new NaiveText(
                "Click the 44×44 NaiveBackTop trigger below to jump back to top:"
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        NaiveBackTop backTop = new(contentScroll)
        {
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        backTop.Clicked += () => NaiveMessage.Success(owner, "Scrolled back to top!");
        triggerStack.Add(backTop);
        page.Add(new NaiveCard("NaiveBackTop Trigger").Body(triggerStack));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveBreadcrumb"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for click feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildBreadcrumb(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Breadcrumb (NaiveBreadcrumb)",
            "Displays the current location within a navigation hierarchy with clickable segments and custom separators."
        );

        NaiveBreadcrumb basic = new NaiveBreadcrumb()
            .AddItem("Home", NaiveIconKind.User)
            .AddItem("Components")
            .AddItem("Navigation")
            .AddItem("Breadcrumb");
        basic.ItemClicked += (item, _) =>
            NaiveMessage.Info(owner, $"Breadcrumb navigated to: {item.Label}");
        page.Add(new NaiveCard("Basic & Leading Icon").Body(basic));

        NaiveBreadcrumb customSep = new NaiveBreadcrumb()
            .SetSeparator(">")
            .AddItem("Workspace")
            .AddItem("MewUI.NaiveUI")
            .AddItem("Gallery");
        customSep.ItemClicked += (item, _) =>
            NaiveMessage.Info(owner, $"Breadcrumb clicked: {item.Label}");
        page.Add(new NaiveCard("Custom Separator (\">\")").Body(customSep));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveMenu"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for selection notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildMenu(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Menu (NaiveMenu)",
            "Mirrors n-menu with Vertical & Horizontal modes, Inverted dark navy chrome, Accordion submenus, item groups & dividers, collapsed rail floating submenus, and ShowOption."
        );

        // 1. Horizontal Top Navigation Bar with Dropdown Submenus & Inverted Toggle
        StackPanel horizBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveText horizReadout = new NaiveText("Selected: overview").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveMenu horizMenu = new NaiveMenu()
            .SetMode(NaiveMenuMode.Horizontal)
            .SetOptions([
                new NaiveMenuOption("overview", "Overview", NaiveIconKind.Info),
                new NaiveMenuOption(
                    "products",
                    "Products",
                    NaiveIconKind.Star,
                    children:
                    [
                        new NaiveMenuOption("desktop", "Desktop UI", extra: "New"),
                        new NaiveMenuOption("themes", "Theme Studio"),
                        NaiveMenuOption.Divider("d1"),
                        new NaiveMenuOption("cli", "CLI Tools"),
                    ]
                ),
                new NaiveMenuOption(
                    "resources",
                    "Resources",
                    NaiveIconKind.File,
                    children:
                    [
                        new NaiveMenuOption("docs", "Documentation"),
                        new NaiveMenuOption("changelog", "Changelog"),
                    ]
                ),
                new NaiveMenuOption("disabled", "Disabled", disabled: true),
            ]);
        horizMenu.SelectedKey = "overview";
        horizMenu.Selected += opt =>
        {
            horizReadout.Text = $"Selected: {opt.Key} ({opt.Label})";
            NaiveMessage.Info(owner, $"Horizontal menu: {opt.Label}");
        };

        NaiveSwitch horizInvertedSwitch = new(false);
        horizInvertedSwitch.CheckedChanged += inv => horizMenu.Inverted = inv;
        WrapPanel horizControls = GalleryHelpers.CreateWrapRow(10.0);
        horizControls.Add(new NaiveText("Inverted (#001428):"));
        horizControls.Add(horizInvertedSwitch);

        horizBody.Add(horizControls);
        horizBody.Add(horizMenu);
        horizBody.Add(horizReadout);
        page.Add(new NaiveCard("Horizontal Top Menu & Dropdown Submenus").Body(horizBody));

        // 2. Vertical Accordion Menu with Groups, Dividers, Extra Badges, Inverted & Collapsed Rail
        NaiveText readout = new NaiveText("Selected Key: dashboard").SetDepth(
            NaiveTypographyDepth.Depth3
        );

        NaiveMenu demoMenu = new NaiveMenu()
            .SetAccordion(true)
            .SetOptions([
                NaiveMenuOption.Group(
                    "sec-main",
                    "CORE",
                    [new NaiveMenuOption("dashboard", "Dashboard", NaiveIconKind.Info, extra: "⌘1")]
                ),
                NaiveMenuOption.Divider("div-1"),
                new NaiveMenuOption(
                    "grp-workspace",
                    "Workspace",
                    NaiveIconKind.File,
                    children:
                    [
                        new NaiveMenuOption("projects", "Projects", extra: "12"),
                        new NaiveMenuOption("releases", "Releases"),
                        new NaiveMenuOption("deployments", "Deployments"),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-settings",
                    "Settings",
                    NaiveIconKind.User,
                    children:
                    [
                        new NaiveMenuOption("profile", "Profile"),
                        new NaiveMenuOption("security", "Security"),
                    ]
                ),
            ])
            .Expand("grp-workspace");
        demoMenu.Width = 260.0;
        demoMenu.SelectedKey = "dashboard";
        demoMenu.Selected += opt =>
        {
            readout.Text = $"Selected Key: {opt.Key} ({opt.Label})";
            NaiveMessage.Info(owner, $"Menu selected: {opt.Label}");
        };

        NaiveSwitch collapseSwitch = new(false);
        collapseSwitch.CheckedChanged += collapsed =>
        {
            demoMenu.IsCollapsed = collapsed;
            demoMenu.Width = collapsed ? 64.0 : 260.0;
        };
        NaiveSwitch invertedSwitch = new(false);
        invertedSwitch.CheckedChanged += inv => demoMenu.Inverted = inv;
        NaiveSwitch accordionSwitch = new(true);
        accordionSwitch.CheckedChanged += acc => demoMenu.Accordion = acc;

        WrapPanel controls = GalleryHelpers.CreateWrapRow(12.0);
        controls.Add(new NaiveText("Collapsed Rail:"));
        controls.Add(collapseSwitch);
        controls.Add(new NaiveText("Inverted:"));
        controls.Add(invertedSwitch);
        controls.Add(new NaiveText("Accordion:"));
        controls.Add(accordionSwitch);
        controls.Add(
            GalleryHelpers.CreateActionButton(
                "ShowOption(security)",
                NaiveButtonType.Primary,
                secondary: true,
                () =>
                {
                    demoMenu.ShowOption("security");
                    demoMenu.SelectedKey = "security";
                    readout.Text = "Revealed & selected: security";
                }
            )
        );

        StackPanel body = GalleryHelpers.CreateVerticalStack();
        body.Add(controls);
        body.Add(demoMenu);
        body.Add(readout);
        page.Add(
            new NaiveCard("Vertical Accordion, Groups, Dividers, Inverted & Collapsed Rail").Body(
                body
            )
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaivePageHeader"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for header action feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildPageHeader(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "PageHeader (NaivePageHeader)",
            "Combines breadcrumb navigation, back action, avatar, title/subtitle, extra action buttons, and summary content."
        );

        NaiveBreadcrumb bc = new NaiveBreadcrumb()
            .AddItem("Workspace")
            .AddItem("MewUI.NaiveUI")
            .AddItem("Components")
            .AddItem("PageHeader");
        bc.ItemClicked += (item, _) => NaiveMessage.Info(owner, $"Breadcrumb: {item.Label}");

        WrapPanel headerExtras = GalleryHelpers.CreateWrapRow();
        headerExtras.Add(
            GalleryHelpers.CreateActionButton("Refresh", NaiveButtonType.Default, false, () =>
                NaiveMessage.Info(owner, "Page data refreshed.")
            )
        );
        headerExtras.Add(
            GalleryHelpers.CreateActionButton("Publish", NaiveButtonType.Primary, false, () =>
                NaiveMessage.Success(owner, "Release published!")
            )
        );

        WrapPanel summaryStats = new() { Orientation = Orientation.Horizontal, Spacing = 36.0 };
        summaryStats.Add(new NaiveStatistic("Controls", "45+").SetSuffix("components"));
        summaryStats.Add(new NaiveStatistic("Unit Tests", "85").SetStatus(NaiveStatus.Success));
        summaryStats.Add(new NaiveStatistic("Targets", "net8 / net10").SetStatus(NaiveStatus.Info));

        NaivePageHeader pageHeader = new NaivePageHeader("MewUI.NaiveUI", "Design System Overview")
            .SetHeader(bc)
            .SetAvatar(new NaiveAvatar("NU").Round().Colors(Color.FromHex("#18A058")))
            .SetExtra(headerExtras)
            .SetContent(summaryStats);
        pageHeader.BackClicked += () => NaiveMessage.Info(owner, "PageHeader back button clicked.");

        page.Add(new NaiveCard().Body(pageHeader));
        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaivePagination"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildPagination()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Pagination (NaivePagination)",
            "Navigates multi-page datasets with previous/next controls and ellipsis page compression."
        );

        NaiveText pageReadout = new NaiveText("Current Page: 1 / 20").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaivePagination pagination = new(1, 20);
        pagination.PageChanged += p =>
            pageReadout.Text = $"Current Page: {p} / {pagination.PageCount}";

        StackPanel body1 = GalleryHelpers.CreateVerticalStack();
        body1.Add(pagination);
        body1.Add(pageReadout);
        page.Add(new NaiveCard("20-Page Navigation").Body(body1));

        NaivePagination compact = new(3, 6);
        page.Add(new NaiveCard("Compact 6-Page Navigation").Body(compact));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveSteps"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSteps()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Steps (NaiveSteps)",
            "Guides users through multi-stage workflows with Wait, Process, Finish, and Error statuses."
        );

        NaiveSteps steps = new NaiveSteps()
            .AddStep("Design Tokens", "Extract Sketch specs")
            .AddStep("Theme Engine", "Wire MewUI StyleSheet")
            .AddStep("Components", "Build NaiveUI controls")
            .AddStep("Publish", "Ship NativeAOT package")
            .SetCurrent(2, NaiveStepStatus.Process);

        WrapPanel controls = GalleryHelpers.CreateWrapRow();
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
        controls.Add(prevBtn);
        controls.Add(nextBtn);
        controls.Add(errBtn);

        StackPanel body = GalleryHelpers.CreateVerticalStack(14.0);
        body.Add(steps);
        body.Add(controls);
        page.Add(new NaiveCard("Interactive Workflow Steps").Body(body));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTabs"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for closable tab feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTabs(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Tabs (NaiveTabs)",
            "Mirrors n-tabs with VSync sliding active indicators across Line, Bar, Segment, and Card styles, Top/Bottom/Left/Right placements, Prefix/Suffix slots, Addable/Closable cards, and BeforeLeave guards."
        );

        // 1. Line Tabs with Sliding Indicator, Icons, Prefix/Suffix & JustifyContent
        NaiveTabs lineTabs = new NaiveTabs()
            .SetType(NaiveTabType.Line)
            .SetSlots(
                prefix: new NaiveTag("v2", NaiveStatus.Primary).SetSize(NaiveSize.Small),
                suffix: GalleryHelpers.CreateActionButton(
                    "Sync",
                    NaiveButtonType.Default,
                    secondary: false,
                    () => NaiveMessage.Info(owner, "Clicked #suffix slot action!")
                )
            )
            .AddTab(
                "oasis",
                "Oasis",
                new NaiveText(
                    "Wonderwall — Smooth VSync 2px emerald indicator slides between tabs."
                ),
                icon: NaiveIconKind.Star
            )
            .AddTab(
                "beatles",
                "The Beatles",
                new NaiveText(
                    "Hey Jude — Supports leading icons, Prefix/Suffix slots, and disabled panes."
                ),
                icon: NaiveIconKind.Info
            )
            .AddTab(
                "jay",
                "Jay Chou",
                new NaiveText("Fantasy — Matches NaiveUI design system tab typography.")
            )
            .AddTab("locked", "Disabled", null, disabled: true);
        page.Add(
            new NaiveCard("Line Tabs (Sliding Indicator, Icons & Prefix/Suffix)").Body(lineTabs)
        );

        // 2. Bar Tabs with Space-Evenly Justify & Segment Pill Tabs
        NaiveTabs barTabs = new NaiveTabs()
            .SetType(NaiveTabType.Bar)
            .SetJustifyContent(NaiveTabJustify.SpaceEvenly)
            .AddTab(
                "b1",
                "Overview",
                new NaiveText("Bar style omits the full-width bottom divider track.")
            )
            .AddTab(
                "b2",
                "Metrics",
                new NaiveText("Tabs distribute evenly via JustifyContent.SpaceEvenly.")
            )
            .AddTab("b3", "Logs", new NaiveText("Smooth animated bar follows selection."));
        page.Add(new NaiveCard("Bar Tabs (SpaceEvenly)").Body(barTabs));

        NaiveTabs segmentTabs = new NaiveTabs()
            .SetType(NaiveTabType.Segment)
            .AddTab(
                "daily",
                "Daily",
                new NaiveText("Daily metrics summary with sliding pill indicator.")
            )
            .AddTab("weekly", "Weekly", new NaiveText("Weekly aggregate report."))
            .AddTab("monthly", "Monthly", new NaiveText("Monthly overview dashboard."));
        page.Add(new NaiveCard("Animated Segment Tabs").Body(segmentTabs));

        // 3. Dynamic Addable & Closable Card Tabs
        int nextTabNumber = 4;
        NaiveTabs cardTabs = new NaiveTabs()
            .SetType(NaiveTabType.Card)
            .Closable()
            .Addable()
            .AddTab("tab1", "Document 1", new NaiveText("Closable card tab #1."))
            .AddTab("tab2", "Document 2", new NaiveText("Closable card tab #2."))
            .AddTab("tab3", "Pinned", new NaiveText("Non-closable pinned tab."), closable: false);
        cardTabs.TabClosed += (pane, _) => NaiveMessage.Warning(owner, $"Closed tab: {pane.Title}");
        cardTabs.TabAdded += () =>
        {
            int num = nextTabNumber++;
            string key = $"tab{num}";
            cardTabs.AddTab(
                key,
                $"Document {num}",
                new NaiveText($"Dynamically created tab #{num}.")
            );
            cardTabs.SelectKey(key);
        };
        page.Add(new NaiveCard("Addable & Closable Card Tabs").Body(cardTabs));

        // 4. Placement (Top / Bottom / Left / Right) & BeforeLeave Guard
        StackPanel placementBody = GalleryHelpers.CreateVerticalStack(12.0);
        NaiveTabs placedTabs = new NaiveTabs()
            .SetType(NaiveTabType.Line)
            .SetPlacement(NaiveTabPlacement.Left)
            .AddTab(
                "p1",
                "General",
                new NaiveText("General configuration panel (switch placement buttons above).")
            )
            .AddTab("p2", "Appearance", new NaiveText("Appearance and theme customization panel."))
            .AddTab(
                "p3",
                "Protected",
                new NaiveText("Protected tab — guarded when BeforeLeave is enabled.")
            );

        NaiveSwitch guardSwitch = new(false);
        placedTabs.BeforeLeave = (nextKey, _) =>
        {
            if (guardSwitch.IsChecked && nextKey == "p3")
            {
                NaiveMessage.Warning(owner, "BeforeLeave blocked switching to Protected tab!");
                return false;
            }

            return true;
        };

        WrapPanel placeBtns = GalleryHelpers.CreateWrapRow();
        foreach (
            NaiveTabPlacement pl in new[]
            {
                NaiveTabPlacement.Top,
                NaiveTabPlacement.Bottom,
                NaiveTabPlacement.Left,
                NaiveTabPlacement.Right,
            }
        )
        {
            NaiveTabPlacement captured = pl;
            placeBtns.Add(
                GalleryHelpers.CreateActionButton(
                    captured.ToString(),
                    NaiveButtonType.Default,
                    secondary: false,
                    () => placedTabs.Placement = captured
                )
            );
        }

        placeBtns.Add(new NaiveText("Block 'Protected' (BeforeLeave):"));
        placeBtns.Add(guardSwitch);

        placementBody.Add(placeBtns);
        placementBody.Add(placedTabs);
        page.Add(
            new NaiveCard("Placements (Top / Bottom / Left / Right) & BeforeLeave").Body(
                placementBody
            )
        );

        return page;
    }
}
