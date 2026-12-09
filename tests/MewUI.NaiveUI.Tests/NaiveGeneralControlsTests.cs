using Aprillz.MewUI;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies vector icons and general NaiveUI extended controls (button, tag, divider, avatar, card, and typography).
/// </summary>
public sealed class NaiveGeneralControlsTests
{
    /// <summary>
    /// Ensures every non-empty built-in icon kind parses cleanly into a non-empty <see cref="Aprillz.MewUI.Rendering.PathGeometry"/>.
    /// </summary>
    [Fact]
    public void NaiveIcons_AllBuiltInKinds_ParseIntoValidGeometries()
    {
        foreach (NaiveIconKind kind in Enum.GetValues<NaiveIconKind>())
        {
            if (kind == NaiveIconKind.None)
            {
                continue;
            }

            NaiveIconDefinition def = NaiveIcons.GetDefinition(kind);
            Assert.False(string.IsNullOrWhiteSpace(def.PathData));

            var geometry = NaiveIcons.ParseCached(def.PathData);
            Assert.False(geometry.IsEmpty);
        }
    }

    /// <summary>
    /// Ensures <see cref="NaiveButton"/> fluent builders set variant, size, shape, icon, and loading properties accurately.
    /// </summary>
    [Fact]
    public void NaiveButton_FluentConfiguration_UpdatesProperties()
    {
        NaiveButton button = new NaiveButton("Submit")
            .Type(NaiveButtonType.Primary)
            .Size(NaiveSize.Large)
            .Dashed()
            .Round()
            .SetIcon(NaiveIconKind.Check)
            .Loading();

        Assert.Equal("Submit", button.Text);
        Assert.Equal(NaiveButtonType.Primary, button.ButtonType);
        Assert.Equal(NaiveSize.Large, button.ButtonSize);
        Assert.True(button.IsDashed);
        Assert.True(button.IsRound);
        Assert.Equal(NaiveIconKind.Check, button.Icon);
        Assert.True(button.IsLoading);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTag"/> configures semantic status, closable, checkable, and round flags.
    /// </summary>
    [Fact]
    public void NaiveTag_FluentConfiguration_UpdatesProperties()
    {
        NaiveTag tag = new NaiveTag("Active", NaiveStatus.Success)
            .SetSize(NaiveSize.Large)
            .Round()
            .Closable()
            .Strong()
            .Checkable(isChecked: true);

        Assert.Equal("Active", tag.Text);
        Assert.Equal(NaiveStatus.Success, tag.Status);
        Assert.Equal(NaiveSize.Large, tag.TagSize);
        Assert.True(tag.IsRound);
        Assert.True(tag.IsClosable);
        Assert.True(tag.IsStrong);
        Assert.True(tag.IsCheckable);
        Assert.True(tag.IsChecked);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTag"/> supports NaiveUI <c>n-tag</c> parity features (Primary status,
    /// custom colors, leading icons, nested avatars, disabled state, trigger-click-on-close, and headless
    /// measurement without mutating font properties).
    /// </summary>
    [Fact]
    public void NaiveTag_ExtendedParityFeatures_MeasureAndConfigureCleanly()
    {
        Color bg = Color.FromHex("#F3E8FF");
        Color fg = Color.FromHex("#722ED1");
        Color border = Color.FromHex("#D3ADF7");

        NaiveTag baseTag = new NaiveTag("NaiveUI", NaiveStatus.Primary).SetSize(NaiveSize.Medium);
        double originalFontSize = baseTag.FontSize;
        FontWeight originalFontWeight = baseTag.FontWeight;
        baseTag.Measure(new Size(300.0, 100.0));
        Assert.Equal(28.0, baseTag.DesiredSize.Height);
        // Stateless NaiveTextDrawing must not mutate MewProperty font properties during Measure.
        Assert.Equal(originalFontSize, baseTag.FontSize);
        Assert.Equal(originalFontWeight, baseTag.FontWeight);

        NaiveTag iconTag = new NaiveTag("NaiveUI", NaiveStatus.Primary)
            .SetSize(NaiveSize.Medium)
            .SetIcon(NaiveIconKind.Success);
        iconTag.Measure(new Size(300.0, 100.0));
        Assert.True(iconTag.DesiredSize.Width > baseTag.DesiredSize.Width);

        NaiveTag avatarTag = new NaiveTag("NaiveUI", NaiveStatus.Info)
            .SetSize(NaiveSize.Large)
            .Round()
            .SetAvatar("NU", fg, Color.FromHex("#FFFFFF"))
            .SetColor(bg, fg, border)
            .Closable()
            .WithTriggerClickOnClose();

        Assert.Equal(NaiveStatus.Info, avatarTag.Status);
        Assert.True(avatarTag.Avatar.HasValue);
        Assert.Equal("NU", avatarTag.Avatar.Value.Text);
        Assert.Equal(fg, avatarTag.Avatar.Value.Background);
        Assert.True(avatarTag.CustomColor.HasValue);
        Assert.Equal(bg, avatarTag.CustomColor.Value.Background);
        Assert.Equal(fg, avatarTag.CustomColor.Value.Text);
        Assert.Equal(border, avatarTag.CustomColor.Value.Border);
        Assert.True(avatarTag.TriggerClickOnClose);
        avatarTag.Measure(new Size(400.0, 100.0));
        Assert.Equal(34.0, avatarTag.DesiredSize.Height);

        NaiveTag truncated = new NaiveTag("Very Long Label That Must Truncate")
        {
            MaxWidth = 100.0,
        };
        truncated.Measure(new Size(100.0, 100.0));
        Assert.True(truncated.DesiredSize.Width <= 100.0);

        NaiveTag disabledTag = new NaiveTag("Locked", NaiveStatus.Warning).Disabled();
        Assert.False(disabledTag.IsEnabled);

        // Verify NaiveStatus.Primary tracks custom theme primary accents.
        Color ocean = Color.FromHex("#2080F0");
        NaivePalette customPalette = NaivePalette.Light.WithOverrides(
            new NaiveThemeOverrides { PrimaryColor = ocean }
        );
        Assert.Equal(ocean, customPalette.GetTagColors(NaiveStatus.Primary).Foreground);
    }

    /// <summary>
    /// Ensures <see cref="NaiveAvatar"/> computes preset and custom diameters cleanly.
    /// </summary>
    [Fact]
    public void NaiveAvatar_ComputesPresetAndCustomDiameters()
    {
        NaiveAvatar avatar = new NaiveAvatar("NU").SetSize(NaiveSize.Large).Round();
        Assert.Equal(40.0, avatar.GetEffectiveDiameter());
        Assert.Equal(NaiveAvatarShape.Circle, avatar.Shape);

        avatar.SetDiameter(56.0);
        Assert.Equal(56.0, avatar.GetEffectiveDiameter());
    }

    /// <summary>
    /// Ensures <see cref="NaiveCard"/> wires title, body, footer, and closable properties properly.
    /// </summary>
    [Fact]
    public void NaiveCard_ConfiguresSectionsAndFlags()
    {
        NaiveText body = new("Body text");
        NaiveText footer = new("Footer text");

        NaiveCard card = new NaiveCard("Card Title")
            .SetSize(NaiveSize.Small)
            .Hoverable()
            .Closable()
            .Body(body)
            .SetFooter(footer);

        Assert.Equal("Card Title", card.Title);
        Assert.Equal(NaiveSize.Small, card.CardSize);
        Assert.True(card.IsHoverable);
        Assert.True(card.IsClosable);
        Assert.Same(body, card.CardContent);
        Assert.Same(footer, card.Footer);

        NaiveText cover = new("Cover");
        NaiveText customHeader = new("Custom Header");
        NaiveButton action = new("Action");
        card.SetCover(cover)
            .SetHeader(customHeader)
            .SetAction(action)
            .Embedded()
            .Segmented(
                content: NaiveCardSegmentMode.Hard,
                footer: NaiveCardSegmentMode.Soft,
                action: NaiveCardSegmentMode.Hard
            );

        Assert.Same(cover, card.Cover);
        Assert.Same(customHeader, card.Header);
        Assert.Same(action, card.ActionContent);
        Assert.True(card.IsEmbedded);
        Assert.Equal(NaiveCardSegmentMode.Hard, card.SegmentedOptions.Content);
        Assert.Equal(NaiveCardSegmentMode.Soft, card.SegmentedOptions.Footer);
        Assert.Equal(NaiveCardSegmentMode.Hard, card.SegmentedOptions.Action);
    }

    /// <summary>
    /// Ensures <see cref="NaiveHeading"/> clamps heading levels and <see cref="NaiveGradientText"/> stores gradient stops.
    /// </summary>
    [Fact]
    public void NaiveTypography_ClampsHeadingLevelsAndConfiguresGradients()
    {
        NaiveHeading heading = new NaiveHeading("Section", 99).PrefixBar();
        Assert.Equal(6, heading.Level);
        Assert.True(heading.ShowPrefixBar);

        Color start = Color.FromHex("#18A058");
        Color end = Color.FromHex("#2080F0");
        NaiveGradientText gradient = new NaiveGradientText("NaiveUI").Gradient(start, end);
        Assert.Equal("NaiveUI", gradient.Text);
        Assert.Equal(start, gradient.StartColor);
        Assert.Equal(end, gradient.EndColor);
    }

    /// <summary>
    /// Ensures <see cref="NaiveIcon"/> auto-spins for <see cref="NaiveIconKind.Loading"/> and supports explicit spin overrides.
    /// </summary>
    [Fact]
    public void NaiveIcon_LoadingAutoSpinsAndSupportsOverride()
    {
        NaiveIcon loadingIcon = new(NaiveIconKind.Loading);
        Assert.True(loadingIcon.EffectiveIsSpinning);

        loadingIcon.Spin(false);
        Assert.False(loadingIcon.EffectiveIsSpinning);

        NaiveIcon starIcon = new NaiveIcon(NaiveIconKind.Star).Spin(true);
        Assert.True(starIcon.EffectiveIsSpinning);
        starIcon.Dispose();
    }

    /// <summary>
    /// Ensures icon-only <see cref="NaiveButton"/> instances (such as top-right close buttons) clear
    /// inherited default <c>MinHeight</c> and measure as 1:1 squares for every size tier.
    /// </summary>
    [Fact]
    public void NaiveButton_IconOnlyMeasuresSquareWithoutMinHeightInflation()
    {
        NaiveButton closeButton = new NaiveButton()
            .SetIcon(NaiveIconKind.Close)
            .Quaternary()
            .Size(NaiveSize.Tiny);

        Assert.Equal(0.0, closeButton.MinHeight);
        closeButton.Measure(new Size(200.0, 200.0));

        Assert.Equal(22.0, closeButton.DesiredSize.Width);
        Assert.Equal(22.0, closeButton.DesiredSize.Height);
    }

    /// <summary>
    /// Ensures <see cref="NaiveSwitch"/> supports NaiveUI sizes, shapes, rail labels, loading guards, and toggling.
    /// </summary>
    [Fact]
    public void NaiveSwitch_MeasuresSizesTogglesAndRespectsLoadingAndDisabled()
    {
        NaiveSwitch small = new NaiveSwitch(true).Size(NaiveSize.Small);
        small.Measure(new Size(200.0, 200.0));
        Assert.Equal(32.0, small.DesiredSize.Width);
        Assert.Equal(18.0, small.DesiredSize.Height);

        NaiveSwitch medium = new NaiveSwitch(false).Square().SetRailText("Open", "Close");
        Assert.False(medium.IsRound);
        Assert.True(medium.RubberBand);
        medium.Measure(new Size(200.0, 200.0));
        Assert.True(medium.DesiredSize.Width > 40.0);
        Assert.Equal(22.0, medium.DesiredSize.Height);

        bool? observed = null;
        medium.CheckedChanged += state => observed = state;
        medium.Toggle();
        Assert.True(medium.IsChecked);
        Assert.True(observed);

        // Loading and disabled switches block Toggle().
        medium.Loading(true);
        medium.Toggle();
        Assert.True(medium.IsChecked);

        medium.Loading(false);
        medium.IsEnabled = false;
        medium.Toggle();
        Assert.True(medium.IsChecked);
        medium.Dispose();
    }

    /// <summary>
    /// Ensures <see cref="NaiveButton"/> fluent variants (Strong, Tertiary, Text, Block, IconPlacement, CustomColor, Wave)
    /// and <see cref="NaiveButtonGroup"/> configure layout, borders, and properties consistently.
    /// </summary>
    [Fact]
    public void NaiveButton_ExtendedVariantsAndButtonGroupConfigureProperly()
    {
        Color violet = Color.FromHex("#8A2BE2");
        Color goldText = Color.FromHex("#FDE047");

        NaiveButton btn = new NaiveButton("Deploy")
            .Type(NaiveButtonType.Primary)
            .Strong()
            .Tertiary()
            .Block()
            .SetIcon(NaiveIconKind.ChevronRight)
            .SetIconPlacement(NaiveIconPlacement.Right)
            .SetColor(violet, goldText)
            .Wave(false);

        Assert.True(btn.IsStrong);
        Assert.True(btn.IsTertiary);
        Assert.True(btn.IsBlock);
        Assert.Equal(HorizontalAlignment.Stretch, btn.HorizontalAlignment);
        Assert.Equal(NaiveIconPlacement.Right, btn.IconPlacement);
        Assert.Equal(violet, btn.CustomColor);
        Assert.Equal(goldText, btn.CustomTextColor);
        Assert.False(btn.EnableWave);

        NaiveButton textBtn = new NaiveButton("Inline Link").AsText();
        Assert.True(textBtn.IsText);
        textBtn.Measure(new Size(300.0, 100.0));
        Assert.True(textBtn.DesiredSize.Height < 34.0);

        NaiveButton b1 = new("One");
        NaiveButton b2 = new("Two");
        NaiveButton b3 = new("Three");
        NaiveButtonGroup group = new NaiveButtonGroup()
            .Size(NaiveSize.Small)
            .AddRange([b1, b2, b3]);

        Assert.Equal(3, group.Buttons.Count);
        Assert.Equal(NaiveSize.Small, b1.ButtonSize);
        Assert.Equal(NaiveSize.Small, b3.ButtonSize);
        Assert.Equal(0.0, b1.Margin.Left);
        Assert.Equal(-1.0, b2.Margin.Left);
        Assert.Equal(-1.0, b3.Margin.Left);

        group.Vertical();
        Assert.Equal(Orientation.Vertical, group.Orientation);
        Assert.Equal(-1.0, b2.Margin.Top);
        Assert.Equal(HorizontalAlignment.Stretch, b2.HorizontalAlignment);
    }

    /// <summary>
    /// Ensures structural hairline <see cref="NaiveDivider"/> instances with explicit 1px dimensions
    /// measure to 1 DIP without injecting standalone vertical/horizontal breathing gaps.
    /// </summary>
    [Fact]
    public void NaiveDivider_ExplicitHairlineHeightMeasuresFlush()
    {
        NaiveDivider horizontalHairline = new() { Height = 1.0, Margin = new Thickness(0) };
        horizontalHairline.Measure(new Size(400.0, 200.0));
        Assert.Equal(1.0, horizontalHairline.DesiredSize.Height);

        NaiveDivider verticalHairline = new NaiveDivider().Vertical();
        verticalHairline.Width = 1.0;
        verticalHairline.Measure(new Size(200.0, 400.0));
        Assert.Equal(1.0, verticalHairline.DesiredSize.Width);
    }
}
