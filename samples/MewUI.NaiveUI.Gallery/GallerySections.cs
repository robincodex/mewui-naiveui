using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery;

/// <summary>
/// Builds interactive NaiveUI showcase pages for the Gallery demo window.
/// </summary>
internal static class GallerySections
{
    /// <summary>
    /// Custom star SVG path used to demonstrate custom vector path rendering in <see cref="NaiveIcon"/>.
    /// </summary>
    private const string StarIconPath =
        "M 12 2 L 15.09 8.26 L 22 9.27 L 17 14.14 L 18.18 21.02 L 12 17.77 L 5.82 21.02 L 7 14.14 L 2 9.27 L 8.91 8.26 Z";

    /// <summary>
    /// Builds the Overview landing page summarizing the NaiveUI theme tokens and live showcase highlights.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast and modal triggers.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildOverview(Window owner)
    {
        StackPanel page = CreatePageStack();

        page.Add(new NaiveGradientText("MewUI.NaiveUI", NaiveStatus.Success) { FontSize = 30.0 });
        page.Add(
            new NaiveText(
                "A NaiveUI design system theme pack and extended component library for Aprillz.MewUI — extracted directly from NaiveUI-Design-Library-zh-CN.sketch with full Light/Dark runtime switching and NativeAOT support."
            ).SetDepth(NaiveTypographyDepth.Depth2)
        );

        WrapPanel quickBadges = CreateWrapRow();
        quickBadges.Add(new NaiveTag("Light & Dark Tokens", NaiveStatus.Success).Round());
        quickBadges.Add(new NaiveTag("ThemeOverrides", NaiveStatus.Info).Round());
        quickBadges.Add(new NaiveTag("Vector NaiveIcon", NaiveStatus.Warning).Round());
        quickBadges.Add(new NaiveTag("net8.0 + net10.0 AOT", NaiveStatus.Default).Round());
        page.Add(quickBadges);

        // Quick interactive action card.
        WrapPanel quickActions = CreateWrapRow();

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
                        "Use the left navigation to inspect every Phase 1 component across Light/Dark themes and custom accents."
                    ).SetDepth(NaiveTypographyDepth.Depth3)
                )
        );

        // Palette swatch preview.
        WrapPanel swatches = CreateWrapRow();
        swatches.Add(CreateSwatchTag("Primary / Success", NaiveStatus.Success));
        swatches.Add(CreateSwatchTag("Info", NaiveStatus.Info));
        swatches.Add(CreateSwatchTag("Warning", NaiveStatus.Warning));
        swatches.Add(CreateSwatchTag("Error", NaiveStatus.Error));
        swatches.Add(CreateSwatchTag("Neutral", NaiveStatus.Default));

        page.Add(new NaiveCard("Semantic Tokens").Body(swatches));

        return page;
    }

    /// <summary>
    /// Builds the Buttons showcase demonstrating both styled MewUI <see cref="Button"/> and <see cref="NaiveButton"/> variants.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for click feedback toasts.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildButtons(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Buttons", 2).PrefixBar());
        page.Add(
            new NaiveText(
                "Both native MewUI Button (via NaiveTheme StyleSheet & fluent extensions) and NaiveButton (with dashed, secondary, icon, and loading states)."
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );

        // Built-in MewUI Button skinned by NaiveTheme.
        WrapPanel nativeRow = CreateWrapRow();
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

        // NaiveButton full NaiveUI web showcase: Basic, Secondary/Tertiary/Quaternary, Dashed/Ghost/Text, Custom Color, Icons, Block, Loading, and ButtonGroup.
        StackPanel variantStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };

        WrapPanel basicNaiveRow = CreateWrapRow();
        basicNaiveRow.Add(new NaiveButton("Default"));
        basicNaiveRow.Add(new NaiveButton("Tertiary").Type(NaiveButtonType.Tertiary));
        basicNaiveRow.Add(new NaiveButton("Primary").Type(NaiveButtonType.Primary));
        basicNaiveRow.Add(new NaiveButton("Info").Type(NaiveButtonType.Info));
        basicNaiveRow.Add(new NaiveButton("Success").Type(NaiveButtonType.Success));
        basicNaiveRow.Add(new NaiveButton("Warning").Type(NaiveButtonType.Warning));
        basicNaiveRow.Add(new NaiveButton("Error").Type(NaiveButtonType.Error));

        WrapPanel secondaryRow = CreateWrapRow();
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

        WrapPanel tertiaryRow = CreateWrapRow();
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

        WrapPanel quaternaryAndTextRow = CreateWrapRow();
        quaternaryAndTextRow.Add(new NaiveButton("Quaternary").Quaternary());
        quaternaryAndTextRow.Add(
            new NaiveButton("Primary").Type(NaiveButtonType.Primary).Quaternary()
        );
        quaternaryAndTextRow.Add(new NaiveButton("Info").Type(NaiveButtonType.Info).Quaternary());
        quaternaryAndTextRow.Add(new NaiveButton("Text Default").AsText());
        quaternaryAndTextRow.Add(
            new NaiveButton("Text Primary")
                .Type(NaiveButtonType.Primary)
                .AsText()
                .SetIcon(NaiveIconKind.Info)
        );
        quaternaryAndTextRow.Add(
            new NaiveButton("Text Error").Type(NaiveButtonType.Error).AsText().Strong()
        );

        WrapPanel dashedAndGhostRow = CreateWrapRow();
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

        WrapPanel customColorRow = CreateWrapRow();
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

        WrapPanel sizesRow = CreateWrapRow();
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

        WrapPanel shapesRow = CreateWrapRow();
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

        variantStack.Add(basicNaiveRow);
        variantStack.Add(secondaryRow);
        variantStack.Add(tertiaryRow);
        variantStack.Add(quaternaryAndTextRow);
        variantStack.Add(dashedAndGhostRow);
        variantStack.Add(customColorRow);
        variantStack.Add(sizesRow);
        variantStack.Add(shapesRow);
        variantStack.Add(
            new NaiveButton("Block Full-Width Primary Button (Click for Wave)")
                .Type(NaiveButtonType.Primary)
                .Block()
        );

        page.Add(new NaiveCard("NaiveButton Complete Variants (n-button)").Body(variantStack));

        // NaiveButtonGroup showcase (Horizontal, Round, and Vertical joined groups).
        WrapPanel groupRow = CreateWrapRow();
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
        return page;
    }

    /// <summary>
    /// Builds the Tags and Avatars showcase section.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for closable tag notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTagsAndAvatars(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Tags & Avatars", 2).PrefixBar());

        WrapPanel semanticTags = CreateWrapRow();
        semanticTags.Add(new NaiveTag("Default"));
        semanticTags.Add(new NaiveTag("Primary", NaiveStatus.Primary));
        semanticTags.Add(new NaiveTag("Success", NaiveStatus.Success));
        semanticTags.Add(new NaiveTag("Info", NaiveStatus.Info));
        semanticTags.Add(new NaiveTag("Warning", NaiveStatus.Warning));
        semanticTags.Add(new NaiveTag("Error", NaiveStatus.Error));

        WrapPanel styleTags = CreateWrapRow();
        styleTags.Add(new NaiveTag("Round Pill", NaiveStatus.Success).Round());
        styleTags.Add(new NaiveTag("Strong Bold", NaiveStatus.Primary).Strong());
        styleTags.Add(new NaiveTag("Borderless", NaiveStatus.Info).Bordered(false));
        styleTags.Add(
            new NaiveTag("Round Borderless", NaiveStatus.Warning).Round().Bordered(false)
        );
        styleTags.Add(
            new NaiveTag("Very Long Tag Truncated With Ellipsis", NaiveStatus.Default)
            {
                MaxWidth = 150.0,
            }
        );

        WrapPanel sizeTags = CreateWrapRow();
        sizeTags.Add(new NaiveTag("Small 22px", NaiveStatus.Success).SetSize(NaiveSize.Small));
        sizeTags.Add(new NaiveTag("Medium 28px", NaiveStatus.Info).SetSize(NaiveSize.Medium));
        sizeTags.Add(new NaiveTag("Large 34px", NaiveStatus.Warning).SetSize(NaiveSize.Large));
        sizeTags.Add(
            new NaiveTag("Large Round", NaiveStatus.Primary).SetSize(NaiveSize.Large).Round()
        );

        WrapPanel iconAndAvatarTags = CreateWrapRow();
        iconAndAvatarTags.Add(
            new NaiveTag("Verified", NaiveStatus.Success).SetIcon(NaiveIconKind.Success)
        );
        iconAndAvatarTags.Add(
            new NaiveTag("Notice", NaiveStatus.Info).SetIcon(NaiveIconKind.Info).Round()
        );
        iconAndAvatarTags.Add(
            new NaiveTag("Caution", NaiveStatus.Warning)
                .SetIcon(NaiveIconKind.Warning)
                .Bordered(false)
        );
        iconAndAvatarTags.Add(
            new NaiveTag("NaiveUI", NaiveStatus.Success)
                .Round()
                .SetAvatar("NU", Color.FromHex("#18A058"))
        );
        iconAndAvatarTags.Add(
            new NaiveTag("MewUI Team", NaiveStatus.Info)
                .Round()
                .SetSize(NaiveSize.Large)
                .SetAvatar("MW", Color.FromHex("#2080F0"))
                .Closable()
        );
        iconAndAvatarTags.Add(
            new NaiveTag("Night Mode", NaiveStatus.Default)
                .Round()
                .SetAvatar(NaiveIconKind.Moon, Color.FromHex("#722ED1"))
        );

        WrapPanel customColorTags = CreateWrapRow();
        customColorTags.Add(
            new NaiveTag("Slate Custom").SetColor(
                background: Color.FromHex("#E2E8F0"),
                text: Color.FromHex("#334155"),
                border: Color.FromHex("#94A3B8")
            )
        );
        customColorTags.Add(
            new NaiveTag("Purple Brand")
                .Round()
                .SetColor(
                    background: Color.FromHex("#F3E8FF"),
                    text: Color.FromHex("#722ED1"),
                    border: Color.FromHex("#D3ADF7")
                )
        );
        customColorTags.Add(
            new NaiveTag("Amber Accent")
                .Strong()
                .SetColor(
                    background: Color.FromHex("#FFF7E6"),
                    text: Color.FromHex("#D46B08"),
                    border: Color.FromHex("#FFD591")
                )
        );
        customColorTags.Add(
            new NaiveTag("Solid Contrast")
                .Bordered(false)
                .SetColor(background: Color.FromHex("#1F2937"), text: Color.FromHex("#F9FAFB"))
        );

        WrapPanel disabledTags = CreateWrapRow();
        disabledTags.Add(new NaiveTag("Disabled Default").Disabled());
        disabledTags.Add(new NaiveTag("Disabled Success", NaiveStatus.Success).Disabled());
        disabledTags.Add(
            new NaiveTag("Disabled Closable", NaiveStatus.Error).Closable().Disabled()
        );
        disabledTags.Add(new NaiveTag("Disabled Checked").Checkable(true).Disabled());

        WrapPanel interactiveTags = CreateWrapRow();
        NaiveTag checkTag1 = new NaiveTag("Checkable A").Checkable(true);
        NaiveTag checkTag2 = new NaiveTag("Checkable B").Checkable(false);
        NaiveTag checkTag3 = new NaiveTag("Round Checkable").Checkable(true).Round();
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

        interactiveTags.Add(checkTag1);
        interactiveTags.Add(checkTag2);
        interactiveTags.Add(checkTag3);
        interactiveTags.Add(closableTag);
        interactiveTags.Add(triggerBothTag);
        interactiveTags.Add(restoreBtn);

        StackPanel tagContent = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        tagContent.Add(semanticTags);
        tagContent.Add(styleTags);
        tagContent.Add(sizeTags);
        tagContent.Add(iconAndAvatarTags);
        tagContent.Add(customColorTags);
        tagContent.Add(disabledTags);
        tagContent.Add(interactiveTags);
        page.Add(new NaiveCard("NaiveTag Complete Variants (n-tag)").Body(tagContent));

        // Avatars.
        WrapPanel avatarRow = CreateWrapRow();
        avatarRow.Add(new NaiveAvatar().SetSize(NaiveSize.Small));
        avatarRow.Add(
            new NaiveAvatar("NU").SetSize(NaiveSize.Medium).Colors(Color.FromHex("#18A058"))
        );
        avatarRow.Add(
            new NaiveAvatar("MW").SetSize(NaiveSize.Large).Round().Colors(Color.FromHex("#2080F0"))
        );
        avatarRow.Add(
            new NaiveAvatar("UI").SetDiameter(48.0).Round().Colors(Color.FromHex("#F0A020"))
        );
        avatarRow.Add(
            new NaiveAvatar()
                .SetIcon(NaiveIconKind.Moon)
                .SetSize(NaiveSize.Large)
                .Round()
                .Colors(Color.FromHex("#722ED1"))
        );

        page.Add(new NaiveCard("NaiveAvatar").Body(avatarRow));
        return page;
    }

    /// <summary>
    /// Builds the Cards and Dividers showcase section.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for closable card toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildCardsAndDividers(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Cards & Dividers", 2).PrefixBar());
        page.Add(
            new NaiveText(
                "NaiveCard mirrors NaiveUI n-card with Cover, Custom Header, HeaderExtra, Closable, Hard/Soft Segmented dividers, Tinted Action bar, Embedded surfaces, and smooth Hover elevation."
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );

        // 1. Segmented Card with HeaderExtra, Closable, Soft Footer divider, and full-bleed tinted Action bar.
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

        // 2. Cover Card + Embedded Card side-by-side.
        WrapPanel cardGalleryRow = CreateWrapRow();

        NaiveCard coverCard = new NaiveCard("Card with Cover")
            .Hoverable()
            .SetSize(NaiveSize.Small)
            .SetCover(new GalleryCardCoverBanner("NaiveUI Cover", "Full-bleed top media slot"))
            .Body(
                new NaiveText(
                    "The Cover slot sits flush against the top border with zero outer padding."
                ).SetDepth(NaiveTypographyDepth.Depth2)
            )
            .SetAction(new NaiveButton("Explore").Type(NaiveButtonType.Primary).AsText().Strong());
        coverCard.Width = 300.0;
        cardGalleryRow.Add(coverCard);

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
        cardGalleryRow.Add(hostCard);

        page.Add(cardGalleryRow);

        // 3. Size comparison (Small / Medium / Large).
        WrapPanel sizeCardsRow = CreateWrapRow();
        foreach (NaiveSize sz in new[] { NaiveSize.Small, NaiveSize.Medium, NaiveSize.Large })
        {
            NaiveCard sc = new NaiveCard($"{sz} Card")
                .SetSize(sz)
                .Body(new NaiveText($"Padding & typography tuned for NaiveSize.{sz}."));
            sc.Width = 235.0;
            sizeCardsRow.Add(sc);
        }

        page.Add(sizeCardsRow);

        StackPanel dividerStack = new() { Orientation = Orientation.Vertical, Spacing = 6.0 };
        dividerStack.Add(new NaiveText("Standard Hairline Divider"));
        dividerStack.Add(new NaiveDivider());
        dividerStack.Add(new NaiveDivider("Left Title", NaiveTitlePlacement.Left));
        dividerStack.Add(new NaiveDivider("Centered Dashed", NaiveTitlePlacement.Center).Dashed());
        dividerStack.Add(new NaiveDivider("Right Title", NaiveTitlePlacement.Right));

        StackPanel verticalRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        verticalRow.Add(new NaiveText("Item A"));
        verticalRow.Add(new NaiveDivider().Vertical());
        verticalRow.Add(new NaiveText("Item B"));
        verticalRow.Add(new NaiveDivider().Vertical().Dashed());
        verticalRow.Add(new NaiveText("Item C"));
        dividerStack.Add(verticalRow);

        page.Add(new NaiveCard("NaiveDivider").Body(dividerStack));
        return page;
    }

    /// <summary>
    /// Builds the Typography, Gradient Text, and Vector Icon showcase section.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTypographyAndIcons()
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Typography & Vector Icons", 2).PrefixBar());

        StackPanel typoStack = new() { Orientation = Orientation.Vertical, Spacing = 8.0 };
        typoStack.Add(new NaiveHeading("Heading H1 (30px)", 1));
        typoStack.Add(new NaiveHeading("Heading H2 (22px)", 2).PrefixBar());
        typoStack.Add(new NaiveHeading("Heading H3 (18px)", 3));
        typoStack.Add(
            new NaiveText("Depth 1 — Primary contrast copy").SetDepth(NaiveTypographyDepth.Depth1)
        );
        typoStack.Add(
            new NaiveText("Depth 2 — Standard NaiveUI body text").SetDepth(
                NaiveTypographyDepth.Depth2
            )
        );
        typoStack.Add(
            new NaiveText("Depth 3 — Muted caption and metadata").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );

        WrapPanel inlineRow = CreateWrapRow();
        inlineRow.Add(new NaiveText("Success").SetStatus(NaiveStatus.Success).Strong());
        inlineRow.Add(new NaiveText("Info").SetStatus(NaiveStatus.Info).Strong());
        inlineRow.Add(new NaiveText("Warning").SetStatus(NaiveStatus.Warning).Strong());
        inlineRow.Add(new NaiveText("Error").SetStatus(NaiveStatus.Error).Strong());
        inlineRow.Add(new NaiveText("NaiveTheme.Apply()").Code());
        typoStack.Add(inlineRow);

        WrapPanel gradientRow = CreateWrapRow();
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
        typoStack.Add(gradientRow);

        page.Add(new NaiveCard("NaiveHeading, NaiveText & NaiveGradientText").Body(typoStack));

        // Vector icons showcase.
        WrapPanel iconsGrid = CreateWrapRow();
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
                Width = 96.0,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 4),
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

        // Custom SVG path icon example.
        StackPanel customTile = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 6.0,
            Width = 96.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 4, 0, 4),
        };
        customTile.Add(
            new NaiveIcon()
                .SetPathData(StarIconPath, isFilled: true)
                .SetSize(22.0)
                .SetColor(Color.FromHex("#F0A020"))
        );
        customTile.Add(
            new NaiveText("Custom SVG")
                .SetDepth(NaiveTypographyDepth.Depth3)
                .Also(t =>
                {
                    t.FontSize = 12.0;
                    t.HorizontalAlignment = HorizontalAlignment.Center;
                })
        );
        iconsGrid.Add(customTile);

        page.Add(new NaiveCard("Built-in & Custom SVG Path Icons (NaiveIcon)").Body(iconsGrid));
        return page;
    }

    /// <summary>
    /// Builds the Form Inputs showcase demonstrating NaiveUI-skinned MewUI entry controls.
    /// </summary>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildFormInputs()
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Form Inputs", 2).PrefixBar());
        page.Add(
            new NaiveText(
                "Native MewUI inputs automatically receive NaiveUI borders, hover/focus emerald rings, dark translucent fills, and validation statuses."
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );

        // NaiveInput & NaiveInputGroup complete showcase matching n-input.
        StackPanel naiveInputStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };

        naiveInputStack.Add(
            new NaiveInput("Search keywords...")
                .Clearable()
                .SetPrefix(NaiveIconKind.Search)
                .SetValue("MewUI.NaiveUI")
                .SetSize(NaiveSize.Medium)
        );
        naiveInputStack.Add(
            new NaiveInput("Amount").Clearable().SetPrefix("$").SetSuffix("USD").SetValue("128.00")
        );
        naiveInputStack.Add(
            new NaiveInput("Password (click eye to toggle)")
                .AsPassword(NaivePasswordRevealMode.Click)
                .Clearable()
                .SetValue("NaiveUI-2026")
        );
        naiveInputStack.Add(
            new NaiveInput("Password (hold eye to reveal)")
                .AsPassword(NaivePasswordRevealMode.MouseDown)
                .SetValue("HoldToPeek!")
        );
        naiveInputStack.Add(
            new NaiveInput("Max 30 characters with live counter")
                .Clearable()
                .SetMaxLength(30)
                .ShowCounter()
                .SetValue("NativeAOT ready")
        );
        naiveInputStack.Add(
            new NaiveInput("Digits only (allow-input)")
                .SetAllowInput(s => s.All(char.IsDigit))
                .SetValue("20261210")
        );
        naiveInputStack.Add(
            new NaiveInput("Loading state...").Loading().SetValue("Checking availability")
        );
        naiveInputStack.Add(new NaiveInput().AsPair("→", "Start host", "End host").Clearable());

        WrapPanel inputSizesRow = CreateWrapRow();
        inputSizesRow.Add(
            new NaiveInput("Small (28px)") { Width = 180.0 }
                .SetSize(NaiveSize.Small)
                .Round()
        );
        inputSizesRow.Add(
            new NaiveInput("Medium (34px)") { Width = 180.0 }
                .SetSize(NaiveSize.Medium)
                .Round()
        );
        inputSizesRow.Add(
            new NaiveInput("Large (40px)") { Width = 180.0 }
                .SetSize(NaiveSize.Large)
                .Round()
        );
        naiveInputStack.Add(inputSizesRow);

        WrapPanel inputStatesRow = CreateWrapRow();
        inputStatesRow.Add(
            new NaiveInput("Warning status") { Width = 180.0 }.SetStatus(NaiveStatus.Warning)
        );
        inputStatesRow.Add(
            new NaiveInput("Error status") { Width = 180.0 }.SetStatus(NaiveStatus.Error)
        );
        inputStatesRow.Add(
            new NaiveInput { Width = 180.0 }
                .SetValue("Disabled")
                .Disabled()
        );
        naiveInputStack.Add(inputStatesRow);

        naiveInputStack.Add(
            new NaiveInput("Write a multi-line note...")
                .AsTextarea(rows: 3)
                .SetMaxLength(120)
                .ShowCounter()
                .SetValue("NaiveInput supports multi-line textareas with live character count.")
        );

        // InputGroup examples matching n-input-group + n-input-group-label.
        NaiveInputGroup urlGroup = new NaiveInputGroup()
            .Add(new NaiveInputGroupLabel("https://"))
            .Add(new NaiveInput("naiveui") { Width = 180.0 }.SetValue("www.naiveui"))
            .Add(new NaiveInputGroupLabel(".com"));

        NaiveInputGroup searchGroup = new NaiveInputGroup()
            .Add(new NaiveInput("Search docs...") { Width = 220.0 }.Clearable())
            .Add(new NaiveButton("Search").Type(NaiveButtonType.Primary));

        WrapPanel groupRow = CreateWrapRow();
        groupRow.Add(urlGroup);
        groupRow.Add(searchGroup);
        naiveInputStack.Add(new NaiveDivider("NaiveInputGroup & NaiveInputGroupLabel"));
        naiveInputStack.Add(groupRow);

        page.Add(new NaiveCard("NaiveInput & NaiveInputGroup (n-input)").Body(naiveInputStack));

        // NaiveInputNumber complete showcase matching n-input-number.
        StackPanel numShowcase = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        NaiveText numReadout = new NaiveText("Price: $ 1,250.50").SetDepth(
            NaiveTypographyDepth.Depth3
        );

        WrapPanel numRow1 = CreateWrapRow();
        numRow1.Add(new NaiveInputNumber(42).SetRange(0, 100).SetStep(1).Clearable());
        numRow1.Add(
            new NaiveInputNumber(12.50m)
                .SetRange(0, 100)
                .SetStep(0.25m)
                .SetPrecision(2)
                .SetButtonPlacement(NaiveInputNumberButtonPlacement.Both)
        );
        numRow1.Add(new NaiveInputNumber(100).ShowButtons(false).SetSuffix("kg").Clearable());
        numShowcase.Add(numRow1);

        NaiveInputNumber currencyNum = new NaiveInputNumber(1250.50m) { Width = 220.0 }
            .SetRange(0, 1000000)
            .SetStep(50)
            .SetPrecision(2)
            .SetPrefix("$")
            .SetFormatAndParse(
                v =>
                    v.HasValue
                        ? v.Value.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)
                        : string.Empty,
                raw =>
                {
                    string cleaned = raw.Replace(",", "").Replace("$", "").Trim();
                    return decimal.TryParse(
                        cleaned,
                        System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out decimal d
                    )
                        ? d
                        : null;
                }
            );
        currencyNum.ValueChanged += v =>
            numReadout.Text = v.HasValue ? $"Price: $ {v.Value:N2}" : "Price: (empty)";

        WrapPanel numRow2 = CreateWrapRow();
        numRow2.Add(currencyNum);
        numRow2.Add(
            new NaiveInputNumber(4).SetStep(2).SetValidator(v => v % 2 == 0).SetSuffix("even")
        );
        numRow2.Add(
            new NaiveInputNumber(10).SetSize(NaiveSize.Small).SetStatus(NaiveStatus.Warning)
        );
        numRow2.Add(new NaiveInputNumber(99).SetSize(NaiveSize.Large).SetStatus(NaiveStatus.Error));
        numRow2.Add(new NaiveInputNumber(7).Disabled());
        numShowcase.Add(numRow2);
        numShowcase.Add(numReadout);

        page.Add(new NaiveCard("NaiveInputNumber (n-input-number)").Body(numShowcase));

        // Native built-in MewUI inputs themed automatically by NaiveTheme.
        StackPanel textStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };
        textStack.Add(
            new TextBox { Placeholder = "Small Input (28px)", Width = 340.0 }.NaiveSize(
                NaiveSize.Small
            )
        );
        textStack.Add(
            new TextBox { Placeholder = "Default Medium Input (34px)", Width = 340.0 }.NaiveSize(
                NaiveSize.Medium
            )
        );
        textStack.Add(
            new TextBox { Placeholder = "Large Round Input (40px)", Width = 340.0 }
                .NaiveSize(NaiveSize.Large)
                .NaiveRound(NaiveSize.Large)
        );
        textStack.Add(
            new TextBox { Placeholder = "Warning validation state", Width = 340.0 }.NaiveStatus(
                NaiveStatus.Warning
            )
        );
        textStack.Add(
            new TextBox { Placeholder = "Error validation state", Width = 340.0 }.NaiveStatus(
                NaiveStatus.Error
            )
        );
        textStack.Add(
            new TextBox
            {
                Text = "Disabled input",
                IsEnabled = false,
                Width = 340.0,
            }
        );
        textStack.Add(new PasswordBox { Placeholder = "Password input", Width = 340.0 });
        textStack.Add(
            new MultiLineTextBox
            {
                Placeholder = "Multi-line textarea...",
                Width = 340.0,
                Height = 80.0,
            }
        );

        page.Add(new NaiveCard("TextBox, PasswordBox & MultiLineTextBox").Body(textStack));

        // NaiveAutoComplete complete showcase matching n-auto-complete.
        StackPanel acStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };

        NaiveAutoComplete emailAc = new NaiveAutoComplete("Type your email (e.g. alice)...")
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

        NaiveAutoComplete groupedAc = new NaiveAutoComplete("Grouped & Custom Option Render...")
            .Clearable()
            .WithBlurAfterSelect()
            .SetGroupedOptions([
                new NaiveAutoCompleteGroupOption(
                    "Desktop & UI",
                    [
                        new NaiveAutoCompleteOption("Aprillz.MewUI", "Aprillz.MewUI", Tag: "Core"),
                        new NaiveAutoCompleteOption("MewUI.NaiveUI", "MewUI.NaiveUI", Tag: "Theme"),
                        new NaiveAutoCompleteOption(
                            "Legacy WinForms (Disabled)",
                            "WinForms",
                            Disabled: true,
                            Tag: "Old"
                        ),
                    ]
                ),
                new NaiveAutoCompleteGroupOption(
                    "Runtimes",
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

        NaiveAutoComplete getShowAc = new NaiveAutoComplete(
            "Shows suggestions only after typing '@'"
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

        WrapPanel acVariantsRow = CreateWrapRow();
        NaiveAutoComplete smallAc = new NaiveAutoComplete("Small 28px")
            .SetSize(NaiveSize.Small)
            .SetOptions(["Apple", "Apricot", "Avocado"]);
        smallAc.Width = 175.0;

        NaiveAutoComplete roundLoadAc = new NaiveAutoComplete("Loading + Round")
            .Round()
            .Loading()
            .SetOptions(["Searching..."]);
        roundLoadAc.Width = 175.0;

        NaiveAutoComplete warnAc = new NaiveAutoComplete("Warning status")
            .SetStatus(NaiveStatus.Warning)
            .SetOptions(["Check value"]);
        warnAc.Width = 175.0;

        NaiveAutoComplete errAc = new NaiveAutoComplete("Error status")
            .SetStatus(NaiveStatus.Error)
            .SetOptions(["Fix error"]);
        errAc.Width = 175.0;

        NaiveAutoComplete disabledAc = new NaiveAutoComplete("Disabled")
            .SetValue("Disabled autocomplete")
            .Disabled();
        disabledAc.Width = 175.0;

        acVariantsRow.Add(smallAc);
        acVariantsRow.Add(roundLoadAc);
        acVariantsRow.Add(warnAc);
        acVariantsRow.Add(errAc);
        acVariantsRow.Add(disabledAc);

        acStack.Add(emailAc);
        acStack.Add(groupedAc);
        acStack.Add(getShowAc);
        acStack.Add(acVariantsRow);

        page.Add(new NaiveCard("NaiveAutoComplete (n-auto-complete)").Body(acStack));

        // NaiveSelect complete showcase matching n-select.
        StackPanel selectStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        NaiveText selectReadout = new NaiveText(
            "Select an option above to inspect selected value."
        ).SetDepth(NaiveTypographyDepth.Depth3);

        WrapPanel selectRow1 = CreateWrapRow();
        NaiveSelect basicSelect = new NaiveSelect("Select a song...")
            .Clearable()
            .SetOptions([
                new NaiveSelectOption("Drive My Car", "song0"),
                new NaiveSelectOption("Norwegian Wood", "song1"),
                new NaiveSelectOption("You Won't See Me (Disabled)", "song2", Disabled: true),
                new NaiveSelectOption("Nowhere Man", "song3"),
                new NaiveSelectOption("Michelle", "song4"),
                new NaiveSelectOption("In My Life", "song5"),
                new NaiveSelectOption("Run For Your Life", "song6"),
            ]);
        basicSelect.Width = 230.0;
        basicSelect.ValueChanged += (val, opt) =>
            selectReadout.Text = opt is not null
                ? $"Selected: {opt.Label} ({val})"
                : "Selected: (none)";

        NaiveSelect groupedSelect = new NaiveSelect("Grouped Options...")
            .Clearable()
            .SetGroupedOptions([
                new NaiveSelectGroupOption(
                    "Frontend",
                    [
                        new NaiveSelectOption("Aprillz.MewUI", "mewui"),
                        new NaiveSelectOption("MewUI.NaiveUI", "naiveui"),
                    ]
                ),
                new NaiveSelectGroupOption(
                    "Runtimes",
                    [
                        new NaiveSelectOption(".NET 10", "net10"),
                        new NaiveSelectOption(".NET 8 LTS", "net8"),
                        new NaiveSelectOption(".NET Framework (Disabled)", "netfx", Disabled: true),
                    ]
                ),
            ])
            .SetValue("naiveui");
        groupedSelect.Width = 230.0;

        selectRow1.Add(basicSelect);
        selectRow1.Add(groupedSelect);

        WrapPanel selectRow2 = CreateWrapRow();
        NaiveSelect multiSelect = new NaiveSelect("Multiple tags...")
            .Multiple()
            .Clearable()
            .SetOptions(["Vue 3", "React", "Solid", "MewUI", "Direct2D", "NativeAOT"])
            .SetValues(["MewUI", "Direct2D"]);
        multiSelect.Width = 250.0;

        NaiveSelect maxTagSelect = new NaiveSelect("MaxTagCount = 2...")
            .Multiple()
            .Clearable()
            .SetMaxTagCount(2)
            .SetOptions(["Alpha", "Beta", "Gamma", "Delta", "Epsilon"])
            .SetValues(["Alpha", "Beta", "Gamma", "Delta"]);
        maxTagSelect.Width = 230.0;

        NaiveSelect responsiveSelect = new NaiveSelect("Responsive tags...")
            .Multiple()
            .ResponsiveMaxTagCount()
            .Clearable()
            .SetOptions([
                "Design System",
                "NaiveUI Theme",
                "Dark Mode",
                "Typography",
                "Vector Icons",
            ])
            .SetValues(["Design System", "NaiveUI Theme", "Dark Mode", "Typography"]);
        responsiveSelect.Width = 240.0;

        selectRow2.Add(multiSelect);
        selectRow2.Add(maxTagSelect);
        selectRow2.Add(responsiveSelect);

        WrapPanel selectRow3 = CreateWrapRow();
        NaiveSelect filterTagSelect = new NaiveSelect("Filterable + Create Tag...")
            .Multiple()
            .Filterable()
            .Tag()
            .Clearable()
            .SetOptions(["C#", "F#", "NativeAOT", "Direct2D"])
            .SetValues(["C#"]);
        filterTagSelect.Width = 260.0;

        NaiveSelectOption[] remoteCatalog =
        [
            new("Alabama", "al"),
            new("Alaska", "ak"),
            new("Arizona", "az"),
            new("California", "ca"),
            new("Colorado", "co"),
            new("Delaware", "de"),
            new("Florida", "fl"),
        ];
        NaiveSelect remoteSelect = new NaiveSelect("Remote search (type state)...")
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

        selectRow3.Add(filterTagSelect);
        selectRow3.Add(remoteSelect);

        NaiveButton slotSelectAllBtn = new NaiveButton("Select All")
            .Size(NaiveSize.Tiny)
            .Secondary();
        NaiveButton slotClearBtn = new NaiveButton("Clear").Size(NaiveSize.Tiny).Quaternary();
        StackPanel slotActionRow = new() { Orientation = Orientation.Horizontal, Spacing = 8.0 };
        slotActionRow.Add(slotSelectAllBtn);
        slotActionRow.Add(slotClearBtn);

        NaiveSelect customSlotSelect = new NaiveSelect(
            "Custom RenderOption, RenderTag, #header & #action..."
        )
            .Multiple()
            .Clearable()
            .SetOptions([
                new NaiveSelectOption("Core", "core", Tag: "Stable"),
                new NaiveSelectOption("Theme", "theme", Tag: "Light/Dark"),
                new NaiveSelectOption("Overlay", "overlay", Tag: "VSync"),
                new NaiveSelectOption("AOT", "aot", Tag: "net10.0"),
            ])
            .SetValues(["core", "theme"])
            .SetHeader(new NaiveText("Quick Select Packages").SetDepth(NaiveTypographyDepth.Depth3))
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

        WrapPanel selectVariantsRow = CreateWrapRow();
        NaiveSelect smallSelect = new NaiveSelect("Small 28px")
            .SetSize(NaiveSize.Small)
            .SetShowCheckmark(false)
            .SetOptions(["One", "Two", "Three"])
            .SetValue("One");
        smallSelect.Width = 140.0;

        NaiveSelect warnSelect = new NaiveSelect("Warning")
            .SetStatus(NaiveStatus.Warning)
            .SetOptions(["Warning Option"]);
        warnSelect.Width = 140.0;

        NaiveSelect errSelect = new NaiveSelect("Error")
            .SetStatus(NaiveStatus.Error)
            .SetOptions(["Error Option"]);
        errSelect.Width = 140.0;

        NaiveSelect loadingSelect = new NaiveSelect("Loading...").Loading();
        loadingSelect.Width = 140.0;

        NaiveSelect disabledSelect = new NaiveSelect("Disabled")
            .SetOptions(["Locked"])
            .SetValue("Locked")
            .Disabled();
        disabledSelect.Width = 140.0;

        selectVariantsRow.Add(smallSelect);
        selectVariantsRow.Add(warnSelect);
        selectVariantsRow.Add(errSelect);
        selectVariantsRow.Add(loadingSelect);
        selectVariantsRow.Add(disabledSelect);

        NaiveSelect protocolSelect = new NaiveSelect()
            .SetOptions(["https://", "http://"])
            .SetValue("https://");
        protocolSelect.Width = 104.0;
        NaiveInput domainGroupInput = new("www.naiveui") { Width = 170.0 };
        NaiveInputGroup urlSelectGroup = new NaiveInputGroup()
            .Add(protocolSelect)
            .Add(domainGroupInput)
            .Add(new NaiveInputGroupLabel(".com"));

        selectStack.Add(selectRow1);
        selectStack.Add(selectReadout);
        selectStack.Add(selectRow2);
        selectStack.Add(selectRow3);
        selectStack.Add(customSlotSelect);
        selectStack.Add(selectVariantsRow);
        selectStack.Add(urlSelectGroup);

        page.Add(new NaiveCard("NaiveSelect (n-select)").Body(selectStack));

        // Numeric, Select, CheckBox, Radio, Switch.
        StackPanel choiceStack = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };

        WrapPanel numAndSelect = CreateWrapRow();
        numAndSelect.Add(
            new NumericUpDown
            {
                Minimum = 0,
                Maximum = 100,
                Value = 42,
                Step = 1,
                Width = 160.0,
            }
        );
        numAndSelect.Add(
            new ComboBox
            {
                Width = 220.0,
                Placeholder = "Select a song...",
                ItemsSource = ItemsView.Create(
                    new[]
                    {
                        "Drive My Car",
                        "Norwegian Wood",
                        "You Won't See Me",
                        "Nowhere Man",
                        "Michelle",
                    }
                ),
                SelectedIndex = 0,
            }
        );
        choiceStack.Add(numAndSelect);

        WrapPanel checksRow = CreateWrapRow();
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = "Checked" },
                IsChecked = true,
            }
        );
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = "Unchecked" },
                IsChecked = false,
            }
        );
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = "Indeterminate" },
                IsThreeState = true,
                IsChecked = null,
            }
        );
        checksRow.Add(
            new CheckBox
            {
                Content = new TextBlock { Text = "Disabled" },
                IsChecked = true,
                IsEnabled = false,
            }
        );
        choiceStack.Add(checksRow);

        WrapPanel radiosRow = CreateWrapRow();
        radiosRow.Add(
            new RadioButton
            {
                GroupName = "NaiveGalleryRadio",
                Content = new TextBlock { Text = "Option A" },
                IsChecked = true,
            }
        );
        radiosRow.Add(
            new RadioButton
            {
                GroupName = "NaiveGalleryRadio",
                Content = new TextBlock { Text = "Option B" },
            }
        );
        radiosRow.Add(
            new RadioButton
            {
                GroupName = "NaiveGalleryRadio",
                Content = new TextBlock { Text = "Disabled" },
                IsEnabled = false,
            }
        );
        choiceStack.Add(radiosRow);

        page.Add(
            new NaiveCard("NumericUpDown, ComboBox, CheckBox & RadioButton").Body(choiceStack)
        );

        // Dedicated NaiveSwitch showcase matching NaiveUI web n-switch (rubber-band glide, shapes, text, icons, loading).
        StackPanel switchShowcase = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };

        WrapPanel switchBasicRow = CreateWrapRow();
        switchBasicRow.Add(new NaiveSwitch(true).Size(NaiveSize.Small));
        switchBasicRow.Add(new NaiveSwitch(true).Size(NaiveSize.Medium));
        switchBasicRow.Add(new NaiveSwitch(true).Size(NaiveSize.Large));
        switchBasicRow.Add(new NaiveSwitch(false));
        switchBasicRow.Add(new NaiveSwitch(true).Square());
        switchBasicRow.Add(new NaiveSwitch(false).Square());
        switchBasicRow.Add(new NaiveSwitch(true) { IsEnabled = false });
        switchBasicRow.Add(new NaiveSwitch(false) { IsEnabled = false });
        switchShowcase.Add(switchBasicRow);

        WrapPanel switchContentRow = CreateWrapRow();
        switchContentRow.Add(new NaiveSwitch(true).SetRailText("ON", "OFF"));
        switchContentRow.Add(
            new NaiveSwitch(false).Size(NaiveSize.Large).SetRailText("Open", "Close")
        );
        switchContentRow.Add(
            new NaiveSwitch(true)
                .Size(NaiveSize.Large)
                .SetThumbIcons(NaiveIconKind.Moon, NaiveIconKind.Sun)
        );
        switchContentRow.Add(
            new NaiveSwitch(true)
                .SetRailColors(Color.FromHex("#D03050"), Color.FromHex("#2080F0"))
                .SetRailText("Hot", "Cool")
        );

        NaiveSwitch loadingSwitch = new NaiveSwitch(true).Loading(true);
        NaiveButton toggleLoadingBtn = new NaiveButton("Toggle Loading")
            .Size(NaiveSize.Small)
            .Secondary();
        toggleLoadingBtn.Click += () => loadingSwitch.IsLoading = !loadingSwitch.IsLoading;
        switchContentRow.Add(loadingSwitch);
        switchContentRow.Add(toggleLoadingBtn);
        switchShowcase.Add(switchContentRow);

        switchShowcase.Add(
            new NaiveText(
                "Click or hold any NaiveSwitch to experience NaiveUI's elastic rubber-band stretch, 280ms cubic-bezier glide, and cross-fading rail colors/labels."
            ).SetDepth(NaiveTypographyDepth.Depth3)
        );

        page.Add(
            new NaiveCard(
                "NaiveSwitch (Rubber-Band Animation, Shapes, Labels, Icons & Loading)"
            ).Body(switchShowcase)
        );
        return page;
    }

    /// <summary>
    /// Builds the Feedback and Overlays showcase (Alert, Progress, Message, and Modal).
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for spawning live messages and modals.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildFeedbackAndOverlays(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Feedback & Overlays", 2).PrefixBar());

        // Alerts.
        StackPanel alertStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };
        alertStack.Add(
            new NaiveAlert(
                "Default Alert",
                "Neutral container surface for general notices.",
                NaiveStatus.Default
            )
        );
        alertStack.Add(
            new NaiveAlert(
                "Info Alert",
                "Informational banner styled from Sketch light/dark tokens.",
                NaiveStatus.Info
            )
        );
        alertStack.Add(
            new NaiveAlert(
                "Success Alert",
                "Your changes have been synchronized.",
                NaiveStatus.Success
            ).Closable()
        );
        alertStack.Add(
            new NaiveAlert(
                "Warning Alert",
                "Review pending breaking changes before publishing.",
                NaiveStatus.Warning
            )
        );
        alertStack.Add(
            new NaiveAlert(
                "Error Alert",
                "Connection timed out. Please retry shortly.",
                NaiveStatus.Error
            ).Closable()
        );
        page.Add(new NaiveCard("NaiveAlert").Body(alertStack));

        // Spin (standalone + wrapped content overlay matching naiveui.com/components/spin).
        WrapPanel spinSizesRow = new() { Orientation = Orientation.Horizontal, Spacing = 24.0 };
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Small));
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Medium));
        spinSizesRow.Add(new NaiveSpin().SetSize(NaiveSize.Large));
        spinSizesRow.Add(
            new NaiveSpin()
                .SetSize(NaiveSize.Medium)
                .SetStroke(Color.FromHex("#2080F0"))
                .SetDescription("Loading...")
        );

        NaiveSpin wrappedSpin = new(
            new NaiveCard("Wrapped Content Area").Body(
                new NaiveText(
                    "When NaiveSpin.Show is true, this entire card is covered by a translucent mask and clicks underneath are blocked."
                )
            ),
            show: true,
            description: "Syncing workspace..."
        );

        NaiveButton toggleSpinBtn = new NaiveButton("Toggle Spin Overlay")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        toggleSpinBtn.Click += () => wrappedSpin.Show = !wrappedSpin.Show;

        StackPanel spinStack = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };
        spinStack.Add(spinSizesRow);
        spinStack.Add(toggleSpinBtn);
        spinStack.Add(wrappedSpin);
        page.Add(new NaiveCard("NaiveSpin (Breathing Arc & Content Overlay)").Body(spinStack));

        // Interactive Progress (Line + Circle).
        NaiveProgress liveLine = new NaiveProgress(64.0, NaiveStatus.Default);
        NaiveProgress insideLine = new NaiveProgress(
            78.0,
            NaiveStatus.Success
        ).SetIndicatorPlacement(NaiveProgressIndicatorPlacement.Inside);
        NaiveProgress warnLine = new NaiveProgress(50.0, NaiveStatus.Warning);
        NaiveProgress errLine = new NaiveProgress(35.0, NaiveStatus.Error);

        NaiveProgress liveCircle = new NaiveProgress(64.0, NaiveStatus.Default).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress successCircle = new NaiveProgress(100.0, NaiveStatus.Success).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress warningCircle = new NaiveProgress(72.0, NaiveStatus.Warning).SetType(
            NaiveProgressType.Circle
        );
        NaiveProgress errorCircle = new NaiveProgress(40.0, NaiveStatus.Error).SetType(
            NaiveProgressType.Circle
        );

        NaiveButton decBtn = new NaiveButton("-10%").Size(NaiveSize.Small);
        decBtn.Click += () =>
        {
            double next = Math.Max(0.0, liveLine.Percentage - 10.0);
            liveLine.Percentage = next;
            liveCircle.Percentage = next;
        };
        NaiveButton incBtn = new NaiveButton("+10%")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Small);
        incBtn.Click += () =>
        {
            double next = Math.Min(100.0, liveLine.Percentage + 10.0);
            liveLine.Percentage = next;
            liveCircle.Percentage = next;
        };

        StackPanel progressStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        WrapPanel progressControls = CreateWrapRow();
        progressControls.Add(decBtn);
        progressControls.Add(incBtn);
        progressStack.Add(progressControls);
        progressStack.Add(liveLine);
        progressStack.Add(insideLine);
        progressStack.Add(warnLine);
        progressStack.Add(errLine);

        WrapPanel circlesRow = CreateWrapRow();
        circlesRow.Add(liveCircle);
        circlesRow.Add(successCircle);
        circlesRow.Add(warningCircle);
        circlesRow.Add(errorCircle);
        progressStack.Add(circlesRow);

        page.Add(new NaiveCard("NaiveProgress (Line & Circle)").Body(progressStack));

        // Message triggers.
        WrapPanel msgRow = CreateWrapRow();
        msgRow.Add(
            new NaiveButton("Info")
                .Type(NaiveButtonType.Info)
                .Secondary()
                .Also(b =>
                    b.Click += () => NaiveMessage.Info(owner, "This is a NaiveUI info message.")
                )
        );
        msgRow.Add(
            new NaiveButton("Success")
                .Type(NaiveButtonType.Success)
                .Secondary()
                .Also(b =>
                    b.Click += () =>
                        NaiveMessage.Success(
                            owner,
                            "Operation completed successfully!",
                            closable: true
                        )
                )
        );
        msgRow.Add(
            new NaiveButton("Warning")
                .Type(NaiveButtonType.Warning)
                .Secondary()
                .Also(b =>
                    b.Click += () => NaiveMessage.Warning(owner, "Disk quota is almost full.")
                )
        );
        msgRow.Add(
            new NaiveButton("Error")
                .Type(NaiveButtonType.Error)
                .Secondary()
                .Also(b => b.Click += () => NaiveMessage.Error(owner, "Failed to reach server."))
        );
        msgRow.Add(
            new NaiveButton("Loading")
                .Dashed()
                .Also(b => b.Click += () => NaiveMessage.Loading(owner, "Syncing design tokens..."))
        );
        page.Add(new NaiveCard("NaiveMessage (OverlayLayer Top Stack)").Body(msgRow));

        // Modal triggers.
        WrapPanel modalRow = CreateWrapRow();

        NaiveButton overlayModalBtn = new NaiveButton("Overlay Modal").Type(
            NaiveButtonType.Primary
        );
        overlayModalBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ShowAsync(
                owner,
                new NaiveModalOptions
                {
                    Title = "NaiveUI Overlay Modal",
                    Message =
                        "Mounted directly into Window.OverlayLayer with a translucent mask scrim, click-outside dismissal, and Escape key handling.",
                    PositiveText = "Accept",
                    NegativeText = "Cancel",
                }
            );
            NaiveMessage.Info(owner, ok ? "Overlay modal accepted." : "Overlay modal cancelled.");
        };

        NaiveButton dangerDialogBtn = new NaiveButton("Danger Confirm")
            .Type(NaiveButtonType.Error)
            .Secondary();
        dangerDialogBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ConfirmAsync(
                owner,
                "Delete Workspace?",
                "This action cannot be undone. All local snapshots will be cleared.",
                NaiveStatus.Error,
                "Delete",
                "Keep"
            );
            if (ok)
            {
                NaiveMessage.Error(owner, "Confirmed destructive action.");
            }
            else
            {
                NaiveMessage.Success(owner, "Action safely cancelled.");
            }
        };

        NaiveButton nativeDialogBtn = new NaiveButton("Native OS Dialog Window").Dashed();
        nativeDialogBtn.Click += async () =>
        {
            bool ok = await NaiveModal.ConfirmAsync(
                owner,
                "Native ShowDialogAsync Mode",
                "This modal uses MewUI's native OS Window.ShowDialogAsync with NaiveUI styling applied.",
                NaiveStatus.Info,
                "OK",
                "Cancel",
                NaiveModalMode.DialogWindow
            );
            NaiveMessage.Info(owner, ok ? "Native dialog confirmed." : "Native dialog cancelled.");
        };

        modalRow.Add(overlayModalBtn);
        modalRow.Add(dangerDialogBtn);
        modalRow.Add(nativeDialogBtn);

        page.Add(new NaiveCard("NaiveModal (Overlay & Native Dialog Modes)").Body(modalRow));
        return page;
    }

    /// <summary>
    /// Creates a standard vertical stack container for a Gallery page.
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
    /// Creates a labeled semantic tag swatch for the overview page.
    /// </summary>
    /// <param name="label">
    /// Swatch label.
    /// </param>
    /// <param name="status">
    /// Semantic status.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveTag"/>.
    /// </returns>
    private static NaiveTag CreateSwatchTag(string label, NaiveStatus status) =>
        new NaiveTag(label, status).SetSize(NaiveSize.Large).Strong();

    /// <summary>
    /// Helper extension applying an inline configuration action to a control fluently.
    /// </summary>
    /// <typeparam name="T">
    /// Control type.
    /// </typeparam>
    /// <param name="target">
    /// Target instance.
    /// </param>
    /// <param name="configure">
    /// Inline configuration delegate.
    /// </param>
    /// <returns>
    /// The configured <paramref name="target"/> instance.
    /// </returns>
    private static T Also<T>(this T target, Action<T> configure)
    {
        configure(target);
        return target;
    }

    /// <summary>
    /// Decorative vector banner used to demonstrate the full-bleed <see cref="NaiveCard.Cover"/> slot in the Gallery.
    /// </summary>
    private sealed class GalleryCardCoverBanner : UserControl
    {
        /// <summary>
        /// Banner headline text block.
        /// </summary>
        private readonly TextBlock _headline;

        /// <summary>
        /// Banner subtitle text block.
        /// </summary>
        private readonly TextBlock _subtitle;

        /// <summary>
        /// Initializes a new instance of the <see cref="GalleryCardCoverBanner"/> class.
        /// </summary>
        /// <param name="title">
        /// Cover banner headline.
        /// </param>
        /// <param name="subtitle">
        /// Cover banner subtitle.
        /// </param>
        internal GalleryCardCoverBanner(string title, string subtitle)
        {
            HorizontalAlignment = HorizontalAlignment.Stretch;
            Height = 116.0;
            Padding = new Thickness(18, 16, 18, 16);

            _headline = new TextBlock
            {
                Text = title,
                FontSize = 18.0,
                FontWeight = FontWeight.SemiBold,
                Foreground = Color.FromHex("#FFFFFF"),
            };

            _subtitle = new TextBlock
            {
                Text = subtitle,
                FontSize = 12.0,
                Foreground = Color.FromArgb(220, 255, 255, 255),
            };

            StackPanel stack = new()
            {
                Orientation = Orientation.Vertical,
                Spacing = 4.0,
                VerticalAlignment = VerticalAlignment.Bottom,
            };
            stack.Add(_headline);
            stack.Add(_subtitle);
            Content = stack;
        }

        /// <summary>
        /// Draws a layered emerald-teal geometric cover graphic flush with the card top edge.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            Color baseColor = palette.IsDark ? Color.FromHex("#1F5F4B") : Color.FromHex("#18A058");
            Color accentBubble = palette.IsDark
                ? Color.FromArgb(46, 99, 226, 183)
                : Color.FromArgb(52, 255, 255, 255);
            Color secondaryBubble = palette.IsDark
                ? Color.FromArgb(30, 112, 192, 232)
                : Color.FromArgb(36, 32, 128, 240);

            context.Save();
            context.SetClip(Bounds);
            context.FillRectangle(Bounds, baseColor);
            context.FillEllipse(
                new Rect(Bounds.Right - 96.0, Bounds.Y - 24.0, 120.0, 120.0),
                accentBubble
            );
            context.FillEllipse(
                new Rect(Bounds.Right - 148.0, Bounds.Y + 42.0, 88.0, 88.0),
                secondaryBubble
            );
            context.Restore();
        }
    }
}
