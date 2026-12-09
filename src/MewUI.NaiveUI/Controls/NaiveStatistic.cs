using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI statistic metric display with muted label, prominent value, and optional prefix/suffix decorators.
/// </summary>
/// <remarks>
/// Mirrors <c>数据展示/统计数据</c> from the Sketch design library with 14px secondary labels and 24px medium value text.
/// </remarks>
public class NaiveStatistic : UserControl
{
    /// <summary>
    /// Muted metric label text block.
    /// </summary>
    private readonly TextBlock _labelBlock;

    /// <summary>
    /// Optional prefix text block rendered before <see cref="_valueBlock"/>.
    /// </summary>
    private readonly TextBlock _prefixBlock;

    /// <summary>
    /// Prominent statistic value text block.
    /// </summary>
    private readonly TextBlock _valueBlock;

    /// <summary>
    /// Optional suffix text block rendered after <see cref="_valueBlock"/>.
    /// </summary>
    private readonly TextBlock _suffixBlock;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveStatistic"/> class.
    /// </summary>
    public NaiveStatistic()
    {
        HorizontalAlignment = HorizontalAlignment.Left;

        _labelBlock = new TextBlock { FontSize = 14.0 };

        _prefixBlock = new TextBlock
        {
            FontSize = 18.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 4, 2),
            IsVisible = false,
        };

        _valueBlock = new TextBlock
        {
            FontSize = 24.0,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Bottom,
        };

        _suffixBlock = new TextBlock
        {
            FontSize = 14.0,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(4, 0, 0, 3),
            IsVisible = false,
        };

        StackPanel valueRow = new()
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        valueRow.Add(_prefixBlock);
        valueRow.Add(_valueBlock);
        valueRow.Add(_suffixBlock);

        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 4.0 };
        root.Add(_labelBlock);
        root.Add(valueRow);

        Content = root;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveStatistic"/> class with label and formatted value.
    /// </summary>
    /// <param name="label">
    /// Metric caption.
    /// </param>
    /// <param name="value">
    /// Formatted value string.
    /// </param>
    public NaiveStatistic(string label, string value)
        : this()
    {
        Label = label;
        Value = value;
    }

    /// <summary>
    /// Gets or sets the statistic caption label.
    /// </summary>
    public string Label
    {
        get => _labelBlock.Text;
        set => _labelBlock.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets the formatted metric value text.
    /// </summary>
    public string Value
    {
        get => _valueBlock.Text;
        set => _valueBlock.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets optional prefix text (such as currency or trend symbols).
    /// </summary>
    public string? Prefix
    {
        get => _prefixBlock.Text;
        set
        {
            _prefixBlock.Text = value ?? string.Empty;
            _prefixBlock.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    /// <summary>
    /// Gets or sets optional suffix text (such as units or ratios).
    /// </summary>
    public string? Suffix
    {
        get => _suffixBlock.Text;
        set
        {
            _suffixBlock.Text = value ?? string.Empty;
            _suffixBlock.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    /// <summary>
    /// Gets or sets an optional semantic accent color applied to the value text.
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            ApplyThemeVisuals(Theme);
        }
    }

    /// <summary>
    /// Configures <see cref="Prefix"/> fluently.
    /// </summary>
    /// <param name="prefix">
    /// Prefix text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveStatistic"/> instance.
    /// </returns>
    public NaiveStatistic SetPrefix(string prefix)
    {
        Prefix = prefix;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Suffix"/> fluently.
    /// </summary>
    /// <param name="suffix">
    /// Suffix text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveStatistic"/> instance.
    /// </returns>
    public NaiveStatistic SetSuffix(string suffix)
    {
        Suffix = suffix;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Semantic status color.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveStatistic"/> instance.
    /// </returns>
    public NaiveStatistic SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Refreshes label and value foreground colors when the active MewUI theme changes.
    /// </summary>
    /// <param name="oldTheme">
    /// Previous theme.
    /// </param>
    /// <param name="newTheme">
    /// New active theme.
    /// </param>
    protected override void OnThemeChanged(Theme oldTheme, Theme newTheme)
    {
        base.OnThemeChanged(oldTheme, newTheme);
        ApplyThemeVisuals(newTheme);
    }

    /// <summary>
    /// Synchronizes typography colors with the active Light/Dark palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        Color valueColor =
            _status == NaiveStatus.Default ? palette.Text1 : palette.GetSemanticColor(_status);

        _labelBlock.Foreground = palette.Text3;
        _prefixBlock.Foreground = valueColor;
        _valueBlock.Foreground = valueColor;
        _suffixBlock.Foreground = palette.Text3;
    }
}
