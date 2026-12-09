# Theme System & Built-in Control Skins

## Core Theme API (`NaiveTheme`)

`NaiveTheme` coordinates Light/Dark switching, `NaiveThemeOverrides`, `ThemeManager` startup defaults, and reactive `StyleSheet` updates.

### Startup Configuration

```csharp
// Standard Light or Dark startup
NaiveTheme.Apply(ThemeVariant.Light);

// Startup with custom brand overrides
NaiveTheme.Apply(
    ThemeVariant.Light,
    new NaiveThemeOverrides
    {
        PrimaryColor = Color.FromHex("#722ED1"),
        BorderRadius = 4.0,
        FontFamily = "Microsoft YaHei UI",
        FontSize = 14.0,
    }
);

// Attach NaiveUI stylesheet and body surface color to a window
window.UseNaiveTheme();
```

### Runtime Switching & Overrides

```csharp
// Toggle Light <-> Dark dynamically at runtime
NaiveTheme.ToggleDarkMode();

// Explicitly set Light (false) or Dark (true)
NaiveTheme.SwitchMode(isDark: true);

// Update overrides dynamically while preserving Light/Dark mode
NaiveTheme.UpdateOverrides(new NaiveThemeOverrides
{
    PrimaryColor = Color.FromHex("#2080F0"),
});

// Reset overrides back to official NaiveUI Sketch defaults (#18A058 / #63E2B7)
NaiveTheme.UpdateOverrides(null);

// React to live theme changes
NaiveTheme.Changed += (palette, metrics) =>
{
    window.Background = palette.BodyBackground;
};
```

### Reading Tokens (`NaivePalette` & `NaiveThemeMetrics`)

```csharp
NaivePalette palette = NaiveTheme.CurrentPalette; // or NaiveTheme.ResolvePalette(control.Theme)
Color accent = palette.Primary;                   // Light: #18A058, Dark: #63E2B7
Color heading = palette.Text1;                    // Light: #1F2225, Dark: #FFFFFF@90%
Color body = palette.Text2;                       // Light: #333639, Dark: #FFFFFF@82%
Color muted = palette.Text3;                      // Light: #767C82, Dark: #FFFFFF@52%
Color border = palette.Border;                    // Light: #E0E0E6, Dark: #FFFFFF@24%
Color divider = palette.Divider;                  // Light: #EFEFF5, Dark: #FFFFFF@9%
Color cardBg = palette.CardBackground;            // Light: #FFFFFF, Dark: #18181C

NaiveThemeMetrics metrics = NaiveTheme.Metrics;
double mediumHeight = metrics.GetControlHeight(NaiveSize.Medium); // 34px
double cornerRadius = metrics.BorderRadius;                       // 3px
```

Hover, pressed, and contrasting text colors (`PrimaryHover`, `PrimaryPressed`, `PrimaryText`, etc.) are automatically derived when only `PrimaryColor` (or `InfoColor` / `SuccessColor` / `WarningColor` / `ErrorColor`) is overridden.

---

## Built-in MewUI Control Extensions (`NaiveControlExtensions`)

Once `window.UseNaiveTheme()` is called, MewUI's built-in controls automatically adopt NaiveUI styling. Use fluent extensions to switch variants, sizes, shapes, and validation states.

### `Button`

```csharp
var defaultBtn    = new Button().Content("Default");
var tertiaryBtn   = new Button().Content("Tertiary").NaiveTertiary();
var primaryBtn    = new Button().Content("Primary").NaivePrimary();
var infoBtn       = new Button().Content("Info").NaiveInfo();
var successBtn    = new Button().Content("Success").NaiveSuccess();
var warningBtn    = new Button().Content("Warning").NaiveWarning();
var errorBtn      = new Button().Content("Error").NaiveError();
var ghostBtn      = new Button().Content("Ghost").NaiveGhost(NaiveButtonType.Primary);
var quaternaryBtn = new Button().Content("Quaternary").NaiveQuaternary();
var textBtn       = new Button().Content("Link").NaiveText();

// Sizes (Tiny=22px, Small=28px, Medium=34px, Large=40px) & shapes
var largeRound = new Button()
    .Content("Submit")
    .NaivePrimary()
    .NaiveSize(NaiveSize.Large)
    .NaiveRound(NaiveSize.Large);

var circleBtn = new Button()
    .Content("+")
    .NaivePrimary()
    .NaiveCircle(NaiveSize.Medium);
```

> Use `NaiveButton` instead of `Button` when you need **Dashed** borders, **Secondary** soft tint fills, leading vector **Icons**, or animated **Loading** spinners.

### `TextBox`, `PasswordBox`, `MultiLineTextBox`, `NumericUpDown`, `ComboBox`

```csharp
var smallInput = new TextBox { Placeholder = "Small (28px)" }
    .NaiveSize(NaiveSize.Small);

var roundInput = new TextBox { Placeholder = "Pill input" }
    .NaiveSize(NaiveSize.Large)
    .NaiveRound(NaiveSize.Large);

var warnInput = new TextBox { Placeholder = "Warning" }
    .NaiveStatus(NaiveStatus.Warning);

var errInput = new TextBox { Placeholder = "Error" }
    .NaiveStatus(NaiveStatus.Error);

var pwd = new PasswordBox { Placeholder = "Password" }
    .NaiveSize(NaiveSize.Medium)
    .NaiveStatus(NaiveStatus.Default);

var area = new MultiLineTextBox { Placeholder = "Notes...", Height = 84 }
    .NaiveSize(NaiveSize.Medium);

var number = new NumericUpDown { Value = 10, Minimum = 0, Maximum = 100, Step = 1 }
    .NaiveSize(NaiveSize.Medium);

var select = new ComboBox
{
    Placeholder = "Pick one...",
    ItemsSource = ItemsView.Create(new[] { "Option A", "Option B", "Option C" }),
    SelectedIndex = 0,
}.NaiveSize(NaiveSize.Medium);
```

### `CheckBox`, `RadioButton`, `ToggleSwitch`

These inherit NaiveUI colors, typography, and switch track/thumb colors automatically:

```csharp
var check = new CheckBox
{
    Content = new TextBlock { Text = "Accept Terms" },
    IsChecked = true,
};
check.CheckedChanged += isChecked =>
{
    bool accepted = isChecked == true;
};

var radio = new RadioButton
{
    GroupName = "Plan",
    Content = new TextBlock { Text = "Pro" },
    IsChecked = true,
};

var toggle = new ToggleSwitch
{
    Content = new TextBlock { Text = "Enable Notifications" },
    IsChecked = true,
};
```

### Style Names (`NaiveStyleNames`)

All named styles in the NaiveUI `StyleSheet` are exposed as string constants on `NaiveStyleNames`:
`ButtonDefault`, `ButtonTertiary`, `ButtonPrimary`, `ButtonInfo`, `ButtonSuccess`, `ButtonWarning`, `ButtonError`, `ButtonPrimaryGhost`, `ButtonInfoGhost`, `ButtonSuccessGhost`, `ButtonWarningGhost`, `ButtonErrorGhost`, `ButtonQuaternary`, `ButtonText`, `InputWarning`, `InputError`.
