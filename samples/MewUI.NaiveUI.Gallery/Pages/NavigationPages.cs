using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using static MewUI.NaiveUI.Gallery.Localization.GalleryI18n;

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
            T("BackTop (NaiveBackTop)"),
            T("Elevated 44×44 circular jump-to-top button bound directly to a ScrollViewer.")
        );

        page.Add(
            new NaiveAlert(
                T("Scroll Down to Test"),
                T(
                    "Scroll to the bottom of this page and click the NaiveBackTop button to smoothly jump back to the top."
                ),
                NaiveStatus.Info
            )
        );

        for (int i = 1; i <= 5; i++)
        {
            page.Add(
                new NaiveCard(F("Scrollable Section #{0}", i)).Body(
                    new NaiveText(
                        F(
                            "Sample content block #{0} providing vertical scroll distance so you can verify NaiveBackTop scrolling behavior and sidebar switch scroll-reset.",
                            i
                        )
                    ).SetDepth(NaiveTypographyDepth.Depth2)
                )
            );
        }

        StackPanel triggerStack = GalleryHelpers.CreateVerticalStack();
        triggerStack.Add(
            new NaiveText(
                T("Click the 44×44 NaiveBackTop trigger below to jump back to top:")
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );
        NaiveBackTop backTop = new(contentScroll)
        {
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        backTop.Clicked += () => NaiveMessage.Success(owner, T("Scrolled back to top!"));
        triggerStack.Add(backTop);
        page.Add(new NaiveCard(T("NaiveBackTop Trigger")).Body(triggerStack));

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
            T("Breadcrumb (NaiveBreadcrumb)"),
            T(
                "Displays the current location within a navigation hierarchy with clickable segments and custom separators."
            )
        );

        NaiveBreadcrumb basic = new NaiveBreadcrumb()
            .AddItem(T("Home"), NaiveIconKind.User)
            .AddItem(T("Components"))
            .AddItem(T("Navigation"))
            .AddItem(T("Breadcrumb"));
        basic.ItemClicked += (item, _) =>
            NaiveMessage.Info(owner, F("Breadcrumb navigated to: {0}", item.Label));
        page.Add(new NaiveCard(T("Basic & Leading Icon")).Body(basic));

        NaiveBreadcrumb customSep = new NaiveBreadcrumb()
            .SetSeparator(">")
            .AddItem(T("Workspace"))
            .AddItem("MewUI.NaiveUI")
            .AddItem(T("Gallery"));
        customSep.ItemClicked += (item, _) =>
            NaiveMessage.Info(owner, F("Breadcrumb clicked: {0}", item.Label));
        page.Add(new NaiveCard(T("Custom Separator (\">\")")).Body(customSep));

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
            T("Menu (NaiveMenu)"),
            T(
                "Mirrors n-menu with Vertical & Horizontal modes, Inverted dark navy chrome, Accordion submenus, item groups & dividers, collapsed rail floating submenus, and ShowOption."
            )
        );

        // 1. Horizontal Top Navigation Bar with Dropdown Submenus & Inverted Toggle
        StackPanel horizBody = GalleryHelpers.CreateVerticalStack(10.0);
        NaiveText horizReadout = new NaiveText(F("Selected: {0}", "overview")).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveMenu horizMenu = new NaiveMenu()
            .SetMode(NaiveMenuMode.Horizontal)
            .SetOptions([
                new NaiveMenuOption("overview", T("Overview"), NaiveIconKind.Info),
                new NaiveMenuOption(
                    "products",
                    T("Products"),
                    NaiveIconKind.Star,
                    children:
                    [
                        new NaiveMenuOption("desktop", T("Desktop UI"), extra: T("New")),
                        new NaiveMenuOption("themes", T("Theme Studio")),
                        NaiveMenuOption.Divider("d1"),
                        new NaiveMenuOption("cli", T("CLI Tools")),
                    ]
                ),
                new NaiveMenuOption(
                    "resources",
                    T("Resources"),
                    NaiveIconKind.File,
                    children:
                    [
                        new NaiveMenuOption("docs", T("Documentation")),
                        new NaiveMenuOption("changelog", T("Changelog")),
                    ]
                ),
                new NaiveMenuOption("disabled", T("Disabled"), disabled: true),
            ]);
        horizMenu.SelectedKey = "overview";
        horizMenu.Selected += opt =>
        {
            horizReadout.Text = F("Selected: {0} ({1})", opt.Key, opt.Label);
            NaiveMessage.Info(owner, F("Horizontal menu: {0}", opt.Label));
        };

        NaiveSwitch horizInvertedSwitch = new(false);
        horizInvertedSwitch.CheckedChanged += inv => horizMenu.Inverted = inv;
        WrapPanel horizControls = GalleryHelpers.CreateWrapRow(10.0);
        horizControls.Add(new NaiveText(T("Inverted (#001428):")));
        horizControls.Add(horizInvertedSwitch);

        horizBody.Add(horizControls);
        horizBody.Add(horizMenu);
        horizBody.Add(horizReadout);
        page.Add(new NaiveCard(T("Horizontal Top Menu & Dropdown Submenus")).Body(horizBody));

        // 2. Vertical Accordion Menu with Groups, Dividers, Extra Badges, Inverted & Collapsed Rail
        NaiveText readout = new NaiveText(F("Selected Key: {0}", "dashboard")).SetDepth(
            NaiveTypographyDepth.Depth3
        );

        NaiveMenu demoMenu = new NaiveMenu()
            .SetAccordion(true)
            .SetOptions([
                NaiveMenuOption.Group(
                    "sec-main",
                    T("CORE"),
                    [
                        new NaiveMenuOption(
                            "dashboard",
                            T("Dashboard"),
                            NaiveIconKind.Info,
                            extra: "⌘1"
                        ),
                    ]
                ),
                NaiveMenuOption.Divider("div-1"),
                new NaiveMenuOption(
                    "grp-workspace",
                    T("Workspace"),
                    NaiveIconKind.File,
                    children:
                    [
                        new NaiveMenuOption("projects", T("Projects"), extra: "12"),
                        new NaiveMenuOption("releases", T("Releases")),
                        new NaiveMenuOption("deployments", T("Deployments")),
                    ]
                ),
                new NaiveMenuOption(
                    "grp-settings",
                    T("Settings"),
                    NaiveIconKind.User,
                    children:
                    [
                        new NaiveMenuOption("profile", T("Profile")),
                        new NaiveMenuOption("security", T("Security")),
                    ]
                ),
            ])
            .Expand("grp-workspace");
        demoMenu.Width = 260.0;
        demoMenu.SelectedKey = "dashboard";
        demoMenu.Selected += opt =>
        {
            readout.Text = F("Selected Key: {0} ({1})", opt.Key, opt.Label);
            NaiveMessage.Info(owner, F("Menu selected: {0}", opt.Label));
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
        controls.Add(new NaiveText(T("Collapsed Rail:")));
        controls.Add(collapseSwitch);
        controls.Add(new NaiveText(T("Inverted:")));
        controls.Add(invertedSwitch);
        controls.Add(new NaiveText(T("Accordion:")));
        controls.Add(accordionSwitch);
        controls.Add(
            GalleryHelpers.CreateActionButton(
                T("ShowOption(security)"),
                NaiveButtonType.Primary,
                secondary: true,
                () =>
                {
                    demoMenu.ShowOption("security");
                    demoMenu.SelectedKey = "security";
                    readout.Text = F("Revealed & selected: {0}", "security");
                }
            )
        );

        StackPanel body = GalleryHelpers.CreateVerticalStack();
        body.Add(controls);
        body.Add(demoMenu);
        body.Add(readout);
        page.Add(
            new NaiveCard(
                T("Vertical Accordion, Groups, Dividers, Inverted & Collapsed Rail")
            ).Body(body)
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
            T("PageHeader (NaivePageHeader)"),
            T(
                "Combines breadcrumb navigation, back action, avatar, title/subtitle, extra action buttons, and summary content."
            )
        );

        NaiveBreadcrumb bc = new NaiveBreadcrumb()
            .AddItem(T("Workspace"))
            .AddItem("MewUI.NaiveUI")
            .AddItem(T("Components"))
            .AddItem(T("PageHeader"));
        bc.ItemClicked += (item, _) => NaiveMessage.Info(owner, F("Breadcrumb: {0}", item.Label));

        WrapPanel headerExtras = GalleryHelpers.CreateWrapRow();
        headerExtras.Add(
            GalleryHelpers.CreateActionButton(T("Refresh"), NaiveButtonType.Default, false, () =>
                NaiveMessage.Info(owner, T("Page data refreshed."))
            )
        );
        headerExtras.Add(
            GalleryHelpers.CreateActionButton(T("Publish"), NaiveButtonType.Primary, false, () =>
                NaiveMessage.Success(owner, T("Release published!"))
            )
        );

        WrapPanel summaryStats = new() { Orientation = Orientation.Horizontal, Spacing = 36.0 };
        summaryStats.Add(new NaiveStatistic(T("Controls"), "45+").SetSuffix(T("components")));
        summaryStats.Add(new NaiveStatistic(T("Unit Tests"), "85").SetStatus(NaiveStatus.Success));
        summaryStats.Add(
            new NaiveStatistic(T("Targets"), "net8 / net10").SetStatus(NaiveStatus.Info)
        );

        NaivePageHeader pageHeader = new NaivePageHeader(
            "MewUI.NaiveUI",
            T("Design System Overview")
        )
            .SetHeader(bc)
            .SetAvatar(new NaiveAvatar("NU").Round().Colors(Color.FromHex("#18A058")))
            .SetExtra(headerExtras)
            .SetContent(summaryStats);
        pageHeader.BackClicked += () =>
            NaiveMessage.Info(owner, T("PageHeader back button clicked."));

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
            T("Pagination (NaivePagination)"),
            T(
                "Navigates multi-page datasets with previous/next controls and ellipsis page compression."
            )
        );

        NaiveText pageReadout = new NaiveText(F("Current Page: {0} / {1}", 1, 20)).SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaivePagination pagination = new(1, 20);
        pagination.PageChanged += p =>
            pageReadout.Text = F("Current Page: {0} / {1}", p, pagination.PageCount);

        StackPanel body1 = GalleryHelpers.CreateVerticalStack();
        body1.Add(pagination);
        body1.Add(pageReadout);
        page.Add(new NaiveCard(T("20-Page Navigation")).Body(body1));

        NaivePagination compact = new(3, 6);
        page.Add(new NaiveCard(T("Compact 6-Page Navigation")).Body(compact));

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
            T("Steps (NaiveSteps)"),
            T(
                "Guides users through multi-stage workflows with Wait, Process, Finish, and Error statuses."
            )
        );

        NaiveSteps steps = new NaiveSteps()
            .AddStep(T("Design Tokens"), T("Extract Sketch specs"))
            .AddStep(T("Theme Engine"), T("Wire MewUI StyleSheet"))
            .AddStep(T("Components"), T("Build NaiveUI controls"))
            .AddStep(T("Publish"), T("Ship NativeAOT package"))
            .SetCurrent(2, NaiveStepStatus.Process);

        WrapPanel controls = GalleryHelpers.CreateWrapRow();
        NaiveButton prevBtn = new NaiveButton(T("Prev")).Size(NaiveSize.Small);
        prevBtn.Click += () =>
            steps.SetCurrent(Math.Max(1, steps.Current - 1), NaiveStepStatus.Process);
        NaiveButton nextBtn = new NaiveButton(T("Next"))
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        nextBtn.Click += () =>
            steps.SetCurrent(
                Math.Min(steps.Items.Count + 1, steps.Current + 1),
                NaiveStepStatus.Process
            );
        NaiveButton errBtn = new NaiveButton(T("Mark Error"))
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
        page.Add(new NaiveCard(T("Interactive Workflow Steps")).Body(body));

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
            T("Tabs (NaiveTabs)"),
            T(
                "Mirrors n-tabs with VSync sliding active indicators across Line, Bar, Segment, and Card styles, Top/Bottom/Left/Right placements, Prefix/Suffix slots, Addable/Closable cards, and BeforeLeave guards."
            )
        );

        // 1. Line Tabs with Sliding Indicator, Icons, Prefix/Suffix & JustifyContent
        NaiveTabs lineTabs = new NaiveTabs()
            .SetType(NaiveTabType.Line)
            .SetSlots(
                prefix: new NaiveTag("v2", NaiveStatus.Primary).SetSize(NaiveSize.Small),
                suffix: GalleryHelpers.CreateActionButton(
                    T("Sync"),
                    NaiveButtonType.Default,
                    secondary: false,
                    () => NaiveMessage.Info(owner, T("Clicked #suffix slot action!"))
                )
            )
            .AddTab(
                "oasis",
                T("Oasis"),
                new NaiveText(
                    T("Wonderwall — Smooth VSync 2px emerald indicator slides between tabs.")
                ),
                icon: NaiveIconKind.Star
            )
            .AddTab(
                "beatles",
                T("The Beatles"),
                new NaiveText(
                    T("Hey Jude — Supports leading icons, Prefix/Suffix slots, and disabled panes.")
                ),
                icon: NaiveIconKind.Info
            )
            .AddTab(
                "jay",
                T("Jay Chou"),
                new NaiveText(T("Fantasy — Matches NaiveUI design system tab typography."))
            )
            .AddTab("locked", T("Disabled"), null, disabled: true);
        page.Add(
            new NaiveCard(T("Line Tabs (Sliding Indicator, Icons & Prefix/Suffix)")).Body(lineTabs)
        );

        // 2. Bar Tabs with Space-Evenly Justify & Segment Pill Tabs
        NaiveTabs barTabs = new NaiveTabs()
            .SetType(NaiveTabType.Bar)
            .SetJustifyContent(NaiveTabJustify.SpaceEvenly)
            .AddTab(
                "b1",
                T("Overview"),
                new NaiveText(T("Bar style omits the full-width bottom divider track."))
            )
            .AddTab(
                "b2",
                T("Metrics"),
                new NaiveText(T("Tabs distribute evenly via JustifyContent.SpaceEvenly."))
            )
            .AddTab("b3", T("Logs"), new NaiveText(T("Smooth animated bar follows selection.")));
        page.Add(new NaiveCard(T("Bar Tabs (SpaceEvenly)")).Body(barTabs));

        NaiveTabs segmentTabs = new NaiveTabs()
            .SetType(NaiveTabType.Segment)
            .AddTab(
                "daily",
                T("Daily"),
                new NaiveText(T("Daily metrics summary with sliding pill indicator."))
            )
            .AddTab("weekly", T("Weekly"), new NaiveText(T("Weekly aggregate report.")))
            .AddTab("monthly", T("Monthly"), new NaiveText(T("Monthly overview dashboard.")));
        page.Add(new NaiveCard(T("Animated Segment Tabs")).Body(segmentTabs));

        // 3. Dynamic Addable & Closable Card Tabs
        int nextTabNumber = 4;
        NaiveTabs cardTabs = new NaiveTabs()
            .SetType(NaiveTabType.Card)
            .Closable()
            .Addable()
            .AddTab("tab1", F("Document {0}", 1), new NaiveText(F("Closable card tab #{0}.", 1)))
            .AddTab("tab2", F("Document {0}", 2), new NaiveText(F("Closable card tab #{0}.", 2)))
            .AddTab(
                "tab3",
                T("Pinned"),
                new NaiveText(T("Non-closable pinned tab.")),
                closable: false
            );
        cardTabs.TabClosed += (pane, _) =>
            NaiveMessage.Warning(owner, F("Closed tab: {0}", pane.Title));
        cardTabs.TabAdded += () =>
        {
            int num = nextTabNumber++;
            string key = $"tab{num}";
            cardTabs.AddTab(
                key,
                F("Document {0}", num),
                new NaiveText(F("Dynamically created tab #{0}.", num))
            );
            cardTabs.SelectKey(key);
        };
        page.Add(new NaiveCard(T("Addable & Closable Card Tabs")).Body(cardTabs));

        // 4. Placement (Top / Bottom / Left / Right) & BeforeLeave Guard
        StackPanel placementBody = GalleryHelpers.CreateVerticalStack(12.0);
        NaiveTabs placedTabs = new NaiveTabs()
            .SetType(NaiveTabType.Line)
            .SetPlacement(NaiveTabPlacement.Left)
            .AddTab(
                "p1",
                T("General"),
                new NaiveText(T("General configuration panel (switch placement buttons above)."))
            )
            .AddTab(
                "p2",
                T("Appearance"),
                new NaiveText(T("Appearance and theme customization panel."))
            )
            .AddTab(
                "p3",
                T("Protected"),
                new NaiveText(T("Protected tab — guarded when BeforeLeave is enabled."))
            );

        NaiveSwitch guardSwitch = new(false);
        placedTabs.BeforeLeave = (nextKey, _) =>
        {
            if (guardSwitch.IsChecked && nextKey == "p3")
            {
                NaiveMessage.Warning(owner, T("BeforeLeave blocked switching to Protected tab!"));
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
            string placementLabel = captured switch
            {
                NaiveTabPlacement.Top => T("Top"),
                NaiveTabPlacement.Bottom => T("Bottom"),
                NaiveTabPlacement.Left => T("Left"),
                NaiveTabPlacement.Right => T("Right"),
                _ => captured.ToString(),
            };
            placeBtns.Add(
                GalleryHelpers.CreateActionButton(
                    placementLabel,
                    NaiveButtonType.Default,
                    secondary: false,
                    () => placedTabs.Placement = captured
                )
            );
        }

        placeBtns.Add(new NaiveText(T("Block 'Protected' (BeforeLeave):")));
        placeBtns.Add(guardSwitch);

        placementBody.Add(placeBtns);
        placementBody.Add(placedTabs);
        page.Add(
            new NaiveCard(T("Placements (Top / Bottom / Left / Right) & BeforeLeave")).Body(
                placementBody
            )
        );

        return page;
    }
}
