using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a file item tracked by <see cref="NaiveUpload"/>.
/// </summary>
/// <param name="Id">
/// Unique file entry identifier.
/// </param>
/// <param name="FileName">
/// Display file name.
/// </param>
/// <param name="FullPath">
/// Local filesystem path selected by the user.
/// </param>
/// <param name="Status">
/// Upload status accent (defaults to <see cref="NaiveStatus.Success"/>).
/// </param>
public sealed record NaiveUploadFile(
    string Id,
    string FileName,
    string FullPath,
    NaiveStatus Status = NaiveStatus.Success
);

/// <summary>
/// Dashed NaiveUI upload drop-zone surface used when <see cref="NaiveUpload.IsDragger"/> is enabled.
/// </summary>
internal sealed class NaiveUploadDraggerSurface : UserControl
{
    /// <summary>
    /// Dash pattern used for the Sketch upload drop-zone outline.
    /// </summary>
    private static readonly double[] DashPattern = [5.0, 4.0];

    /// <summary>
    /// Cached stroke style for the dashed upload drop-zone border.
    /// </summary>
    private static readonly StrokeStyle DashedStrokeStyle = new() { DashArray = DashPattern };

    /// <summary>
    /// Primary instructional text.
    /// </summary>
    private readonly TextBlock _titleBlock;

    /// <summary>
    /// Secondary hint text.
    /// </summary>
    private readonly TextBlock _hintBlock;

    /// <summary>
    /// Leading upload vector icon.
    /// </summary>
    private readonly NaiveIcon _icon;

    /// <summary>
    /// Click callback triggering file selection.
    /// </summary>
    private readonly Action _onClick;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveUploadDraggerSurface"/> class.
    /// </summary>
    /// <param name="title">
    /// Primary instruction text.
    /// </param>
    /// <param name="hint">
    /// Secondary hint text.
    /// </param>
    /// <param name="onClick">
    /// Trigger callback.
    /// </param>
    internal NaiveUploadDraggerSurface(string title, string hint, Action onClick)
    {
        _onClick = onClick;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Padding = new Thickness(24, 22, 24, 22);
        Cursor = CursorType.Hand;

        _icon = new NaiveIcon(NaiveIconKind.Upload, 32.0)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        _titleBlock = new TextBlock
        {
            Text = title,
            FontSize = 15.0,
            FontWeight = FontWeight.Medium,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0),
        };

        _hintBlock = new TextBlock
        {
            Text = hint,
            FontSize = 13.0,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 4, 0, 0),
        };

        StackPanel stack = new()
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        stack.Add(_icon);
        stack.Add(_titleBlock);
        stack.Add(_hintBlock);
        Content = stack;
        ApplyThemeVisuals(Theme);
    }

    /// <summary>
    /// Updates typography and icon colors on theme change.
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
    /// Repaints hover accent border when pointer enters.
    /// </summary>
    protected override void OnMouseEnter()
    {
        base.OnMouseEnter();
        InvalidateVisual();
    }

    /// <summary>
    /// Restores default dashed border when pointer leaves.
    /// </summary>
    protected override void OnMouseLeave()
    {
        base.OnMouseLeave();
        InvalidateVisual();
    }

    /// <summary>
    /// Triggers the file picker when clicked.
    /// </summary>
    /// <param name="e">
    /// Mouse event arguments.
    /// </param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (IsEffectivelyEnabled && e.Button == MouseButton.Left)
        {
            e.Handled = true;
            _onClick();
        }
    }

    /// <summary>
    /// Renders the dashed NaiveUI dragger zone background and dashed rounded border.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        double radius = NaiveTheme.Metrics.BorderRadius;
        Rect rect = GetSnappedBorderBounds(Bounds);

        Color fill = palette.ActionBackground;
        Color border = IsMouseOver && IsEffectivelyEnabled ? palette.PrimaryHover : palette.Border;

        context.FillRoundedRectangle(rect, radius, radius, fill);
        Rect strokeRect = new(
            rect.X + 0.5,
            rect.Y + 0.5,
            Math.Max(0, rect.Width - 1.0),
            Math.Max(0, rect.Height - 1.0)
        );
        context.DrawRoundedRectangle(
            strokeRect,
            radius,
            radius,
            new Pen(border, 1.0, DashedStrokeStyle)
        );
    }

    /// <summary>
    /// Synchronizes icon and text colors with the active Light/Dark palette.
    /// </summary>
    /// <param name="theme">
    /// Active theme.
    /// </param>
    private void ApplyThemeVisuals(Theme? theme)
    {
        NaivePalette palette = NaiveTheme.ResolvePalette(theme);
        _icon.ColorOverride = palette.Text3;
        _titleBlock.Foreground = palette.Text1;
        _hintBlock.Foreground = palette.Text3;
    }
}

/// <summary>
/// NaiveUI file upload control supporting Button and Dragger drop-zone styles backed by MewUI's cross-platform <see cref="FileDialog"/>.
/// </summary>
/// <remarks>
/// Mirrors <c>数据录入/上传</c> from the Sketch design library with removable file list items and max-file constraints.
/// </remarks>
public class NaiveUpload : UserControl
{
    /// <summary>
    /// Uploaded file entries.
    /// </summary>
    private readonly List<NaiveUploadFile> _files = [];

    /// <summary>
    /// Root vertical layout holding trigger surface and file list stack.
    /// </summary>
    private readonly StackPanel _rootStack;

    /// <summary>
    /// Host container for either the upload button or the dashed dragger surface.
    /// </summary>
    private readonly ContentControl _triggerHost;

    /// <summary>
    /// Vertical list rendering uploaded files.
    /// </summary>
    private readonly StackPanel _fileListStack;

    /// <summary>
    /// Backing field for <see cref="IsDragger"/>.
    /// </summary>
    private bool _isDragger;

    /// <summary>
    /// Tracks whether this upload control has been disposed so late async file-dialog continuations are ignored.
    /// </summary>
    private bool _isDisposed;

    /// <summary>
    /// Explicit custom button label, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customButtonText;

    /// <summary>
    /// Explicit custom dragger title, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customDraggerTitle;

    /// <summary>
    /// Explicit custom dragger hint, or <see langword="null"/> to resolve from <see cref="NaiveI18n.Current"/>.
    /// </summary>
    private string? _customDraggerHint;

    /// <summary>
    /// Tracks whether this control is currently subscribed to <see cref="NaiveI18n.Changed"/>.
    /// </summary>
    private bool _localeSubscribed;

    /// <summary>
    /// Occurs whenever files are added or removed.
    /// </summary>
    public event Action<IReadOnlyList<NaiveUploadFile>>? FilesChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveUpload"/> class.
    /// </summary>
    public NaiveUpload()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _triggerHost = new ContentControl();
        _fileListStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 6.0,
            Margin = new Thickness(0, 10, 0, 0),
        };

        _rootStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0 };
        _rootStack.Add(_triggerHost);
        _rootStack.Add(_fileListStack);
        Content = _rootStack;

        RebuildTrigger();
    }

    /// <summary>
    /// Gets the read-only list of currently attached files.
    /// </summary>
    public IReadOnlyList<NaiveUploadFile> Files => _files;

    /// <summary>
    /// Gets or sets a value indicating whether to display the dashed dragger box instead of a standard upload button.
    /// </summary>
    public bool IsDragger
    {
        get => _isDragger;
        set
        {
            _isDragger = value;
            RebuildTrigger();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether multiple files can be selected in a single dialog prompt.
    /// </summary>
    public bool Multiple { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum number of files allowed in <see cref="Files"/>.
    /// </summary>
    public int MaxFiles { get; set; } = 10;

    /// <summary>
    /// Gets or sets the button label used when <see cref="IsDragger"/> is <c>false</c>
    /// (defaults to <see cref="NaiveLocale.UploadButtonText"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string ButtonText
    {
        get => _customButtonText ?? NaiveI18n.Current.UploadButtonText;
        set
        {
            _customButtonText = value ?? string.Empty;
            RebuildTrigger();
        }
    }

    /// <summary>
    /// Gets or sets the primary dragger prompt text when <see cref="IsDragger"/> is <c>true</c>
    /// (defaults to <see cref="NaiveLocale.UploadDraggerTitle"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string DraggerTitle
    {
        get => _customDraggerTitle ?? NaiveI18n.Current.UploadDraggerTitle;
        set
        {
            _customDraggerTitle = value ?? string.Empty;
            RebuildTrigger();
        }
    }

    /// <summary>
    /// Gets or sets the secondary dragger hint text
    /// (defaults to <see cref="NaiveLocale.UploadDraggerHint"/> from <see cref="NaiveI18n.Current"/>).
    /// </summary>
    public string DraggerHint
    {
        get => _customDraggerHint ?? NaiveI18n.Current.UploadDraggerHint;
        set
        {
            _customDraggerHint = value ?? string.Empty;
            RebuildTrigger();
        }
    }

    /// <summary>
    /// Gets or sets optional file dialog filters.
    /// </summary>
    public IReadOnlyList<FileFilter>? Filters { get; set; }

    /// <summary>
    /// Configures <see cref="IsDragger"/> fluently.
    /// </summary>
    /// <param name="dragger">
    /// Whether to display dragger drop-zone mode.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveUpload"/> instance.
    /// </returns>
    public NaiveUpload Dragger(bool dragger = true)
    {
        IsDragger = dragger;
        return this;
    }

    /// <summary>
    /// Adds file paths programmatically respecting <see cref="MaxFiles"/>.
    /// </summary>
    /// <param name="paths">
    /// File paths to append.
    /// </param>
    public void AddFilePaths(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        bool addedAny = false;

        foreach (string path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || _files.Count >= MaxFiles)
            {
                break;
            }

            string name = Path.GetFileName(path);
            _files.Add(new NaiveUploadFile(Guid.NewGuid().ToString("N"), name, path));
            addedAny = true;
        }

        if (addedAny)
        {
            RebuildFileList();
            FilesChanged?.Invoke(_files);
        }
    }

    /// <summary>
    /// Removes a file entry by its unique <see cref="NaiveUploadFile.Id"/>.
    /// </summary>
    /// <param name="id">
    /// File entry identifier.
    /// </param>
    /// <returns>
    /// <c>true</c> if removed; otherwise <c>false</c>.
    /// </returns>
    public bool RemoveFile(string id)
    {
        int idx = _files.FindIndex(f => string.Equals(f.Id, id, StringComparison.Ordinal));
        if (idx < 0)
        {
            return false;
        }

        _files.RemoveAt(idx);
        RebuildFileList();
        FilesChanged?.Invoke(_files);
        return true;
    }

    /// <summary>
    /// Subscribes to <see cref="NaiveI18n.Changed"/> while attached so upload prompts refresh live on locale changes.
    /// </summary>
    /// <param name="oldRoot">
    /// Previous visual root.
    /// </param>
    /// <param name="newRoot">
    /// New visual root, or <see langword="null"/> when detached.
    /// </param>
    protected override void OnVisualRootChanged(Element? oldRoot, Element? newRoot)
    {
        base.OnVisualRootChanged(oldRoot, newRoot);
        if (newRoot is not null)
        {
            if (!_localeSubscribed)
            {
                NaiveI18n.Changed += HandleLocaleChanged;
                _localeSubscribed = true;
            }

            RebuildTrigger();
        }
        else if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }
    }

    /// <summary>
    /// Marks the control disposed and detaches locale subscriptions so pending callbacks do not mutate disposed state.
    /// </summary>
    protected override void OnDispose()
    {
        if (_localeSubscribed)
        {
            NaiveI18n.Changed -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        _isDisposed = true;
        base.OnDispose();
    }

    /// <summary>
    /// Rebuilds the trigger button or dragger surface whenever the active locale changes.
    /// </summary>
    /// <param name="_">
    /// Newly activated locale.
    /// </param>
    private void HandleLocaleChanged(NaiveLocale _) => RebuildTrigger();

    /// <summary>
    /// Opens the platform file dialog asynchronously and appends selected files.
    /// </summary>
    /// <remarks>
    /// Catches platform dialog failures so the <see langword="async void"/> UI event handler never crashes the host process.
    /// </remarks>
    private async void BrowseFilesAsync()
    {
        if (_isDisposed || !IsEffectivelyEnabled || _files.Count >= MaxFiles)
        {
            return;
        }

        Window? owner = NaiveOverlayAnchorHelper.FindWindow(this);
        OpenFileDialogOptions options = new()
        {
            Owner = owner,
            Title = ButtonText,
            Multiselect = Multiple,
            Filters = Filters,
        };

        string[]? picked;
        try
        {
            picked = await FileDialog.OpenFilesAsync(options);
        }
        catch (Exception)
        {
            // Platform file-dialog errors or cancelled/headless environments must not crash the UI event handler.
            return;
        }

        if (
            _isDisposed
            || !IsEffectivelyEnabled
            || (owner is not null && NaiveOverlayAnchorHelper.FindWindow(this) is null)
        )
        {
            return;
        }

        if (picked is not null && picked.Length > 0)
        {
            AddFilePaths(picked);
        }
    }

    /// <summary>
    /// Rebuilds the trigger element according to <see cref="IsDragger"/>.
    /// </summary>
    private void RebuildTrigger()
    {
        if (_isDragger)
        {
            _triggerHost.Content = new NaiveUploadDraggerSurface(
                DraggerTitle,
                DraggerHint,
                BrowseFilesAsync
            );
        }
        else
        {
            NaiveButton uploadBtn = new NaiveButton(ButtonText).SetIcon(NaiveIconKind.Upload);
            uploadBtn.Click += BrowseFilesAsync;
            _triggerHost.Content = uploadBtn;
        }
    }

    /// <summary>
    /// Rebuilds visual file rows displaying file icons, names, and remove buttons.
    /// </summary>
    private void RebuildFileList()
    {
        _fileListStack.Clear();
        _fileListStack.IsVisible = _files.Count > 0;

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        foreach (NaiveUploadFile file in _files)
        {
            string id = file.Id;
            DockPanel row = new() { LastChildFill = true, Padding = new Thickness(8, 4, 8, 4) };

            NaiveIcon icon = new NaiveIcon(NaiveIconKind.File, 15.0).SetColor(
                palette.GetSemanticColor(file.Status)
            );
            icon.Margin = new Thickness(0, 0, 8, 0);

            NaiveButton removeBtn = new NaiveButton()
                .SetIcon(NaiveIconKind.Close)
                .Quaternary()
                .Size(NaiveSize.Tiny);
            removeBtn.VerticalAlignment = VerticalAlignment.Center;
            removeBtn.Click += () => RemoveFile(id);

            TextBlock nameBlock = new()
            {
                Text = file.FileName,
                FontSize = 13.0,
                Foreground = palette.Text2,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };

            DockPanel.SetDock(icon, Dock.Left);
            DockPanel.SetDock(removeBtn, Dock.Right);
            row.Add(icon);
            row.Add(removeBtn);
            row.Add(nameBlock);
            _fileListStack.Add(row);
        }
    }
}
