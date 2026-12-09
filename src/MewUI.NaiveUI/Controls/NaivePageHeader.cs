using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// NaiveUI page header combining optional breadcrumb navigation, back button, avatar, title, subtitle, extra actions, and body slot.
/// </summary>
/// <remarks>
/// Mirrors <c>通用/页头</c> from the Sketch design library for structured detail and dashboard views.
/// </remarks>
public class NaivePageHeader : UserControl
{
    /// <summary>
    /// Optional breadcrumb host displayed above the title row.
    /// </summary>
    private readonly ContentControl _headerHost;

    /// <summary>
    /// Back arrow button rendered when <see cref="ShowBack"/> is <c>true</c>.
    /// </summary>
    private readonly NaiveButton _backButton;

    /// <summary>
    /// Optional leading avatar host.
    /// </summary>
    private readonly ContentControl _avatarHost;

    /// <summary>
    /// Primary title text block.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Secondary muted subtitle text block.
    /// </summary>
    private readonly TextBlock _subtitleBlock;

    /// <summary>
    /// Trailing extra actions slot.
    /// </summary>
    private readonly ContentControl _extraHost;

    /// <summary>
    /// Optional content slot rendered below the main title row.
    /// </summary>
    private readonly ContentControl _bodyHost;

    /// <summary>
    /// Occurs when the back arrow button is clicked.
    /// </summary>
    public event Action? BackClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePageHeader"/> class.
    /// </summary>
    public NaivePageHeader()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _headerHost = new ContentControl { IsVisible = false, Margin = new Thickness(0, 0, 0, 8) };

        _backButton = new NaiveButton()
            .SetIcon(NaiveIconKind.ArrowLeft)
            .Quaternary()
            .Size(NaiveSize.Small);
        _backButton.Click += () => BackClicked?.Invoke();

        _avatarHost = new ContentControl
        {
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _titleBlock = new TextBlock
        {
            FontSize = 18.0,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _subtitleBlock = new TextBlock
        {
            FontSize = 14.0,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
        };

        StackPanel leftGroup = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        leftGroup.Add(_backButton);
        leftGroup.Add(_avatarHost);
        leftGroup.Add(_titleBlock);
        leftGroup.Add(_subtitleBlock);

        _extraHost = new ContentControl
        {
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
        };

        DockPanel mainRow = new() { LastChildFill = true };
        DockPanel.SetDock(_extraHost, Dock.Right);
        mainRow.Add(_extraHost);
        mainRow.Add(leftGroup);

        _bodyHost = new ContentControl { IsVisible = false, Margin = new Thickness(0, 14, 0, 0) };

        StackPanel root = new() { Orientation = Orientation.Vertical, Spacing = 0 };
        root.Add(_headerHost);
        root.Add(mainRow);
        root.Add(_bodyHost);

        Content = root;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaivePageHeader"/> class with title and optional subtitle.
    /// </summary>
    /// <param name="title">
    /// Header title text.
    /// </param>
    /// <param name="subtitle">
    /// Optional subtitle text.
    /// </param>
    public NaivePageHeader(string title, string? subtitle = null)
        : this()
    {
        Title = title;
        Subtitle = subtitle;
    }

    /// <summary>
    /// Gets or sets the main header title.
    /// </summary>
    public string Title
    {
        get => _titleBlock.Text;
        set => _titleBlock.Text = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets the muted subtitle displayed next to <see cref="Title"/>.
    /// </summary>
    public string? Subtitle
    {
        get => _subtitleBlock.Text;
        set
        {
            _subtitleBlock.Text = value ?? string.Empty;
            _subtitleBlock.IsVisible = !string.IsNullOrWhiteSpace(value);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the back arrow button is visible.
    /// </summary>
    public bool ShowBack
    {
        get => _backButton.IsVisible;
        set => _backButton.IsVisible = value;
    }

    /// <summary>
    /// Gets or sets an optional header top slot (typically a <see cref="NaiveBreadcrumb"/>).
    /// </summary>
    public Element? Header
    {
        get => _headerHost.Content;
        set
        {
            _headerHost.Content = value;
            _headerHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets an optional avatar element placed before the title.
    /// </summary>
    public Element? Avatar
    {
        get => _avatarHost.Content;
        set
        {
            _avatarHost.Content = value;
            _avatarHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets trailing extra action controls aligned to the right of the header row.
    /// </summary>
    public Element? Extra
    {
        get => _extraHost.Content;
        set
        {
            _extraHost.Content = value;
            _extraHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Gets or sets optional summary content rendered beneath the header bar.
    /// </summary>
    public Element? HeaderContent
    {
        get => _bodyHost.Content;
        set
        {
            _bodyHost.Content = value;
            _bodyHost.IsVisible = value is not null;
        }
    }

    /// <summary>
    /// Configures <see cref="Header"/> fluently.
    /// </summary>
    /// <param name="header">
    /// Top header element (such as a breadcrumb).
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePageHeader"/> instance.
    /// </returns>
    public NaivePageHeader SetHeader(Element header)
    {
        Header = header;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Avatar"/> fluently.
    /// </summary>
    /// <param name="avatar">
    /// Avatar element.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePageHeader"/> instance.
    /// </returns>
    public NaivePageHeader SetAvatar(Element avatar)
    {
        Avatar = avatar;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Extra"/> fluently.
    /// </summary>
    /// <param name="extra">
    /// Right-aligned action controls.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePageHeader"/> instance.
    /// </returns>
    public NaivePageHeader SetExtra(Element extra)
    {
        Extra = extra;
        return this;
    }

    /// <summary>
    /// Configures <see cref="HeaderContent"/> fluently.
    /// </summary>
    /// <param name="content">
    /// Body content below the title row.
    /// </param>
    /// <returns>
    /// The current <see cref="NaivePageHeader"/> instance.
    /// </returns>
    public NaivePageHeader SetContent(Element content)
    {
        HeaderContent = content;
        return this;
    }

    /// <summary>
    /// Refreshes title and subtitle colors when the active theme changes.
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
        _titleBlock.Foreground = palette.Text1;
        _subtitleBlock.Foreground = palette.Text3;
    }
}
