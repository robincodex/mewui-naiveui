using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Context passed to <see cref="NaiveDynamicTags.RenderTag"/> for customizing individual rendered tags
/// (matching NaiveUI's <c>render-tag</c> prop).
/// </summary>
/// <param name="Tag">
/// Tag label text at <paramref name="Index"/>.
/// </param>
/// <param name="Index">
/// Zero-based tag index.
/// </param>
/// <param name="IsClosable">
/// Whether closing tags is currently allowed on the owning <see cref="NaiveDynamicTags"/>.
/// </param>
/// <param name="IsDisabled">
/// Whether the owning <see cref="NaiveDynamicTags"/> is disabled.
/// </param>
/// <param name="Close">
/// Callback removing this tag at <paramref name="Index"/>.
/// </param>
public sealed record NaiveDynamicTagRenderContext(
    string Tag,
    int Index,
    bool IsClosable,
    bool IsDisabled,
    Action Close
);

/// <summary>
/// Context passed to <see cref="NaiveDynamicTags.RenderTrigger"/> for customizing the add-tag trigger button
/// (matching NaiveUI's <c>#trigger="{ activate, disabled }"</c> slot).
/// </summary>
/// <param name="Disabled">
/// Whether adding a new tag is disabled (due to <c>IsEnabled == false</c> or reaching <see cref="NaiveDynamicTags.Max"/>).
/// </param>
/// <param name="Activate">
/// Callback activating inline tag entry mode.
/// </param>
public sealed record NaiveDynamicTagTriggerContext(bool Disabled, Action Activate);

/// <summary>
/// Context passed to <see cref="NaiveDynamicTags.RenderInput"/> for supplying a custom inline editor such as
/// <see cref="NaiveAutoComplete"/> (matching NaiveUI's <c>#input="{ submit, deactivate }"</c> slot).
/// </summary>
/// <param name="Submit">
/// Callback submitting a new tag string and exiting inline edit mode.
/// </param>
/// <param name="Deactivate">
/// Callback cancelling inline edit mode without adding a tag.
/// </param>
public sealed record NaiveDynamicTagInputContext(Action<string> Submit, Action Deactivate);

/// <summary>
/// NaiveUI dynamic tags input control matching web <c>n-dynamic-tags</c>, enabling inline creation and removal of
/// <see cref="NaiveTag"/> chips with dashed <c>+</c> trigger switching to an inline editor, semantic types, custom
/// colors, sizes, pill rounding, max tag count limits, <see cref="OnCreate"/> transform/validation, custom
/// <see cref="RenderTag"/> / <see cref="RenderTrigger"/> / <see cref="RenderInput"/> slots, disabled state, and
/// <see cref="NaiveForm"/> validation status.
/// </summary>
/// <remarks>
/// Aligns the inline dashed <c>+</c> trigger button and inline <see cref="TextBox"/> to the exact NaiveUI height of
/// hosted <see cref="NaiveTag"/> chips (<c>22px</c> Small, <c>28px</c> Medium, <c>34px</c> Large) so wrapping lines
/// never jump vertically when entering or exiting inline edit mode.
/// </remarks>
public class NaiveDynamicTags : UserControl
{
    /// <summary>
    /// Wrapping container arranging rendered tags and the trailing trigger button or inline input.
    /// </summary>
    private readonly WrapPanel _wrapPanel;

    /// <summary>
    /// Backing list of active tag strings.
    /// </summary>
    private readonly List<string> _tags = [];

    /// <summary>
    /// Backing field for <see cref="TagType"/>.
    /// </summary>
    private NaiveStatus _tagType = NaiveStatus.Default;

    /// <summary>
    /// Backing field for <see cref="TagSize"/>.
    /// </summary>
    private NaiveSize _tagSize = NaiveSize.Medium;

    /// <summary>
    /// Backing field for <see cref="IsRound"/>.
    /// </summary>
    private bool _isRound;

    /// <summary>
    /// Backing field for <see cref="IsClosable"/>.
    /// </summary>
    private bool _isClosable = true;

    /// <summary>
    /// Backing field for <see cref="IsBordered"/>.
    /// </summary>
    private bool _isBordered = true;

    /// <summary>
    /// Backing field for <see cref="IsStrong"/>.
    /// </summary>
    private bool _isStrong;

    /// <summary>
    /// Backing field for <see cref="TagColor"/>.
    /// </summary>
    private NaiveTagColor? _tagColor;

    /// <summary>
    /// Backing field for <see cref="Max"/>.
    /// </summary>
    private int? _max;

    /// <summary>
    /// Backing field for <see cref="InputPlaceholder"/>.
    /// </summary>
    private string _inputPlaceholder = string.Empty;

    /// <summary>
    /// Backing field for <see cref="InputWidth"/>.
    /// </summary>
    private double _inputWidth = 88.0;

    /// <summary>
    /// Backing field for <see cref="AllowDuplicates"/>.
    /// </summary>
    private bool _allowDuplicates = true;

    /// <summary>
    /// Backing field for <see cref="Status"/>.
    /// </summary>
    private NaiveStatus _status = NaiveStatus.Default;

    /// <summary>
    /// Tracks whether inline tag creation input is currently visible.
    /// </summary>
    private bool _isEditing;

    /// <summary>
    /// Re-entrancy guard preventing Enter + LostFocus from double-submitting the same inline input.
    /// </summary>
    private bool _isSubmitting;

    /// <summary>
    /// Backing field for <see cref="RenderTag"/>.
    /// </summary>
    private Func<NaiveDynamicTagRenderContext, Element>? _renderTag;

    /// <summary>
    /// Backing field for <see cref="RenderTrigger"/>.
    /// </summary>
    private Func<NaiveDynamicTagTriggerContext, Element>? _renderTrigger;

    /// <summary>
    /// Backing field for <see cref="RenderInput"/>.
    /// </summary>
    private Func<NaiveDynamicTagInputContext, Element>? _renderInput;

    /// <summary>
    /// Occurs whenever tags are added, removed, or replaced.
    /// </summary>
    public event Action<IReadOnlyList<string>>? TagsChanged;

    /// <summary>
    /// Occurs when a new tag is appended.
    /// </summary>
    public event Action<string>? TagAdded;

    /// <summary>
    /// Occurs when a tag is removed, supplying the removed label and its former zero-based index.
    /// </summary>
    public event Action<string, int>? TagRemoved;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDynamicTags"/> class.
    /// </summary>
    public NaiveDynamicTags()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _wrapPanel = new WrapPanel { Orientation = Orientation.Horizontal, Spacing = 8.0 };
        Content = _wrapPanel;
        RebuildItems();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveDynamicTags"/> class with initial tags.
    /// </summary>
    /// <param name="initialTags">
    /// Initial tag labels.
    /// </param>
    public NaiveDynamicTags(IEnumerable<string> initialTags)
        : this()
    {
        SetTags(initialTags);
    }

    /// <summary>
    /// Gets the read-only list of active tag labels.
    /// </summary>
    public IReadOnlyList<string> Tags => _tags;

    /// <summary>
    /// Gets a value indicating whether inline tag input mode is currently active.
    /// </summary>
    public bool IsEditing => _isEditing;

    /// <summary>
    /// Gets or sets the semantic tag color variant (<c>Default</c>, <c>Primary</c>, <c>Info</c>, <c>Success</c>,
    /// <c>Warning</c>, or <c>Error</c>; matches NaiveUI <c>type</c>).
    /// </summary>
    public NaiveStatus TagType
    {
        get => _tagType;
        set
        {
            if (_tagType == value)
            {
                return;
            }

            _tagType = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets the tag size tier (<c>Small</c>, <c>Medium</c>, or <c>Large</c>; matches NaiveUI <c>size</c>).
    /// </summary>
    public NaiveSize TagSize
    {
        get => _tagSize;
        set
        {
            if (_tagSize == value)
            {
                return;
            }

            _tagSize = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether tags and the trigger button use pill rounding (matches NaiveUI <c>round</c>).
    /// </summary>
    public bool IsRound
    {
        get => _isRound;
        set
        {
            if (_isRound == value)
            {
                return;
            }

            _isRound = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether tags render a close icon and can be dismissed (matches NaiveUI <c>closable</c>).
    /// </summary>
    public bool IsClosable
    {
        get => _isClosable;
        set
        {
            if (_isClosable == value)
            {
                return;
            }

            _isClosable = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hosted tags draw a 1px border (matches NaiveUI <c>bordered</c>).
    /// </summary>
    public bool IsBordered
    {
        get => _isBordered;
        set
        {
            if (_isBordered == value)
            {
                return;
            }

            _isBordered = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether hosted tags render semi-bold labels.
    /// </summary>
    public bool IsStrong
    {
        get => _isStrong;
        set
        {
            if (_isStrong == value)
            {
                return;
            }

            _isStrong = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom <see cref="NaiveTagColor"/> applied uniformly to hosted tags
    /// (matches NaiveUI <c>color</c>).
    /// </summary>
    public NaiveTagColor? TagColor
    {
        get => _tagColor;
        set
        {
            _tagColor = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets the optional maximum tag count (matches NaiveUI <c>max</c>); disables adding once reached.
    /// </summary>
    public int? Max
    {
        get => _max;
        set
        {
            _max = value.HasValue ? Math.Max(0, value.Value) : null;
            if (_isEditing && IsMaxReached())
            {
                _isEditing = false;
            }

            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets placeholder text shown inside the default inline tag creation <see cref="TextBox"/>.
    /// </summary>
    public string InputPlaceholder
    {
        get => _inputPlaceholder;
        set => _inputPlaceholder = value ?? string.Empty;
    }

    /// <summary>
    /// Gets or sets the width in DIPs of the default inline tag creation <see cref="TextBox"/> (defaults to <c>88</c>).
    /// </summary>
    public double InputWidth
    {
        get => _inputWidth;
        set => _inputWidth = Math.Max(48.0, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether duplicate tag strings are permitted (defaults to <c>true</c>).
    /// </summary>
    public bool AllowDuplicates
    {
        get => _allowDuplicates;
        set => _allowDuplicates = value;
    }

    /// <summary>
    /// Gets or sets the validation status propagated from <see cref="NaiveFormItem"/> onto the trigger and inline editor.
    /// </summary>
    public NaiveStatus Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }

            _status = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional transform/validation hook invoked before creating a new tag (matches NaiveUI <c>on-create</c>).
    /// Returning <c>null</c> or whitespace cancels tag creation.
    /// </summary>
    public Func<string, string?>? OnCreate { get; set; }

    /// <summary>
    /// Gets or sets an optional custom tag element renderer (matches NaiveUI <c>render-tag</c>).
    /// </summary>
    public Func<NaiveDynamicTagRenderContext, Element>? RenderTag
    {
        get => _renderTag;
        set
        {
            _renderTag = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom trigger element renderer (matches NaiveUI <c>#trigger</c>).
    /// </summary>
    public Func<NaiveDynamicTagTriggerContext, Element>? RenderTrigger
    {
        get => _renderTrigger;
        set
        {
            _renderTrigger = value;
            RebuildItems();
        }
    }

    /// <summary>
    /// Gets or sets an optional custom inline editor renderer (matches NaiveUI <c>#input</c>, e.g. <see cref="NaiveAutoComplete"/>).
    /// </summary>
    public Func<NaiveDynamicTagInputContext, Element>? RenderInput
    {
        get => _renderInput;
        set
        {
            _renderInput = value;
            if (_isEditing)
            {
                RebuildItems();
            }
        }
    }

    /// <summary>
    /// Replaces all active tag labels fluently.
    /// </summary>
    /// <param name="tags">
    /// Sequence of tag labels.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetTags(IEnumerable<string> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);

        // Materialize and filter incoming tags before clearing _tags so self-writeback or enumeration errors preserve existing state.
        List<string> nextTags = [];
        foreach (string tag in tags)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                continue;
            }

            if (_max.HasValue && nextTags.Count >= _max.Value)
            {
                break;
            }

            nextTags.Add(tag);
        }

        _tags.Clear();
        _tags.AddRange(nextTags);

        if (_isEditing && IsMaxReached())
        {
            _isEditing = false;
        }

        RebuildItems();
        return this;
    }

    /// <summary>
    /// Configures <see cref="TagType"/> fluently.
    /// </summary>
    /// <param name="type">
    /// Target semantic tag status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetType(NaiveStatus type)
    {
        TagType = type;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TagSize"/> fluently.
    /// </summary>
    /// <param name="size">
    /// Target NaiveUI tag size tier.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetSize(NaiveSize size)
    {
        TagSize = size;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsRound"/> fluently.
    /// </summary>
    /// <param name="round">
    /// Whether to apply pill rounding.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags Round(bool round = true)
    {
        IsRound = round;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsClosable"/> fluently.
    /// </summary>
    /// <param name="closable">
    /// Whether tags can be closed.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags Closable(bool closable = true)
    {
        IsClosable = closable;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsBordered"/> fluently.
    /// </summary>
    /// <param name="bordered">
    /// Whether tags draw a 1px border.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags Bordered(bool bordered)
    {
        IsBordered = bordered;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IsStrong"/> fluently.
    /// </summary>
    /// <param name="strong">
    /// Whether tags render semi-bold text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags Strong(bool strong = true)
    {
        IsStrong = strong;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TagColor"/> fluently.
    /// </summary>
    /// <param name="color">
    /// Custom tag color set.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetColor(NaiveTagColor color)
    {
        TagColor = color;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TagColor"/> fluently from individual optional color overrides.
    /// </summary>
    /// <param name="background">
    /// Optional fill color override.
    /// </param>
    /// <param name="text">
    /// Optional text color override.
    /// </param>
    /// <param name="border">
    /// Optional border color override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetColor(
        Color? background = null,
        Color? text = null,
        Color? border = null
    )
    {
        TagColor = new NaiveTagColor(background, text, border);
        return this;
    }

    /// <summary>
    /// Configures <see cref="Max"/> fluently.
    /// </summary>
    /// <param name="max">
    /// Maximum tag count, or <c>null</c> for unlimited.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetMax(int? max)
    {
        Max = max;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InputPlaceholder"/> fluently.
    /// </summary>
    /// <param name="placeholder">
    /// Inline input placeholder text.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetInputPlaceholder(string placeholder)
    {
        InputPlaceholder = placeholder;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InputWidth"/> fluently.
    /// </summary>
    /// <param name="width">
    /// Inline input width in DIPs.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetInputWidth(double width)
    {
        InputWidth = width;
        return this;
    }

    /// <summary>
    /// Disallows duplicate tags when <paramref name="allowDuplicates"/> is <c>false</c>.
    /// </summary>
    /// <param name="allowDuplicates">
    /// Whether duplicates are permitted.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetAllowDuplicates(bool allowDuplicates)
    {
        AllowDuplicates = allowDuplicates;
        return this;
    }

    /// <summary>
    /// Configures <see cref="OnCreate"/> fluently.
    /// </summary>
    /// <param name="onCreate">
    /// Transformation/validation callback receiving raw input text and returning the final label or <c>null</c>.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetOnCreate(Func<string, string?>? onCreate)
    {
        OnCreate = onCreate;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderTag"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom tag renderer.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetRenderTag(Func<NaiveDynamicTagRenderContext, Element>? renderer)
    {
        RenderTag = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderTrigger"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom trigger renderer.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetRenderTrigger(Func<NaiveDynamicTagTriggerContext, Element>? renderer)
    {
        RenderTrigger = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RenderInput"/> fluently.
    /// </summary>
    /// <param name="renderer">
    /// Custom inline input renderer (for example hosting a <see cref="NaiveAutoComplete"/>).
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetRenderInput(Func<NaiveDynamicTagInputContext, Element>? renderer)
    {
        RenderInput = renderer;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Status"/> fluently.
    /// </summary>
    /// <param name="status">
    /// Validation status.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags SetStatus(NaiveStatus status)
    {
        Status = status;
        return this;
    }

    /// <summary>
    /// Configures the disabled state (<see cref="UIElement.IsEnabled"/>) fluently.
    /// </summary>
    /// <param name="disabled">
    /// <c>true</c> to disable adding and removing tags; <c>false</c> to enable.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveDynamicTags"/> instance.
    /// </returns>
    public NaiveDynamicTags Disabled(bool disabled = true)
    {
        IsEnabled = !disabled;
        if (disabled)
        {
            _isEditing = false;
        }

        RebuildItems();
        return this;
    }

    /// <summary>
    /// Switches the trailing trigger into active inline tag input mode (if enabled and below <see cref="Max"/>).
    /// </summary>
    public void ActivateInput()
    {
        if (!IsEnabled || IsMaxReached() || _isEditing)
        {
            return;
        }

        _isEditing = true;
        RebuildItems();
    }

    /// <summary>
    /// Exits inline tag input mode without adding a tag and restores the trigger button.
    /// </summary>
    public void DeactivateInput()
    {
        if (!_isEditing)
        {
            return;
        }

        _isEditing = false;
        RebuildItems();
    }

    /// <summary>
    /// Validates, transforms via <see cref="OnCreate"/>, and appends a new tag respecting <see cref="Max"/> and
    /// <see cref="AllowDuplicates"/>.
    /// </summary>
    /// <param name="rawText">
    /// Raw user input text.
    /// </param>
    /// <returns>
    /// <c>true</c> if the tag was added; otherwise <c>false</c>.
    /// </returns>
    public bool AddTag(string rawText)
    {
        if (!IsEnabled || IsMaxReached())
        {
            return false;
        }

        string trimmed = (rawText ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return false;
        }

        string? resolved = OnCreate is not null ? OnCreate(trimmed) : trimmed;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            return false;
        }

        string finalTag = resolved.Trim();
        if (!_allowDuplicates && _tags.Contains(finalTag, StringComparer.Ordinal))
        {
            return false;
        }

        _tags.Add(finalTag);
        if (IsMaxReached())
        {
            _isEditing = false;
        }

        RebuildItems();
        TagAdded?.Invoke(finalTag);
        TagsChanged?.Invoke(_tags);
        return true;
    }

    /// <summary>
    /// Removes the tag at <paramref name="index"/> when enabled.
    /// </summary>
    /// <param name="index">
    /// Zero-based tag index.
    /// </param>
    /// <returns>
    /// <c>true</c> if a tag was removed; otherwise <c>false</c>.
    /// </returns>
    public bool RemoveTagAt(int index)
    {
        if (!IsEnabled || index < 0 || index >= _tags.Count)
        {
            return false;
        }

        string removed = _tags[index];
        _tags.RemoveAt(index);
        RebuildItems();
        TagRemoved?.Invoke(removed, index);
        TagsChanged?.Invoke(_tags);
        return true;
    }

    /// <summary>
    /// Removes the first occurrence of <paramref name="tag"/> when enabled.
    /// </summary>
    /// <param name="tag">
    /// Tag label to remove.
    /// </param>
    /// <returns>
    /// <c>true</c> if a matching tag was removed; otherwise <c>false</c>.
    /// </returns>
    public bool RemoveTag(string tag)
    {
        int idx = _tags.FindIndex(t => string.Equals(t, tag, StringComparison.Ordinal));
        return idx >= 0 && RemoveTagAt(idx);
    }

    /// <summary>
    /// Reconstructs all rendered tag chips and either the inline editor or the trailing add trigger button.
    /// </summary>
    private void RebuildItems()
    {
        _wrapPanel.Clear();
        bool enabled = IsEnabled;

        // Phase 1: Render each existing tag chip (or custom RenderTag element).
        for (int i = 0; i < _tags.Count; i++)
        {
            int index = i;
            string tagText = _tags[i];
            if (_renderTag is not null)
            {
                NaiveDynamicTagRenderContext ctx = new(
                    tagText,
                    index,
                    _isClosable && enabled,
                    !enabled,
                    () => RemoveTagAt(index)
                );
                _wrapPanel.Add(_renderTag(ctx));
                continue;
            }

            NaiveTag tag = new NaiveTag(tagText, _tagType)
                .SetSize(_tagSize)
                .Round(_isRound)
                .Closable(_isClosable)
                .Bordered(_isBordered)
                .Strong(_isStrong)
                .Disabled(!enabled);

            if (_tagColor.HasValue)
            {
                tag.SetColor(_tagColor.Value);
            }

            tag.Closed += () => RemoveTagAt(index);
            _wrapPanel.Add(tag);
        }

        // Phase 2: Render active inline editor or trailing dashed "+" trigger.
        if (_isEditing && enabled && !IsMaxReached())
        {
            Element editor = BuildInlineEditor(out TextBox? defaultInput);
            _wrapPanel.Add(editor);
            // Perform layout before focusing so editors that open anchored popups on focus (e.g. NaiveAutoComplete)
            // resolve non-zero trigger bounds on the very first frame.
            NaiveOverlayAnchorHelper.FindWindow(this)?.PerformLayout();
            if (defaultInput is not null)
            {
                defaultInput.Focus();
            }
            else if (editor is NaiveAutoComplete autoComplete)
            {
                autoComplete.FocusInput();
            }
        }
        else
        {
            bool triggerDisabled = !enabled || IsMaxReached();
            Element trigger = BuildTriggerElement(triggerDisabled);
            _wrapPanel.Add(trigger);
        }
    }

    /// <summary>
    /// Builds either the custom <see cref="RenderTrigger"/> element or NaiveUI's default dashed <c>+</c> button
    /// aligned to the exact height of hosted <see cref="NaiveTag"/> chips.
    /// </summary>
    /// <param name="disabled">
    /// Whether the trigger should be disabled.
    /// </param>
    /// <returns>
    /// Trigger element.
    /// </returns>
    private Element BuildTriggerElement(bool disabled)
    {
        if (_renderTrigger is not null)
        {
            return _renderTrigger(new NaiveDynamicTagTriggerContext(disabled, ActivateInput));
        }

        NaiveSize controlSize = MapTagSizeToControlSize(_tagSize);
        NaiveButton addBtn = new NaiveButton()
            .SetIcon(NaiveIconKind.Plus)
            .Dashed()
            .Size(controlSize)
            .Round(_isRound);
        addBtn.IsEnabled = !disabled;

        if (_status is NaiveStatus.Error or NaiveStatus.Warning)
        {
            addBtn.Type(
                _status == NaiveStatus.Error ? NaiveButtonType.Error : NaiveButtonType.Warning
            );
        }

        addBtn.Click += ActivateInput;
        return addBtn;
    }

    /// <summary>
    /// Builds either the custom <see cref="RenderInput"/> editor or NaiveUI's compact inline <see cref="TextBox"/>
    /// supporting Enter/blur commit and Escape cancel.
    /// </summary>
    /// <param name="defaultInput">
    /// Receives the created <see cref="TextBox"/> when using the default inline editor so it can be focused immediately.
    /// </param>
    /// <returns>
    /// Inline editor element.
    /// </returns>
    private Element BuildInlineEditor(out TextBox? defaultInput)
    {
        if (_renderInput is not null)
        {
            defaultInput = null;
            return _renderInput(new NaiveDynamicTagInputContext(SubmitFromInline, DeactivateInput));
        }

        NaiveSize controlSize = MapTagSizeToControlSize(_tagSize);
        TextBox input = new TextBox
        {
            Placeholder = _inputPlaceholder,
            Width = _inputWidth,
            VerticalAlignment = VerticalAlignment.Center,
        }
            .NaiveSize(controlSize)
            .NaiveStatus(_status);

        if (_isRound)
        {
            input.NaiveRound(controlSize);
        }

        input.KeyDown += e =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                SubmitFromInline(input.Text ?? string.Empty);
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                CancelFromInline();
            }
        };

        input.LostFocus += () =>
        {
            if (!_isSubmitting && _isEditing)
            {
                SubmitFromInline(input.Text ?? string.Empty);
            }
        };

        defaultInput = input;
        return input;
    }

    /// <summary>
    /// Commits text entered in the inline editor and exits edit mode safely without double submission.
    /// </summary>
    /// <param name="rawText">
    /// Raw text from the inline editor.
    /// </param>
    private void SubmitFromInline(string rawText)
    {
        if (_isSubmitting)
        {
            return;
        }

        _isSubmitting = true;
        try
        {
            _isEditing = false;
            if (!AddTag(rawText))
            {
                RebuildItems();
            }
        }
        finally
        {
            _isSubmitting = false;
        }
    }

    /// <summary>
    /// Cancels inline editing via Escape without triggering <see cref="UIElement.LostFocus"/> submission.
    /// </summary>
    private void CancelFromInline()
    {
        if (_isSubmitting)
        {
            return;
        }

        _isSubmitting = true;
        try
        {
            _isEditing = false;
            RebuildItems();
        }
        finally
        {
            _isSubmitting = false;
        }
    }

    /// <summary>
    /// Checks whether the active tag count has reached <see cref="Max"/>.
    /// </summary>
    /// <returns>
    /// <c>true</c> if <see cref="Max"/> is set and <c>_tags.Count &gt;= Max</c>.
    /// </returns>
    private bool IsMaxReached() => _max.HasValue && _tags.Count >= _max.Value;

    /// <summary>
    /// Maps <see cref="NaiveTag"/> height tiers (<c>22 / 28 / 34px</c>) to matching <see cref="NaiveButton"/> /
    /// <see cref="TextBox"/> size tiers (<c>Tiny / Small / Medium</c>).
    /// </summary>
    /// <param name="tagSize">
    /// Tag size tier.
    /// </param>
    /// <returns>
    /// Matching button/input size tier.
    /// </returns>
    private static NaiveSize MapTagSizeToControlSize(NaiveSize tagSize) =>
        tagSize switch
        {
            NaiveSize.Tiny or NaiveSize.Small => NaiveSize.Tiny,
            NaiveSize.Large => NaiveSize.Medium,
            _ => NaiveSize.Small,
        };
}
