using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies NaiveUI design tokens, theme overrides, stylesheet registration, and built-in control fluent extensions.
/// </summary>
public sealed class NaiveThemeTests
{
    /// <summary>
    /// Ensures Light and Dark palettes match the core Sketch design token values.
    /// </summary>
    [Fact]
    public void Palettes_MatchSketchDesignTokens()
    {
        Assert.False(NaivePalette.Light.IsDark);
        Assert.Equal(Color.FromHex("#18A058"), NaivePalette.Light.Primary);
        Assert.Equal(Color.FromHex("#D03050"), NaivePalette.Light.Error);
        Assert.Equal(Color.FromHex("#E0E0E6"), NaivePalette.Light.Border);
        Assert.Equal(Color.FromHex("#EFEFF5"), NaivePalette.Light.Divider);
        Assert.Equal(Color.FromHex("#333639"), NaivePalette.Light.Text2);

        Assert.True(NaivePalette.Dark.IsDark);
        Assert.Equal(Color.FromHex("#63E2B7"), NaivePalette.Dark.Primary);
        Assert.Equal(Color.FromHex("#E88080"), NaivePalette.Dark.Error);
        Assert.Equal(Color.FromHex("#101014"), NaivePalette.Dark.BodyBackground);
        Assert.Equal(Color.FromHex("#2C2C32"), NaivePalette.Dark.ModalBackground);
        Assert.Equal(Color.FromHex("#48484E"), NaivePalette.Dark.PopoverBackground);
    }

    /// <summary>
    /// Ensures applying custom primary overrides updates primary, hover, pressed, and contrasting foreground tokens.
    /// </summary>
    [Fact]
    public void PaletteOverrides_DeriveHoverPressedAndContrast()
    {
        Color customPrimary = Color.FromHex("#722ED1");
        NaiveThemeOverrides overrides = new() { PrimaryColor = customPrimary };

        NaivePalette derived = NaivePalette.Light.WithOverrides(overrides);

        Assert.Equal(customPrimary, derived.Primary);
        Assert.NotEqual(customPrimary, derived.PrimaryHover);
        Assert.NotEqual(customPrimary, derived.PrimaryPressed);
        Assert.Equal(Color.FromHex("#FFFFFF"), derived.PrimaryText);
        Assert.Equal(customPrimary, derived.SwitchOn);
    }

    /// <summary>
    /// Ensures NaiveTheme Apply and SwitchMode update active Light/Dark state and notify subscribers.
    /// </summary>
    [Fact]
    public void NaiveTheme_ApplyAndSwitchMode_UpdatesStateAndRaisesEvent()
    {
        int notifications = 0;
        Action<NaivePalette, NaiveThemeMetrics> handler = (_, _) => notifications++;
        NaiveTheme.Changed += handler;

        try
        {
            NaiveTheme.Apply(
                ThemeVariant.Light,
                new NaiveThemeOverrides { BorderRadius = 6.0, FontSize = 15.0 }
            );
            Assert.False(NaiveTheme.IsDark);
            Assert.Equal(6.0, NaiveTheme.Metrics.BorderRadius);
            Assert.Equal(15.0, NaiveTheme.Metrics.FontSizeMedium);

            NaiveTheme.SwitchMode(true);
            Assert.True(NaiveTheme.IsDark);
            Assert.Equal(NaiveTheme.DarkPalette, NaiveTheme.CurrentPalette);
            Assert.Equal(6.0, NaiveTheme.Metrics.BorderRadius);
            Assert.Equal(2, notifications);
        }
        finally
        {
            NaiveTheme.Changed -= handler;
            NaiveTheme.Apply(ThemeVariant.Light, null);
        }
    }

    /// <summary>
    /// Ensures CreateStyleSheet registers type styles for built-in controls and all named NaiveUI styles.
    /// </summary>
    [Fact]
    public void CreateStyleSheet_RegistersTypeAndNamedStyles()
    {
        StyleSheet sheet = NaiveTheme.CreateStyleSheet();

        Assert.NotNull(sheet.GetByType(typeof(Button)));
        Assert.NotNull(sheet.GetByType(typeof(TextBox)));
        Assert.NotNull(sheet.GetByType(typeof(NumericUpDown)));
        Assert.NotNull(sheet.GetByType(typeof(ComboBox)));
        Assert.NotNull(sheet.GetByType(typeof(CheckBox)));
        Assert.NotNull(sheet.GetByType(typeof(RadioButton)));
        Assert.NotNull(sheet.GetByType(typeof(ToggleSwitch)));
        Assert.NotNull(sheet.GetByType(typeof(ListBox)));
        Assert.NotNull(sheet.GetByType(typeof(ContextMenu)));
        Assert.NotNull(sheet.Get(BuiltInStyles.ComboBoxPopup));

        ThemeSeed darkSeed = NaiveTheme.CreateThemeSeed(NaivePalette.Dark);
        Assert.Equal(255, darkSeed.ControlBackground.A);

        Assert.NotNull(sheet.Get(NaiveStyleNames.ButtonPrimary));
        Assert.NotNull(sheet.Get(NaiveStyleNames.ButtonErrorGhost));
        Assert.NotNull(sheet.Get(NaiveStyleNames.ButtonQuaternary));
        Assert.NotNull(sheet.Get(NaiveStyleNames.ButtonText));
        Assert.NotNull(sheet.Get(NaiveStyleNames.InputError));
    }

    /// <summary>
    /// Ensures fluent extensions configure style names, dimensions, and radii on built-in controls.
    /// </summary>
    [Fact]
    public void ControlExtensions_ConfigureStylesAndMetrics()
    {
        NaiveTheme.Apply(ThemeVariant.Light, null);

        Button button = new Button()
            .NaivePrimary()
            .NaiveSize(NaiveSize.Large)
            .NaiveRound(NaiveSize.Large);
        Assert.Equal(NaiveStyleNames.ButtonPrimary, button.StyleName);
        Assert.Equal(40.0, button.MinHeight);
        Assert.Equal(20.0, button.CornerRadius);

        TextBox input = new TextBox().NaiveSize(NaiveSize.Small).NaiveStatus(NaiveStatus.Error);
        Assert.Equal(28.0, input.MinHeight);
        Assert.Equal(NaiveStyleNames.InputError, input.StyleName);
        Assert.Equal(10.0, input.Padding.Left);

        TextBox roundInput = new TextBox().NaiveSize(NaiveSize.Large).NaiveRound(NaiveSize.Large);
        Assert.Equal(20.0, roundInput.CornerRadius);
        Assert.True(roundInput.Padding.Left >= 18.0);
        Assert.Equal(roundInput.Padding.Left, roundInput.Padding.Right);
    }
}
