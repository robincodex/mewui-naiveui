using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI status result page displaying a prominent semantic/HTTP emblem, title, description, and optional action footer.
/// </summary>
/// <remarks>
/// Mirrors <c>反馈/结果页</c> from the Sketch design library (Info, Success, Warning, Error, 403, 404, 500).
/// </remarks>
public class NaiveResult : UserControl
{
    /// <summary>
    /// Large vector icon displayed for semantic statuses.
    /// </summary>
    private readonly NaiveIcon _icon;

    /// <summary>
    /// Large HTTP status code text displayed for 403/404/500 presets.
    /// </summary>
    private readonly TextBlock _httpCodeBlock;

    /// <summary>
    /// Result primary heading text block.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Result secondary description text block.
    /// </summary>
    private readonly TextBlock _descriptionBlock;

    /// <summary>
    /// Optional footer slot for recovery or navigation buttons.
    /// </summary>
    private readonly ContentControl _footerHost;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveResultStatus _status = NaiveResultStatus.Info;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveResult"/> class.
    /// </summary>
    public NaiveResult()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(24, 32, 24, 32);

        _icon = new NaiveIcon(NaiveIconKind.Info, 56.0)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        _httpCodeBlock = new TextBlock
        {
            FontSize = 48.0,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            IsVisible = false,
        };

        _titleBlock = new TextBlock
        {
            FontSize = 24.0,
            FontWeight = FontWeight.Medium,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 0),
        };

        _descriptionBlock = new TextBlock
        {
            FontSize = 14.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0),
        };

        _footerHost = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 20, 0, 0),
            IsVisible = false,
        };

        StackPanel stack = new()
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        stack.Add(_icon);
        stack.Add(_httpCodeBlock);
        stack.Add(_titleBlock);
        stack.Add(_descriptionBlock);
        stack.Add(_footerHost);

        Content = stack;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveResult"/> class with status, title, and description.
    /// </summary>
    /// <param name="status">
    /// Result status or HTTP preset.
    /// </param>
    /// <param name="title">
    /// Primary title.
    /// </param>
    /// <param name="description">
    /// Secondary explanation.
    /// </param>
    public NaiveResult(NaiveResultStatus status, string title, string? description = null)
        : this()
    {
        Status = status;
        Title = title;
        Description = description;
    }

    /// <summary>
    /// Gets or sets the semantic or HTTP status preset.
    /// </summary>
    public NaiveResultStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            ApplyThemeVisuals(Theme);
        }
    }

    /// <summary>
    /// Gets or sets the result heading title.
    /// </summary>
    public string Title
    {
        get => _titleBlock.Text;
        set => _titleBlock.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets the secondary description text.
    /// </summary>
    public string? Description
    {
        get => _descriptionBlock.Text;
        set
        {
            _descriptionBlock.Text = value ?? string.Empty;
            _descriptionBlock.IsVisible = !string.IsNullOrWhiteSpace(value);
        }
    }

    /// <summary>
    /// Gets or sets the optional footer element (typically action buttons).
    /// </summary>
    public Element? Footer
    {
        get => _footerHost.Content;
        set
        {
            _footerHost.Content = value;
            _footerHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Configures <see cref="Footer"/> fluently.
    /// </summary>
    /// <param name="footer">
    /// Action footer element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveResult"/> instance.
    /// </returns>
    public NaiveResult SetFooter(Element footer)
    {
        Footer = footer;
        return this;
    }

    /// <summary>
    /// Refreshes icon, code badge, and typography colors on theme changes.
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
    /// Synchronizes visual emblem and text colors with the active Light/Dark palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _titleBlock.Foreground = palette.Text1;
        _descriptionBlock.Foreground = palette.Text3;

        switch (_status)
        {
            case NaiveResultStatus.Http403:
                ShowHttpCode("403", palette.Warning);
                break;
            case NaiveResultStatus.Http404:
                ShowHttpCode("404", palette.Info);
                break;
            case NaiveResultStatus.Http500:
                ShowHttpCode("500", palette.Error);
                break;
            case NaiveResultStatus.Success:
                ShowSemanticIcon(NaiveIconKind.Success, palette.Success);
                break;
            case NaiveResultStatus.Warning:
                ShowSemanticIcon(NaiveIconKind.Warning, palette.Warning);
                break;
            case NaiveResultStatus.Error:
                ShowSemanticIcon(NaiveIconKind.Error, palette.Error);
                break;
            default:
                ShowSemanticIcon(NaiveIconKind.Info, palette.Info);
                break;
        }
    }

    /// <summary>
    /// Switches the emblem area to display a large vector status icon.
    /// </summary>
    /// <param name="kind">
    /// Built-in vector icon kind.
    /// </param>
    /// <param name="color">
    /// Icon tint color.
    /// </param>
    private void ShowSemanticIcon(NaiveIconKind kind, Color color)
    {
        _icon.Kind = kind;
        _icon.ColorOverride = color;
        _icon.IsVisible = true;
        _httpCodeBlock.IsVisible = false;
    }

    /// <summary>
    /// Switches the emblem area to display a large HTTP status code.
    /// </summary>
    /// <param name="code">
    /// HTTP status code text.
    /// </param>
    /// <param name="color">
    /// Accent color.
    /// </param>
    private void ShowHttpCode(string code, Color color)
    {
        _httpCodeBlock.Text = code;
        _httpCodeBlock.Foreground = color;
        _httpCodeBlock.IsVisible = true;
        _icon.IsVisible = false;
    }
}
