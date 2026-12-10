using Aprillz.MewUI;
using Aprillz.MewUI.Animation;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI;

/// <summary>
/// Builds the NaiveUI <see cref="StyleSheet"/> that skins built-in MewUI controls and registers named NaiveUI variants.
/// </summary>
/// <remarks>
/// All color and metric setters resolve dynamically through <see cref="NaiveTheme.ResolvePalette(Theme?)"/> and
/// <see cref="NaiveTheme.Metrics"/> so Light/Dark switches and theme overrides update controls consistently.
/// </remarks>
internal static class NaiveStyleSheetBuilder
{
    /// <summary>
    /// Standard hover and press color transition duration in milliseconds matching NaiveUI CSS transitions.
    /// </summary>
    private const int DefaultTransitionMs = 180;

    /// <summary>
    /// Creates a new unfrozen <see cref="StyleSheet"/> containing all NaiveUI type styles and named variants.
    /// </summary>
    /// <returns>
    /// A populated <see cref="StyleSheet"/> ready to attach to an <see cref="Application"/> or <see cref="Window"/>.
    /// </returns>
    internal static StyleSheet Build()
    {
        StyleSheet sheet = new();

        // Register type-level defaults so built-in MewUI controls inherit NaiveUI styling automatically.
        RegisterBuiltInControlDefaults(sheet);

        // Register named button styles (solid semantics, ghost, tertiary, quaternary, and text).
        RegisterButtonVariants(sheet);

        // Register named input validation status styles (warning and error).
        RegisterInputValidationVariants(sheet);

        return sheet;
    }

    /// <summary>
    /// Registers NaiveUI default styles for MewUI built-in controls.
    /// </summary>
    /// <param name="sheet">
    /// Target stylesheet to populate.
    /// </param>
    private static void RegisterBuiltInControlDefaults(StyleSheet sheet)
    {
        // Default neutral NaiveUI button.
        sheet.Define<Button>(CreateDefaultButtonStyle());

        // Single-line, multi-line, and password text inputs.
        sheet.Define<TextBox>(CreateInputStyle<TextBox>(minHeight: true));
        sheet.Define<MultiLineTextBox>(CreateInputStyle<MultiLineTextBox>(minHeight: false));
        sheet.Define<PasswordBox>(CreateInputStyle<PasswordBox>(minHeight: true));

        // Numeric up/down, dropdown selector, and popup list/menu surfaces.
        sheet.Define<NumericUpDown>(CreateInputStyle<NumericUpDown>(minHeight: true));
        sheet.Define<ComboBox>(CreateComboBoxStyle());
        sheet.Define<ListBox>(CreateListBoxStyle(usePopoverSurface: false));
        sheet.Define<ContextMenu>(CreateContextMenuStyle());
        sheet.Define(BuiltInStyles.ComboBoxPopup, () =>
            CreateListBoxStyle(usePopoverSurface: true)
        );

        // Selection and toggle controls.
        sheet.Define<CheckBox>(CreateSelectionControlStyle<CheckBox>());
        sheet.Define<RadioButton>(CreateSelectionControlStyle<RadioButton>());
        sheet.Define<ToggleSwitch>(CreateToggleSwitchStyle());

        // Progress and slider default styling.
        sheet.Define<ProgressBar>(CreateProgressBarStyle());
        sheet.Define<Slider>(CreateSliderStyle());
    }

    /// <summary>
    /// Registers all named NaiveUI button variants.
    /// </summary>
    /// <param name="sheet">
    /// Target stylesheet to populate.
    /// </param>
    private static void RegisterButtonVariants(StyleSheet sheet)
    {
        sheet.Define(NaiveStyleNames.ButtonDefault, CreateDefaultButtonStyle);
        sheet.Define(NaiveStyleNames.ButtonTertiary, CreateTertiaryButtonStyle);
        sheet.Define(NaiveStyleNames.ButtonPrimary, () =>
            CreateSolidButtonStyle(NaiveButtonType.Primary)
        );
        sheet.Define(NaiveStyleNames.ButtonInfo, () =>
            CreateSolidButtonStyle(NaiveButtonType.Info)
        );
        sheet.Define(NaiveStyleNames.ButtonSuccess, () =>
            CreateSolidButtonStyle(NaiveButtonType.Success)
        );
        sheet.Define(NaiveStyleNames.ButtonWarning, () =>
            CreateSolidButtonStyle(NaiveButtonType.Warning)
        );
        sheet.Define(NaiveStyleNames.ButtonError, () =>
            CreateSolidButtonStyle(NaiveButtonType.Error)
        );

        sheet.Define(NaiveStyleNames.ButtonPrimaryGhost, () =>
            CreateGhostButtonStyle(NaiveButtonType.Primary)
        );
        sheet.Define(NaiveStyleNames.ButtonInfoGhost, () =>
            CreateGhostButtonStyle(NaiveButtonType.Info)
        );
        sheet.Define(NaiveStyleNames.ButtonSuccessGhost, () =>
            CreateGhostButtonStyle(NaiveButtonType.Success)
        );
        sheet.Define(NaiveStyleNames.ButtonWarningGhost, () =>
            CreateGhostButtonStyle(NaiveButtonType.Warning)
        );
        sheet.Define(NaiveStyleNames.ButtonErrorGhost, () =>
            CreateGhostButtonStyle(NaiveButtonType.Error)
        );

        sheet.Define(NaiveStyleNames.ButtonQuaternary, CreateQuaternaryButtonStyle);
        sheet.Define(NaiveStyleNames.ButtonText, CreateTextButtonStyle);
    }

    /// <summary>
    /// Registers named validation styles for inputs showing warning or error borders.
    /// </summary>
    /// <param name="sheet">
    /// Target stylesheet to populate.
    /// </param>
    private static void RegisterInputValidationVariants(StyleSheet sheet)
    {
        sheet.Define(NaiveStyleNames.InputWarning, () =>
            CreateValidationInputStyle(NaiveStatus.Warning)
        );
        sheet.Define(NaiveStyleNames.InputError, () =>
            CreateValidationInputStyle(NaiveStatus.Error)
        );
        sheet.Define(NaiveStyleNames.InputBare, CreateBareInputStyle);
    }

    /// <summary>
    /// Creates the default outlined NaiveUI button style.
    /// </summary>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Button"/>.
    /// </returns>
    private static Style CreateDefaultButtonStyle() =>
        Style.DeriveFromDefault<Button>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Border
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
                Setter.Create(Control.BorderThicknessProperty, _ =>
                    NaiveTheme.Metrics.BorderThickness
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(Control.PaddingProperty, _ =>
                    NaiveTheme.Metrics.GetButtonPadding(NaiveSize.Medium)
                ),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightMedium
                ),
                Setter.Create(TextElement.FontSizeProperty, _ => NaiveTheme.Metrics.FontSizeMedium),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Hot,
                    Exclude = VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).PrimaryHover
                        ),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).PrimaryHover
                        ),
                    ],
                },
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).PrimaryPressed
                        ),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).PrimaryPressed
                        ),
                    ],
                },
                new StateTrigger
                {
                    Exclude = VisualStateFlags.Enabled,
                    Setters =
                    [
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).TextDisabled
                        ),
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).Divider
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates a subtle tertiary NaiveUI button style.
    /// </summary>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Button"/>.
    /// </returns>
    private static Style CreateTertiaryButtonStyle() =>
        Style.DeriveFromDefault<Button>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Border
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text3
                ),
                Setter.Create(Control.BorderThicknessProperty, _ =>
                    NaiveTheme.Metrics.BorderThickness
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(Control.PaddingProperty, _ =>
                    NaiveTheme.Metrics.GetButtonPadding(NaiveSize.Medium)
                ),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightMedium
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Hot,
                    Exclude = VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).HoverBackground
                        ),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).Text2
                        ),
                    ],
                },
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).SelectedBackground
                        ),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).Text1
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates a solid-fill semantic NaiveUI button style.
    /// </summary>
    /// <param name="type">
    /// Semantic button variant determining fill, hover, pressed, and contrasting text colors.
    /// </param>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Button"/>.
    /// </returns>
    private static Style CreateSolidButtonStyle(NaiveButtonType type) =>
        Style.DeriveFromDefault<Button>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).GetButtonColor(type)
                ),
                Setter.Create(Control.BorderBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).GetButtonColor(type)
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).GetButtonForeground(type)
                ),
                Setter.Create(Control.BorderThicknessProperty, _ =>
                    NaiveTheme.Metrics.BorderThickness
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(Control.PaddingProperty, _ =>
                    NaiveTheme.Metrics.GetButtonPadding(NaiveSize.Medium)
                ),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightMedium
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Hot,
                    Exclude = VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonHoverColor(type)
                        ),
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonHoverColor(type)
                        ),
                    ],
                },
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonPressedColor(type)
                        ),
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonPressedColor(type)
                        ),
                    ],
                },
                new StateTrigger
                {
                    Exclude = VisualStateFlags.Enabled,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonColor(type).WithAlpha(128)
                        ),
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonColor(type).WithAlpha(128)
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates a transparent outlined ghost semantic button style.
    /// </summary>
    /// <param name="type">
    /// Semantic button variant determining border and foreground color.
    /// </param>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Button"/>.
    /// </returns>
    private static Style CreateGhostButtonStyle(NaiveButtonType type) =>
        Style.DeriveFromDefault<Button>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).GetButtonColor(type)
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).GetButtonColor(type)
                ),
                Setter.Create(Control.BorderThicknessProperty, _ =>
                    NaiveTheme.Metrics.BorderThickness
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(Control.PaddingProperty, _ =>
                    NaiveTheme.Metrics.GetButtonPadding(NaiveSize.Medium)
                ),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightMedium
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Hot,
                    Exclude = VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonHoverColor(type)
                        ),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonHoverColor(type)
                        ),
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonColor(type).WithAlpha(18)
                        ),
                    ],
                },
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonPressedColor(type)
                        ),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonPressedColor(type)
                        ),
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetButtonColor(type).WithAlpha(32)
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates a borderless quaternary button that reveals a subtle fill on hover.
    /// </summary>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Button"/>.
    /// </returns>
    private static Style CreateQuaternaryButtonStyle() =>
        Style.DeriveFromDefault<Button>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderBrushProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderThicknessProperty, _ => 0.0),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(Control.PaddingProperty, _ =>
                    NaiveTheme.Metrics.GetButtonPadding(NaiveSize.Medium)
                ),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightMedium
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Hot,
                    Exclude = VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).HoverBackground
                        ),
                    ],
                },
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).SelectedBackground
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates a borderless inline text button matching NaiveUI text buttons.
    /// </summary>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Button"/>.
    /// </returns>
    private static Style CreateTextButtonStyle() =>
        Style.DeriveFromDefault<Button>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderBrushProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderThicknessProperty, _ => 0.0),
                Setter.Create(Control.PaddingProperty, _ => new Thickness(4, 2, 4, 2)),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightTiny
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Hot,
                    Exclude = VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).PrimaryHover
                        ),
                    ],
                },
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Pressed,
                    Setters =
                    [
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).PrimaryPressed
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates a NaiveUI-styled input style for text boxes, numeric inputs, and combo boxes.
    /// </summary>
    /// <typeparam name="TControl">
    /// The MewUI input control type.
    /// </typeparam>
    /// <param name="minHeight">
    /// Whether to apply the standard 34px medium single-line minimum height.
    /// </param>
    /// <param name="extraSetters">
    /// Optional control-specific setters appended to the input style.
    /// </param>
    /// <returns>
    /// A derived <see cref="Style"/> for <typeparamref name="TControl"/>.
    /// </returns>
    private static Style CreateInputStyle<TControl>(
        bool minHeight,
        IEnumerable<SetterBase>? extraSetters = null
    )
        where TControl : Control
    {
        List<SetterBase> setters =
        [
            Setter.Create(Control.BackgroundProperty, theme =>
                NaiveTheme.ResolvePalette(theme).InputBackground
            ),
            Setter.Create(Control.BorderBrushProperty, theme =>
                NaiveTheme.ResolvePalette(theme).Border
            ),
            Setter.Create(TextElement.ForegroundProperty, theme =>
                NaiveTheme.ResolvePalette(theme).Text2
            ),
            Setter.Create(Control.BorderThicknessProperty, _ => NaiveTheme.Metrics.BorderThickness),
            Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
            Setter.Create(TextElement.FontSizeProperty, _ => NaiveTheme.Metrics.FontSizeMedium),
            Setter.Create(Control.PaddingProperty, _ =>
                minHeight
                    ? NaiveTheme.Metrics.GetInputPadding(NaiveSize.Medium)
                    : NaiveTheme.Metrics.GetMultiLineInputPadding(NaiveSize.Medium)
            ),
        ];

        if (minHeight)
        {
            setters.Add(
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightMedium
                )
            );
        }

        if (extraSetters is not null)
        {
            setters.AddRange(extraSetters);
        }

        return Style.DeriveFromDefault<TControl>(
            setters: setters,
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Hot,
                    Exclude = VisualStateFlags.Focused,
                    Setters =
                    [
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).PrimaryHover
                        ),
                    ],
                },
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Focused,
                    Setters =
                    [
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).Primary
                        ),
                    ],
                },
                new StateTrigger
                {
                    Exclude = VisualStateFlags.Enabled,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).InputDisabledBackground
                        ),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).TextDisabled
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );
    }

    /// <summary>
    /// Creates a NaiveUI-styled <see cref="ComboBox"/> style with clean non-zebra dropdown behavior.
    /// </summary>
    /// <returns>
    /// A derived <see cref="Style"/> targeting <see cref="ComboBox"/>.
    /// </returns>
    private static Style CreateComboBoxStyle() =>
        CreateInputStyle<ComboBox>(
            minHeight: true,
            extraSetters: [Setter.Create(ComboBox.ZebraStripingProperty, _ => false)]
        );

    /// <summary>
    /// Creates an opaque NaiveUI style for <see cref="ListBox"/> and <see cref="ComboBox"/> dropdown popups.
    /// </summary>
    /// <param name="usePopoverSurface">
    /// <c>true</c> to use <see cref="NaivePalette.PopoverBackground"/> for floating dropdown popups;
    /// <c>false</c> to use <see cref="NaivePalette.CardBackground"/> for inline list boxes.
    /// </param>
    /// <returns>
    /// A derived <see cref="Style"/> targeting <see cref="ListBox"/>.
    /// </returns>
    private static Style CreateListBoxStyle(bool usePopoverSurface) =>
        Style.DeriveFromDefault<ListBox>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, theme =>
                    usePopoverSurface
                        ? NaiveTheme.ResolvePalette(theme).PopoverBackground
                        : NaiveTheme.ResolvePalette(theme).CardBackground
                ),
                Setter.Create(Control.BorderBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Border
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
                Setter.Create(Control.BorderThicknessProperty, _ =>
                    NaiveTheme.Metrics.BorderThickness
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(TextElement.FontSizeProperty, _ => NaiveTheme.Metrics.FontSizeMedium),
                Setter.Create(ListBox.ZebraStripingProperty, _ => false),
                Setter.Create(Control.PaddingProperty, _ => new Thickness(4)),
            ],
            triggers: null,
            transitions: null
        );

    /// <summary>
    /// Creates an opaque NaiveUI style for built-in <see cref="ContextMenu"/> popups.
    /// </summary>
    /// <returns>
    /// A derived <see cref="Style"/> targeting <see cref="ContextMenu"/>.
    /// </returns>
    private static Style CreateContextMenuStyle() =>
        Style.DeriveFromDefault<ContextMenu>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).PopoverBackground
                ),
                Setter.Create(Control.BorderBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Border
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
                Setter.Create(Control.BorderThicknessProperty, _ =>
                    NaiveTheme.Metrics.BorderThickness
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(TextElement.FontSizeProperty, _ => NaiveTheme.Metrics.FontSizeMedium),
            ],
            triggers: null,
            transitions: null
        );

    /// <summary>
    /// Creates a chromeless inner input style with transparent background, zero border, and zero min-height
    /// for composite controls that render their own outer NaiveUI input frame.
    /// </summary>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Control"/> (applicable to <see cref="TextBox"/>,
    /// <see cref="PasswordBox"/>, and <see cref="MultiLineTextBox"/>).
    /// </returns>
    private static Style CreateBareInputStyle() =>
        Style.DeriveFromDefault<Control>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderBrushProperty, _ => Color.Transparent),
                Setter.Create(Control.BorderThicknessProperty, _ => 0.0),
                Setter.Create(Control.CornerRadiusProperty, _ => 0.0),
                Setter.Create(FrameworkElement.MinHeightProperty, _ => 0.0),
                Setter.Create(Control.PaddingProperty, _ => new Thickness(0)),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Exclude = VisualStateFlags.Enabled,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, _ => Color.Transparent),
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).TextDisabled
                        ),
                    ],
                },
            ],
            transitions: null
        );

    /// <summary>
    /// Creates a validation-status style for warning or error input borders.
    /// </summary>
    /// <param name="status">
    /// Validation status (<see cref="NaiveStatus.Warning"/> or <see cref="NaiveStatus.Error"/>).
    /// </param>
    /// <returns>
    /// A <see cref="Style"/> targeting <see cref="Control"/>.
    /// </returns>
    private static Style CreateValidationInputStyle(NaiveStatus status) =>
        Style.DeriveFromDefault<Control>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).InputBackground
                ),
                Setter.Create(Control.BorderBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).GetSemanticColor(status)
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
                Setter.Create(Control.BorderThicknessProperty, _ =>
                    NaiveTheme.Metrics.BorderThickness
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
                Setter.Create(TextElement.FontSizeProperty, _ => NaiveTheme.Metrics.FontSizeMedium),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.HeightMedium
                ),
                Setter.Create(Control.PaddingProperty, _ =>
                    NaiveTheme.Metrics.GetInputPadding(NaiveSize.Medium)
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Enabled | VisualStateFlags.Focused,
                    Setters =
                    [
                        Setter.Create(Control.BorderBrushProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).GetSemanticColor(status)
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates a NaiveUI style for selection controls (<see cref="CheckBox"/> and <see cref="RadioButton"/>).
    /// </summary>
    /// <typeparam name="TControl">
    /// The selection control type.
    /// </typeparam>
    /// <returns>
    /// A derived <see cref="Style"/> for <typeparamref name="TControl"/>.
    /// </returns>
    private static Style CreateSelectionControlStyle<TControl>()
        where TControl : Control =>
        Style.DeriveFromDefault<TControl>(
            setters:
            [
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
                Setter.Create(TextElement.FontSizeProperty, _ => NaiveTheme.Metrics.FontSizeMedium),
                Setter.Create(Control.CornerRadiusProperty, _ => NaiveTheme.Metrics.BorderRadius),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Exclude = VisualStateFlags.Enabled,
                    Setters =
                    [
                        Setter.Create(TextElement.ForegroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).TextDisabled
                        ),
                    ],
                },
            ],
            transitions: null
        );

    /// <summary>
    /// Creates the NaiveUI style for <see cref="ToggleSwitch"/> matching Sketch track and thumb colors.
    /// </summary>
    /// <returns>
    /// A derived <see cref="Style"/> targeting <see cref="ToggleSwitch"/>.
    /// </returns>
    private static Style CreateToggleSwitchStyle() =>
        Style.DeriveFromDefault<ToggleSwitch>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).SwitchOff
                ),
                Setter.Create(ToggleSwitch.ThumbBrushProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).SwitchThumb
                ),
                Setter.Create(TextElement.ForegroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).Text2
                ),
            ],
            triggers:
            [
                new StateTrigger
                {
                    Match = VisualStateFlags.Checked,
                    Setters =
                    [
                        Setter.Create(Control.BackgroundProperty, theme =>
                            NaiveTheme.ResolvePalette(theme).SwitchOn
                        ),
                    ],
                },
            ],
            transitions: CreateColorTransitions()
        );

    /// <summary>
    /// Creates the NaiveUI style for built-in <see cref="ProgressBar"/> controls.
    /// </summary>
    /// <returns>
    /// A derived <see cref="Style"/> targeting <see cref="ProgressBar"/>.
    /// </returns>
    private static Style CreateProgressBarStyle() =>
        Style.DeriveFromDefault<ProgressBar>(
            setters:
            [
                Setter.Create(Control.BackgroundProperty, theme =>
                    NaiveTheme.ResolvePalette(theme).ProgressRail
                ),
                Setter.Create(Control.CornerRadiusProperty, _ => 4.0),
                Setter.Create(FrameworkElement.MinHeightProperty, _ =>
                    NaiveTheme.Metrics.ProgressLineHeight
                ),
            ],
            triggers: null,
            transitions: null
        );

    /// <summary>
    /// Creates the NaiveUI style for built-in <see cref="Slider"/> controls.
    /// </summary>
    /// <returns>
    /// A derived <see cref="Style"/> targeting <see cref="Slider"/>.
    /// </returns>
    private static Style CreateSliderStyle() =>
        Style.DeriveFromDefault<Slider>(setters: [Setter.Create(Control.BackgroundProperty, theme =>
                {
                    NaivePalette palette = NaiveTheme.ResolvePalette(theme);
                    return palette.IsDark
                        ? Color.FromArgb(51, 255, 255, 255)
                        : Color.FromHex("#DBDBDF");
                }), Setter.Create(TextElement.ForegroundProperty, theme => NaiveTheme.ResolvePalette(theme).Primary), Setter.Create(Slider.ThumbBrushProperty, _ => Color.FromHex("#FFFFFF")), Setter.Create(Slider.ThumbBorderBrushProperty, theme => NaiveTheme.ResolvePalette(theme).Primary)], triggers: [new StateTrigger { Match = VisualStateFlags.Hot, Setters = [Setter.Create(TextElement.ForegroundProperty, theme => NaiveTheme.ResolvePalette(theme).PrimaryHover), Setter.Create(Slider.ThumbBorderBrushProperty, theme => NaiveTheme.ResolvePalette(theme).PrimaryHover)] }], transitions: CreateColorTransitions());

    /// <summary>
    /// Creates smooth NaiveUI color transitions for background, border, and foreground changes.
    /// </summary>
    /// <returns>
    /// Read-only list of standard color <see cref="Transition"/> definitions.
    /// </returns>
    private static IReadOnlyList<Transition> CreateColorTransitions() =>
        [
            Transition.Create(Control.BackgroundProperty, DefaultTransitionMs, Easing.EaseOutCubic),
            Transition.Create(
                Control.BorderBrushProperty,
                DefaultTransitionMs,
                Easing.EaseOutCubic
            ),
            Transition.Create(
                TextElement.ForegroundProperty,
                DefaultTransitionMs,
                Easing.EaseOutCubic
            ),
        ];
}
