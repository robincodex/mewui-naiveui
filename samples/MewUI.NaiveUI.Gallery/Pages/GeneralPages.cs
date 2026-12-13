using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery.Pages;

/// <summary>
/// Builds individual Gallery showcase pages for Overview and General components
/// (Avatar, Button, Card, Divider, Dropdown, Icon, Tag, and Typography).
/// </summary>
internal static class GeneralPages
{
    /// <summary>
    /// Custom star SVG path used to demonstrate custom vector path rendering in <see cref="NaiveIcon"/>.
    /// </summary>
    private const string StarIconPath =
        "M 12 2 L 15.09 8.26 L 22 9.27 L 17 14.14 L 18.18 21.02 L 12 17.77 L 5.82 21.02 L 7 14.14 L 2 9.27 L 8.91 8.26 Z";

    /// <summary>
    /// Builds the Overview landing page summarizing the NaiveUI design system and quick interactive checks.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast and modal triggers.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildOverview(Window owner)
    {
        StackPanel page = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 18.0,
            Padding = new Thickness(28, 24, 28, 36),
        };

        page.Add(new NaiveGradientText("MewUI.NaiveUI", NaiveStatus.Success) { FontSize = 30.0 });
        page.Add(
            new NaiveText(
                "A NaiveUI design system theme pack and extended component library for Aprillz.MewUI — featuring Light/Dark runtime switching, ThemeOverrides, VSync animations, and NativeAOT compatibility."
            ).SetDepth(NaiveTypographyDepth.Depth2)
        );

        WrapPanel quickBadges = GalleryHelpers.CreateWrapRow();
        quickBadges.Add(new NaiveTag("Light & Dark Tokens", NaiveStatus.Success).Round());
        quickBadges.Add(new NaiveTag("ThemeOverrides", NaiveStatus.Info).Round());
        quickBadges.Add(new NaiveTag("Pure Vector Icons", NaiveStatus.Warning).Round());
        quickBadges.Add(new NaiveTag("net8.0 + net10.0 AOT", NaiveStatus.Default).Round());
        page.Add(quickBadges);

        WrapPanel quickActions = GalleryHelpers.CreateWrapRow();
        NaiveButton toastBtn = new NaiveButton("Trigger Success Message")
            .Type(NaiveButtonType.Primary)
            .SetIcon(NaiveIconKind.Success);
        toastBtn.Click += () =>
            NaiveMessage.Success(
                owner,
                "NaiveUI theme and OverlayLayer toast are live!",
                closable: true
            );

        NaiveButton modalBtn = new NaiveButton("Open Confirm Modal")
            .Type(NaiveButtonType.Info)
            .Secondary();
        modalBtn.Click += async () =>
        {
            bool accepted = await NaiveModal.ConfirmAsync(
                owner,
                "Switch Experience",
                "Try toggling Light/Dark mode or changing the primary accent color in the top bar!",
                NaiveStatus.Info,
                "Got it",
                "Dismiss"
            );
            NaiveMessage.Info(owner, accepted ? "Confirmed modal." : "Dismissed modal.");
        };

        quickActions.Add(toastBtn);
        quickActions.Add(modalBtn);

        page.Add(
            new NaiveCard("Quick Interactive Check")
                .Hoverable()
                .Segmented(footer: NaiveCardSegmentMode.Soft)
                .Body(quickActions)
                .SetFooter(
                    new NaiveText(
                        "Pick any component from the categorized sidebar on the left to inspect its dedicated showcase page."
                    ).SetDepth(NaiveTypographyDepth.Depth3)
                )
        );

        WrapPanel swatches = GalleryHelpers.CreateWrapRow();
        swatches.Add(
            new NaiveTag("Primary / Success", NaiveStatus.Success).SetSize(NaiveSize.Large).Strong()
        );
        swatches.Add(new NaiveTag("Info", NaiveStatus.Info).SetSize(NaiveSize.Large).Strong());
        swatches.Add(
            new NaiveTag("Warning", NaiveStatus.Warning).SetSize(NaiveSize.Large).Strong()
        );
        swatches.Add(new NaiveTag("Error", NaiveStatus.Error).SetSize(NaiveSize.Large).Strong());
        swatches.Add(
            new NaiveTag("Neutral", NaiveStatus.Default).SetSize(NaiveSize.Large).Strong()
        );
        page.Add(new NaiveCard("Semantic Palette Tokens").Body(swatches));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveAvatar"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildAvatar()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Avatar (NaiveAvatar)",
            "Displays user initials, silhouettes, or vector icons in rounded-square or circular frames."
        );

        WrapPanel sizesRow = GalleryHelpers.CreateWrapRow(14.0);
        sizesRow.Add(new NaiveAvatar().SetSize(NaiveSize.Small));
        sizesRow.Add(
            new NaiveAvatar("NU").SetSize(NaiveSize.Medium).Colors(Color.FromHex("#18A058"))
        );
        sizesRow.Add(
            new NaiveAvatar("MW").SetSize(NaiveSize.Large).Colors(Color.FromHex("#2080F0"))
        );
        sizesRow.Add(new NaiveAvatar("UI").SetDiameter(48.0).Colors(Color.FromHex("#F0A020")));
        page.Add(new NaiveCard("Sizes & Rounded Square").Body(sizesRow));

        WrapPanel roundRow = GalleryHelpers.CreateWrapRow(14.0);
        roundRow.Add(
            new NaiveAvatar("A").Round().SetSize(NaiveSize.Small).Colors(Color.FromHex("#18A058"))
        );
        roundRow.Add(
            new NaiveAvatar("NU").Round().SetSize(NaiveSize.Medium).Colors(Color.FromHex("#2080F0"))
        );
        roundRow.Add(
            new NaiveAvatar("MW").Round().SetSize(NaiveSize.Large).Colors(Color.FromHex("#D03050"))
        );
        roundRow.Add(
            new NaiveAvatar()
                .SetIcon(NaiveIconKind.Moon)
                .SetSize(NaiveSize.Large)
                .Round()
                .Colors(Color.FromHex("#722ED1"))
        );
        roundRow.Add(
            new NaiveAvatar()
                .SetIcon(NaiveIconKind.Star)
                .SetDiameter(48.0)
                .Round()
                .Colors(Color.FromHex("#F0A020"))
        );
        page.Add(
            new NaiveCard("Circular Shapes, Icons & Auto-Contrast Foregrounds").Body(roundRow)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveButton"/> and <see cref="NaiveButtonGroup"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for async loading feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildButton(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Button (NaiveButton & NaiveButtonGroup)",
            "Mirrors n-button with semantic types, soft emphasis tiers, dashed/ghost/text styles, custom colors, icons, loading wave, and joined button groups."
        );

        // 1. Basic semantic types.
        WrapPanel basicRow = GalleryHelpers.CreateWrapRow();
        basicRow.Add(new NaiveButton("Default"));
        basicRow.Add(new NaiveButton("Tertiary").Type(NaiveButtonType.Tertiary));
        basicRow.Add(new NaiveButton("Primary").Type(NaiveButtonType.Primary));
        basicRow.Add(new NaiveButton("Info").Type(NaiveButtonType.Info));
        basicRow.Add(new NaiveButton("Success").Type(NaiveButtonType.Success));
        basicRow.Add(new NaiveButton("Warning").Type(NaiveButtonType.Warning));
        basicRow.Add(new NaiveButton("Error").Type(NaiveButtonType.Error));
        page.Add(new NaiveCard("Basic Types").Body(basicRow));

        // 2. Secondary, Tertiary, Quaternary, and Text tiers.
        StackPanel emphasisStack = GalleryHelpers.CreateVerticalStack();

        WrapPanel secondaryRow = GalleryHelpers.CreateWrapRow();
        secondaryRow.Add(new NaiveButton("Secondary").Strong().Secondary());
        secondaryRow.Add(
            new NaiveButton("Primary").Type(NaiveButtonType.Primary).Strong().Secondary()
        );
        secondaryRow.Add(new NaiveButton("Info").Type(NaiveButtonType.Info).Strong().Secondary());
        secondaryRow.Add(
            new NaiveButton("Success").Type(NaiveButtonType.Success).Strong().Secondary()
        );
        secondaryRow.Add(
            new NaiveButton("Warning").Type(NaiveButtonType.Warning).Strong().Secondary()
        );
        secondaryRow.Add(new NaiveButton("Error").Type(NaiveButtonType.Error).Strong().Secondary());

        WrapPanel tertiaryRow = GalleryHelpers.CreateWrapRow();
        tertiaryRow.Add(new NaiveButton("Tertiary").Strong().Tertiary());
        tertiaryRow.Add(
            new NaiveButton("Primary").Type(NaiveButtonType.Primary).Strong().Tertiary()
        );
        tertiaryRow.Add(new NaiveButton("Info").Type(NaiveButtonType.Info).Strong().Tertiary());
        tertiaryRow.Add(
            new NaiveButton("Success").Type(NaiveButtonType.Success).Strong().Tertiary()
        );
        tertiaryRow.Add(
            new NaiveButton("Warning").Type(NaiveButtonType.Warning).Strong().Tertiary()
        );
        tertiaryRow.Add(new NaiveButton("Error").Type(NaiveButtonType.Error).Strong().Tertiary());

        WrapPanel quatAndTextRow = GalleryHelpers.CreateWrapRow();
        quatAndTextRow.Add(new NaiveButton("Quaternary").Quaternary());
        quatAndTextRow.Add(new NaiveButton("Primary").Type(NaiveButtonType.Primary).Quaternary());
        quatAndTextRow.Add(new NaiveButton("Info").Type(NaiveButtonType.Info).Quaternary());
        quatAndTextRow.Add(new NaiveButton("Text Default").AsText());
        quatAndTextRow.Add(
            new NaiveButton("Text Primary")
                .Type(NaiveButtonType.Primary)
                .AsText()
                .SetIcon(NaiveIconKind.Info)
        );
        quatAndTextRow.Add(
            new NaiveButton("Text Error").Type(NaiveButtonType.Error).AsText().Strong()
        );

        emphasisStack.Add(secondaryRow);
        emphasisStack.Add(tertiaryRow);
        emphasisStack.Add(quatAndTextRow);
        page.Add(new NaiveCard("Secondary, Tertiary, Quaternary & Text").Body(emphasisStack));

        // 3. Dashed, Ghost, and Custom Colors.
        StackPanel styleStack = GalleryHelpers.CreateVerticalStack();

        WrapPanel dashedAndGhostRow = GalleryHelpers.CreateWrapRow();
        dashedAndGhostRow.Add(new NaiveButton("Dashed").Dashed());
        dashedAndGhostRow.Add(new NaiveButton("Primary").Type(NaiveButtonType.Primary).Dashed());
        dashedAndGhostRow.Add(new NaiveButton("Info").Type(NaiveButtonType.Info).Dashed());
        dashedAndGhostRow.Add(
            new NaiveButton("Ghost Primary").Type(NaiveButtonType.Primary).Ghost()
        );
        dashedAndGhostRow.Add(
            new NaiveButton("Ghost Warning").Type(NaiveButtonType.Warning).Ghost()
        );
        dashedAndGhostRow.Add(new NaiveButton("Ghost Error").Type(NaiveButtonType.Error).Ghost());

        WrapPanel customColorRow = GalleryHelpers.CreateWrapRow();
        customColorRow.Add(
            new NaiveButton("#8A2BE2")
                .SetColor(Color.FromHex("#8A2BE2"))
                .SetIcon(NaiveIconKind.Star)
        );
        customColorRow.Add(new NaiveButton("#FF69B4").SetColor(Color.FromHex("#FF69B4")).Round());
        customColorRow.Add(
            new NaiveButton("Ghost Violet").SetColor(Color.FromHex("#8A2BE2")).Ghost()
        );
        customColorRow.Add(
            new NaiveButton("Secondary Violet")
                .SetColor(Color.FromHex("#8A2BE2"))
                .Secondary()
                .Strong()
        );
        customColorRow.Add(
            new NaiveButton("Custom Text")
                .SetColor(Color.FromHex("#FDE047"), Color.FromHex("#713F12"))
                .Strong()
        );

        styleStack.Add(dashedAndGhostRow);
        styleStack.Add(customColorRow);
        page.Add(new NaiveCard("Dashed, Ghost & Custom Colors").Body(styleStack));

        // 4. Sizes, Shapes, Icons, Loading, Disabled, and Block.
        StackPanel sizeShapeStack = GalleryHelpers.CreateVerticalStack();

        WrapPanel sizesRow = GalleryHelpers.CreateWrapRow();
        sizesRow.Add(
            new NaiveButton("Tiny 22px").Type(NaiveButtonType.Primary).Size(NaiveSize.Tiny)
        );
        sizesRow.Add(
            new NaiveButton("Small 28px").Type(NaiveButtonType.Primary).Size(NaiveSize.Small)
        );
        sizesRow.Add(
            new NaiveButton("Medium 34px").Type(NaiveButtonType.Primary).Size(NaiveSize.Medium)
        );
        sizesRow.Add(
            new NaiveButton("Large 40px").Type(NaiveButtonType.Primary).Size(NaiveSize.Large)
        );

        WrapPanel shapesRow = GalleryHelpers.CreateWrapRow();
        shapesRow.Add(new NaiveButton("Round Pill").Type(NaiveButtonType.Primary).Round());
        shapesRow.Add(
            new NaiveButton("Icon Left").Type(NaiveButtonType.Info).SetIcon(NaiveIconKind.Search)
        );
        shapesRow.Add(
            new NaiveButton("Icon Right")
                .Type(NaiveButtonType.Success)
                .Secondary()
                .SetIcon(NaiveIconKind.ChevronRight)
                .SetIconPlacement(NaiveIconPlacement.Right)
        );
        shapesRow.Add(
            new NaiveButton().Type(NaiveButtonType.Success).SetIcon(NaiveIconKind.Plus).Circle()
        );
        shapesRow.Add(
            new NaiveButton("Disabled").Type(NaiveButtonType.Primary).Also(b => b.IsEnabled = false)
        );
        shapesRow.Add(new NaiveButton("Loading...").Type(NaiveButtonType.Primary).Loading());

        NaiveButton asyncLoadBtn = new NaiveButton("Click to Load (2s)")
            .Type(NaiveButtonType.Primary)
            .Secondary();
        asyncLoadBtn.Click += () =>
        {
            if (asyncLoadBtn.IsLoading)
            {
                return;
            }

            asyncLoadBtn.IsLoading = true;
            DispatcherTimer timer = new(TimeSpan.FromSeconds(2));
            timer.Tick += () =>
            {
                timer.Stop();
                timer.Dispose();
                asyncLoadBtn.IsLoading = false;
                NaiveMessage.Success(owner, "Async button action completed!");
            };
            timer.Start();
        };
        shapesRow.Add(asyncLoadBtn);

        sizeShapeStack.Add(sizesRow);
        sizeShapeStack.Add(shapesRow);
        sizeShapeStack.Add(
            new NaiveButton("Block Full-Width Primary Button (Click for Wave)")
                .Type(NaiveButtonType.Primary)
                .Block()
        );
        page.Add(new NaiveCard("Sizes, Shapes, Icons, Loading & Block").Body(sizeShapeStack));

        // 5. Joined NaiveButtonGroup.
        WrapPanel groupRow = GalleryHelpers.CreateWrapRow(16.0);
        groupRow.Add(
            new NaiveButtonGroup()
                .Add(new NaiveButton("Left").SetIcon(NaiveIconKind.ChevronLeft))
                .Add(new NaiveButton("Middle"))
                .Add(
                    new NaiveButton("Right")
                        .SetIcon(NaiveIconKind.ChevronRight)
                        .SetIconPlacement(NaiveIconPlacement.Right)
                )
        );
        groupRow.Add(
            new NaiveButtonGroup()
                .Size(NaiveSize.Small)
                .Add(new NaiveButton("Live").Type(NaiveButtonType.Primary).Round())
                .Add(new NaiveButton("Staging").Type(NaiveButtonType.Primary).Ghost().Round())
                .Add(new NaiveButton("Archive").Type(NaiveButtonType.Primary).Ghost().Round())
        );
        groupRow.Add(
            new NaiveButtonGroup()
                .Vertical()
                .Size(NaiveSize.Small)
                .Add(new NaiveButton("Top Action"))
                .Add(new NaiveButton("Middle Action"))
                .Add(new NaiveButton("Bottom Action"))
        );
        page.Add(
            new NaiveCard("NaiveButtonGroup (Horizontal & Vertical Joined Groups)").Body(groupRow)
        );

        // 6. Built-in MewUI Button skinned by NaiveTheme StyleSheet.
        WrapPanel nativeRow = GalleryHelpers.CreateWrapRow();
        nativeRow.Add(new Button().Content("Default"));
        nativeRow.Add(new Button().Content("Tertiary").NaiveTertiary());
        nativeRow.Add(new Button().Content("Primary").NaivePrimary());
        nativeRow.Add(new Button().Content("Info").NaiveInfo());
        nativeRow.Add(new Button().Content("Success").NaiveSuccess());
        nativeRow.Add(new Button().Content("Warning").NaiveWarning());
        nativeRow.Add(new Button().Content("Error").NaiveError());
        nativeRow.Add(new Button().Content("Ghost").NaiveGhost(NaiveButtonType.Primary));
        nativeRow.Add(new Button().Content("Quaternary").NaiveQuaternary());
        nativeRow.Add(new Button().Content("Text Link").NaiveText());
        page.Add(new NaiveCard("Built-in MewUI Button + NaiveStyleSheet").Body(nativeRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveCard"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for closable card toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildCard(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Card (NaiveCard)",
            "Mirrors n-card with Cover media slots, Custom Header, HeaderExtra, Closable, Hard/Soft Segmented dividers, tinted Action bars, Embedded surfaces, and smooth Hover elevation."
        );

        // 1. Segmented card with header extra, closable, soft footer, and action bar.
        StackPanel actionRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        actionRow.Add(new NaiveButton("Cancel").Size(NaiveSize.Small).Quaternary());
        actionRow.Add(
            new NaiveButton("Publish").Type(NaiveButtonType.Primary).Size(NaiveSize.Small)
        );

        NaiveCard fullCard = new NaiveCard("Segmented Card with Action Bar")
            .Hoverable()
            .Closable()
            .Segmented(
                content: NaiveCardSegmentMode.Hard,
                footer: NaiveCardSegmentMode.Soft,
                action: NaiveCardSegmentMode.Hard
            )
            .SetHeaderExtra(
                new NaiveTag("Featured", NaiveStatus.Success).SetSize(NaiveSize.Small).Round()
            )
            .Body(
                new NaiveText(
                    "Hard content divider runs edge-to-edge under the header; Soft footer divider aligns with horizontal content padding; Action renders on a subtle tinted bottom bar."
                )
            )
            .SetFooter(
                new NaiveText("Updated 2 minutes ago · Soft segmented footer").SetDepth(
                    NaiveTypographyDepth.Depth3
                )
            )
            .SetAction(actionRow);
        fullCard.Closed += () => NaiveMessage.Info(owner, "Card close button clicked.");
        page.Add(fullCard);

        // 2. Cover card & Embedded nested card.
        WrapPanel galleryRow = GalleryHelpers.CreateWrapRow(14.0);

        NaiveCard coverCard = new NaiveCard("Card with Cover")
            .Hoverable()
            .SetSize(NaiveSize.Small)
            .SetCover(
                new GalleryHelpers.GalleryCardCoverBanner(
                    "NaiveUI Cover",
                    "Full-bleed top media slot"
                )
            )
            .Body(
                new NaiveText(
                    "The Cover slot sits flush against the top border with zero outer padding."
                ).SetDepth(NaiveTypographyDepth.Depth2)
            )
            .SetAction(new NaiveButton("Explore").Type(NaiveButtonType.Primary).AsText().Strong());
        coverCard.Width = 300.0;
        galleryRow.Add(coverCard);

        NaiveCard embeddedInner = new NaiveCard("Embedded Nested Card")
            .Embedded()
            .Bordered(false)
            .SetSize(NaiveSize.Small)
            .Body(
                new NaiveText(
                    "Embedded mode uses a subtle tinted surface ideal for nesting inside another card."
                ).SetDepth(NaiveTypographyDepth.Depth2)
            );

        StackPanel customHeaderTitle = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        customHeaderTitle.Add(
            new NaiveIcon(NaiveIconKind.Star, 18.0).SetColor(Color.FromHex("#F0A020"))
        );
        customHeaderTitle.Add(new NaiveHeading("Custom Header & Embedded", 3));

        NaiveCard hostCard = new NaiveCard()
            .SetHeader(customHeaderTitle)
            .SetSize(NaiveSize.Medium)
            .Body(embeddedInner);
        hostCard.Width = 420.0;
        galleryRow.Add(hostCard);
        page.Add(galleryRow);

        // 3. Size comparison.
        WrapPanel sizeCardsRow = GalleryHelpers.CreateWrapRow(14.0);
        foreach (NaiveSize sz in new[] { NaiveSize.Small, NaiveSize.Medium, NaiveSize.Large })
        {
            NaiveCard sc = new NaiveCard($"{sz} Card")
                .SetSize(sz)
                .Body(new NaiveText($"Padding & typography tuned for NaiveSize.{sz}."));
            sc.Width = 240.0;
            sizeCardsRow.Add(sc);
        }

        page.Add(sizeCardsRow);
        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveDivider"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDivider()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Divider (NaiveDivider)",
            "Separates content blocks with horizontal, titled, dashed, or vertical hairline rules."
        );

        StackPanel horizStack = GalleryHelpers.CreateVerticalStack(6.0);
        horizStack.Add(new NaiveText("Standard Hairline Divider"));
        horizStack.Add(new NaiveDivider());
        horizStack.Add(new NaiveDivider("Left Title", NaiveTitlePlacement.Left));
        horizStack.Add(new NaiveDivider("Centered Dashed", NaiveTitlePlacement.Center).Dashed());
        horizStack.Add(new NaiveDivider("Right Title", NaiveTitlePlacement.Right));
        page.Add(new NaiveCard("Horizontal & Titled Dividers").Body(horizStack));

        StackPanel verticalRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        verticalRow.Add(new NaiveText("Overview"));
        verticalRow.Add(new NaiveDivider().Vertical());
        verticalRow.Add(new NaiveText("Components"));
        verticalRow.Add(new NaiveDivider().Vertical().Dashed());
        verticalRow.Add(new NaiveText("Changelog"));
        page.Add(new NaiveCard("Vertical Inline Dividers").Body(verticalRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveDropdown"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for option selection toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildDropdown(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Dropdown (NaiveDropdown)",
            "Contextual overlay menu supporting icons, dividers, disabled items, and keyboard/click dismissal."
        );

        NaiveText readout = new NaiveText("Selected option: (none)").SetDepth(
            NaiveTypographyDepth.Depth3
        );

        NaiveDropdown primaryDropdown = new NaiveDropdown(
            new NaiveButton("Actions Menu")
                .Type(NaiveButtonType.Primary)
                .SetIcon(NaiveIconKind.ChevronDown)
                .SetIconPlacement(NaiveIconPlacement.Right)
        )
            .AddOption("profile", "User Profile", NaiveIconKind.User)
            .AddOption("search", "Quick Search", NaiveIconKind.Search)
            .AddOption("theme", "Toggle Theme", NaiveIconKind.Moon)
            .AddDivider()
            .AddOption("archive", "Archive (Disabled)", NaiveIconKind.Warning, disabled: true)
            .AddOption("logout", "Sign Out", NaiveIconKind.Close);
        primaryDropdown.OptionSelected += opt =>
        {
            if (opt.Key == "theme")
            {
                NaiveTheme.ToggleDarkMode();
            }

            readout.Text = $"Selected option: {opt.Label} ({opt.Key})";
            NaiveMessage.Success(owner, $"Dropdown selected: {opt.Label}");
        };

        NaiveDropdown subtleDropdown = new NaiveDropdown(
            new NaiveButton("More Options").Secondary().SetIcon(NaiveIconKind.ChevronDown)
        )
            .AddOption("copy", "Duplicate Entry", NaiveIconKind.Plus)
            .AddOption("export", "Export JSON", NaiveIconKind.File)
            .AddDivider()
            .AddOption("delete", "Delete Item", NaiveIconKind.Error);
        subtleDropdown.OptionSelected += opt =>
        {
            readout.Text = $"Selected option: {opt.Label} ({opt.Key})";
            NaiveMessage.Info(owner, $"Triggered: {opt.Label}");
        };

        StackPanel body = GalleryHelpers.CreateVerticalStack();
        WrapPanel row = GalleryHelpers.CreateWrapRow(14.0);
        row.Add(primaryDropdown);
        row.Add(subtleDropdown);
        body.Add(row);
        body.Add(readout);
        page.Add(new NaiveCard("Interactive Dropdown Menus").Body(body));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveIcon"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildIcon()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Icon (NaiveIcon & NaiveIcons)",
            "Pure PathGeometry vector icons with zero external font or bitmap assets and custom SVG path support."
        );

        WrapPanel iconsGrid = GalleryHelpers.CreateWrapRow();
        foreach (NaiveIconKind kind in Enum.GetValues<NaiveIconKind>())
        {
            if (kind == NaiveIconKind.None)
            {
                continue;
            }

            StackPanel tile = new()
            {
                Orientation = Orientation.Vertical,
                Spacing = 6.0,
                Width = 104.0,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 6),
            };
            tile.Add(new NaiveIcon(kind, 22.0));
            tile.Add(
                new NaiveText(kind.ToString())
                    .SetDepth(NaiveTypographyDepth.Depth3)
                    .Also(t =>
                    {
                        t.FontSize = 12.0;
                        t.HorizontalAlignment = HorizontalAlignment.Center;
                    })
            );
            iconsGrid.Add(tile);
        }

        page.Add(new NaiveCard("Built-in Vector Icons").Body(iconsGrid));

        WrapPanel customRow = GalleryHelpers.CreateWrapRow(18.0);
        customRow.Add(
            new NaiveIcon(NaiveIconKind.Success, 20.0).SetColor(Color.FromHex("#18A058"))
        );
        customRow.Add(new NaiveIcon(NaiveIconKind.Info, 26.0).SetColor(Color.FromHex("#2080F0")));
        customRow.Add(
            new NaiveIcon(NaiveIconKind.Warning, 32.0).SetColor(Color.FromHex("#F0A020"))
        );
        customRow.Add(new NaiveIcon(NaiveIconKind.Error, 38.0).SetColor(Color.FromHex("#D03050")));
        customRow.Add(
            new NaiveIcon()
                .SetPathData(StarIconPath, isFilled: true)
                .SetSize(32.0)
                .SetColor(Color.FromHex("#722ED1"))
        );
        page.Add(new NaiveCard("Custom Sizes, Colors & SVG PathGeometry").Body(customRow));

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveTag"/> showcase page.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for closable tag notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTag(Window owner)
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Tag (NaiveTag)",
            "Mirrors n-tag with semantic colors, pill/borderless/strong variants, sizes, icons, avatars, custom colors, closable, and animated checkable states."
        );

        WrapPanel semanticRow = GalleryHelpers.CreateWrapRow();
        semanticRow.Add(new NaiveTag("Default"));
        semanticRow.Add(new NaiveTag("Primary", NaiveStatus.Primary));
        semanticRow.Add(new NaiveTag("Success", NaiveStatus.Success));
        semanticRow.Add(new NaiveTag("Info", NaiveStatus.Info));
        semanticRow.Add(new NaiveTag("Warning", NaiveStatus.Warning));
        semanticRow.Add(new NaiveTag("Error", NaiveStatus.Error));
        page.Add(new NaiveCard("Semantic Types").Body(semanticRow));

        WrapPanel styleRow = GalleryHelpers.CreateWrapRow();
        styleRow.Add(new NaiveTag("Round Pill", NaiveStatus.Success).Round());
        styleRow.Add(new NaiveTag("Strong Bold", NaiveStatus.Primary).Strong());
        styleRow.Add(new NaiveTag("Borderless", NaiveStatus.Info).Bordered(false));
        styleRow.Add(new NaiveTag("Round Borderless", NaiveStatus.Warning).Round().Bordered(false));
        styleRow.Add(
            new NaiveTag("Very Long Tag Truncated With Ellipsis", NaiveStatus.Default)
            {
                MaxWidth = 160.0,
            }
        );
        page.Add(new NaiveCard("Shapes, Borderless & Ellipsis").Body(styleRow));

        WrapPanel sizeRow = GalleryHelpers.CreateWrapRow();
        sizeRow.Add(new NaiveTag("Small 22px", NaiveStatus.Success).SetSize(NaiveSize.Small));
        sizeRow.Add(new NaiveTag("Medium 28px", NaiveStatus.Info).SetSize(NaiveSize.Medium));
        sizeRow.Add(new NaiveTag("Large 34px", NaiveStatus.Warning).SetSize(NaiveSize.Large));
        sizeRow.Add(
            new NaiveTag("Large Round", NaiveStatus.Primary).SetSize(NaiveSize.Large).Round()
        );
        page.Add(new NaiveCard("Size Tiers").Body(sizeRow));

        WrapPanel iconAvatarRow = GalleryHelpers.CreateWrapRow();
        iconAvatarRow.Add(
            new NaiveTag("Verified", NaiveStatus.Success).SetIcon(NaiveIconKind.Success)
        );
        iconAvatarRow.Add(
            new NaiveTag("Notice", NaiveStatus.Info).SetIcon(NaiveIconKind.Info).Round()
        );
        iconAvatarRow.Add(
            new NaiveTag("Caution", NaiveStatus.Warning)
                .SetIcon(NaiveIconKind.Warning)
                .Bordered(false)
        );
        iconAvatarRow.Add(
            new NaiveTag("NaiveUI", NaiveStatus.Success)
                .Round()
                .SetAvatar("NU", Color.FromHex("#18A058"))
        );
        iconAvatarRow.Add(
            new NaiveTag("MewUI Team", NaiveStatus.Info)
                .Round()
                .SetSize(NaiveSize.Large)
                .SetAvatar("MW", Color.FromHex("#2080F0"))
                .Closable()
        );
        iconAvatarRow.Add(
            new NaiveTag("Night Mode", NaiveStatus.Default)
                .Round()
                .SetAvatar(NaiveIconKind.Moon, Color.FromHex("#722ED1"))
        );
        page.Add(new NaiveCard("Icons & Embedded Avatars").Body(iconAvatarRow));

        WrapPanel customColorRow = GalleryHelpers.CreateWrapRow();
        customColorRow.Add(
            new NaiveTag("Slate Custom").SetColor(
                background: Color.FromHex("#E2E8F0"),
                text: Color.FromHex("#334155"),
                border: Color.FromHex("#94A3B8")
            )
        );
        customColorRow.Add(
            new NaiveTag("Purple Brand")
                .Round()
                .SetColor(
                    background: Color.FromHex("#F3E8FF"),
                    text: Color.FromHex("#722ED1"),
                    border: Color.FromHex("#D3ADF7")
                )
        );
        customColorRow.Add(
            new NaiveTag("Amber Accent")
                .Strong()
                .SetColor(
                    background: Color.FromHex("#FFF7E6"),
                    text: Color.FromHex("#D46B08"),
                    border: Color.FromHex("#FFD591")
                )
        );
        customColorRow.Add(
            new NaiveTag("Solid Contrast")
                .Bordered(false)
                .SetColor(background: Color.FromHex("#1F2937"), text: Color.FromHex("#F9FAFB"))
        );
        page.Add(new NaiveCard("Custom Colors").Body(customColorRow));

        StackPanel interactiveStack = GalleryHelpers.CreateVerticalStack();
        WrapPanel interactiveRow = GalleryHelpers.CreateWrapRow();
        interactiveRow.Add(new NaiveTag("Checkable A").Checkable(true));
        interactiveRow.Add(new NaiveTag("Checkable B").Checkable(false));
        interactiveRow.Add(new NaiveTag("Round Checkable").Checkable(true).Round());

        NaiveTag closableTag = new NaiveTag("Closable Tag", NaiveStatus.Error).Closable();
        closableTag.Closed += () =>
        {
            closableTag.IsVisible = false;
            NaiveMessage.Warning(owner, "Tag closed!");
        };
        NaiveTag triggerBothTag = new NaiveTag("Close + Click", NaiveStatus.Primary)
            .Closable()
            .WithTriggerClickOnClose();
        triggerBothTag.Closed += () => NaiveMessage.Info(owner, "Closed fired!");
        triggerBothTag.Clicked += () => NaiveMessage.Success(owner, "Clicked also fired!");

        NaiveButton restoreBtn = new NaiveButton("Restore Tag").Size(NaiveSize.Tiny).Secondary();
        restoreBtn.Click += () => closableTag.IsVisible = true;

        interactiveRow.Add(closableTag);
        interactiveRow.Add(triggerBothTag);
        interactiveRow.Add(restoreBtn);

        WrapPanel disabledRow = GalleryHelpers.CreateWrapRow();
        disabledRow.Add(new NaiveTag("Disabled Default").Disabled());
        disabledRow.Add(new NaiveTag("Disabled Success", NaiveStatus.Success).Disabled());
        disabledRow.Add(new NaiveTag("Disabled Closable", NaiveStatus.Error).Closable().Disabled());
        disabledRow.Add(new NaiveTag("Disabled Checked").Checkable(true).Disabled());

        interactiveStack.Add(interactiveRow);
        interactiveStack.Add(disabledRow);
        page.Add(
            new NaiveCard("Interactive Checkable, Closable & Disabled").Body(interactiveStack)
        );

        return page;
    }

    /// <summary>
    /// Builds the dedicated <see cref="NaiveSplit"/> showcase page.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSplit()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Split (NaiveSplit)",
            "Draggable horizontal and vertical split-pane container with ratio/pixel sizing, min/max clamping, custom trigger handles, disabled mode, and nested splits."
        );

        static NaiveCard MakePane(string title, string subtitle, NaiveStatus status)
        {
            StackPanel stack = GalleryHelpers.CreateVerticalStack(6.0);
            stack.Add(new NaiveTag(title, status).SetSize(NaiveSize.Small));
            stack.Add(new NaiveText(subtitle).SetDepth(NaiveTypographyDepth.Depth2));
            return new NaiveCard().Body(stack);
        }

        // 1. Basic Horizontal Split with live size readout
        NaiveText ratioReadout = new NaiveText("Current Size: 50%").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveSplit horizontalSplit = new NaiveSplit(
            MakePane("Pane 1", "Drag the divider left or right to resize.", NaiveStatus.Success),
            MakePane("Pane 2", "Clamped between 20% and 80%.", NaiveStatus.Info),
            NaiveSplitDirection.Horizontal
        )
            .SetRange(0.2, 0.8)
            .SetSize(0.5);
        horizontalSplit.Height = 160.0;
        horizontalSplit.SplitSizeChanged += s =>
            ratioReadout.Text = $"Current Size: {s * 100.0:0.#}%";

        StackPanel horizStack = GalleryHelpers.CreateVerticalStack(8.0);
        horizStack.Add(ratioReadout);
        horizStack.Add(horizontalSplit);
        page.Add(new NaiveCard("Horizontal Split (Min 0.2 / Max 0.8)").Body(horizStack));

        // 2. Nested Split (Horizontal outer + Vertical inner)
        NaiveSplit innerVertical = new NaiveSplit(
            MakePane("Pane 2-A (Top)", "Nested vertical top pane.", NaiveStatus.Warning),
            MakePane("Pane 2-B (Bottom)", "Nested vertical bottom pane.", NaiveStatus.Error),
            NaiveSplitDirection.Vertical
        )
            .SetRange(0.25, 0.75)
            .SetSize(0.5);

        NaiveSplit nestedSplit = new NaiveSplit(
            MakePane("Pane 1 (Sidebar)", "Outer horizontal left pane.", NaiveStatus.Primary),
            innerVertical,
            NaiveSplitDirection.Horizontal
        )
            .SetRange(0.2, 0.7)
            .SetSize(0.35);
        nestedSplit.Height = 220.0;
        page.Add(new NaiveCard("Nested Horizontal + Vertical Split").Body(nestedSplit));

        // 3. Pixel-unit split + Disabled + Custom #resize-trigger
        NaiveSplit pixelSplit = new NaiveSplit(
            MakePane("Fixed 180px", "Pixel unit (Min 110px, Max 320px).", NaiveStatus.Info),
            MakePane("Flex Remainder", "Automatically fills remaining width.", NaiveStatus.Default),
            NaiveSplitDirection.Horizontal
        ).SetSizeUnit(NaiveSplitSizeUnit.Pixel, size: 180.0, min: 110.0, max: 320.0);
        pixelSplit.Height = 130.0;
        page.Add(new NaiveCard("Pixel-Unit Split (NaiveSplitSizeUnit.Pixel)").Body(pixelSplit));

        Border customHandle = new()
        {
            Background = Color.FromHex("#18A058"),
            CornerRadius = 4.0,
            Width = 10.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = new NaiveIcon(NaiveIconKind.ChevronRight, 10.0)
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            }.SetColor(Color.FromHex("#FFFFFF")),
        };

        NaiveSplit customTriggerSplit = new NaiveSplit(
            MakePane(
                "Custom Trigger Pane 1",
                "Drag the custom emerald grip bar.",
                NaiveStatus.Success
            ),
            MakePane(
                "Custom Trigger Pane 2",
                "Supplied via SetCustomTrigger(...).",
                NaiveStatus.Info
            ),
            NaiveSplitDirection.Horizontal
        )
            .SetSize(0.45)
            .SetCustomTrigger(customHandle);
        customTriggerSplit.Height = 130.0;
        page.Add(new NaiveCard("Custom #resize-trigger Handle").Body(customTriggerSplit));

        return page;
    }

    /// <summary>
    /// Builds the dedicated Typography showcase page (<see cref="NaiveHeading"/>, <see cref="NaiveText"/>, and <see cref="NaiveGradientText"/>).
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTypography()
    {
        StackPanel page = GalleryHelpers.CreatePage(
            "Typography (NaiveHeading, NaiveText & NaiveGradientText)",
            "Structured heading levels, depth-based text hierarchy, semantic inline styles, code chips, and gradient headlines."
        );

        StackPanel headingStack = GalleryHelpers.CreateVerticalStack(8.0);
        headingStack.Add(new NaiveHeading("Heading H1 (30px)", 1));
        headingStack.Add(new NaiveHeading("Heading H2 with PrefixBar (22px)", 2).PrefixBar());
        headingStack.Add(new NaiveHeading("Heading H3 (18px)", 3));
        page.Add(new NaiveCard("Headings").Body(headingStack));

        StackPanel textStack = GalleryHelpers.CreateVerticalStack(8.0);
        textStack.Add(
            new NaiveText("Depth 1 — Primary contrast copy").SetDepth(NaiveTypographyDepth.Depth1)
        );
        textStack.Add(
            new NaiveText("Depth 2 — Standard NaiveUI body text").SetDepth(
                NaiveTypographyDepth.Depth2
            )
        );
        textStack.Add(
            new NaiveText("Depth 3 — Muted caption and metadata").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );

        WrapPanel inlineRow = GalleryHelpers.CreateWrapRow();
        inlineRow.Add(new NaiveText("Success").SetStatus(NaiveStatus.Success).Strong());
        inlineRow.Add(new NaiveText("Info").SetStatus(NaiveStatus.Info).Strong());
        inlineRow.Add(new NaiveText("Warning").SetStatus(NaiveStatus.Warning).Strong());
        inlineRow.Add(new NaiveText("Error").SetStatus(NaiveStatus.Error).Strong());
        inlineRow.Add(new NaiveText("NaiveTheme.Apply()").Code());
        textStack.Add(inlineRow);
        page.Add(new NaiveCard("Text Depth & Inline Styles").Body(textStack));

        WrapPanel gradientRow = GalleryHelpers.CreateWrapRow(18.0);
        gradientRow.Add(
            new NaiveGradientText("Success Gradient", NaiveStatus.Success) { FontSize = 20.0 }
        );
        gradientRow.Add(
            new NaiveGradientText("Info Gradient", NaiveStatus.Info) { FontSize = 20.0 }
        );
        gradientRow.Add(
            new NaiveGradientText("Warning Gradient", NaiveStatus.Warning) { FontSize = 20.0 }
        );
        gradientRow.Add(
            new NaiveGradientText("Error Gradient", NaiveStatus.Error) { FontSize = 20.0 }
        );
        page.Add(new NaiveCard("Gradient Text").Body(gradientRow));

        return page;
    }
}
