using System.Text.RegularExpressions;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Represents a contiguous text segment produced by <see cref="NaiveHighlight.BuildSegments"/>.
/// </summary>
/// <param name="Text">
/// Substring text of this segment.
/// </param>
/// <param name="IsHighlighted">
/// <c>true</c> if this segment matched one of the configured patterns; otherwise <c>false</c>.
/// </param>
public readonly record struct NaiveHighlightSegment(string Text, bool IsHighlighted);

/// <summary>
/// NaiveUI keyword highlight text component matching <c>n-highlight</c>, rendering multi-line wrapped prose
/// with rounded tinted highlight badges behind every matched substring pattern.
/// </summary>
/// <remarks>
/// Supports multiple patterns, case sensitivity, literal auto-escaping or regular expression matching,
/// custom highlight background/foreground/weight/radius, and stateless <see cref="ITextEngine"/> rendering.
/// </remarks>
public class NaiveHighlight : Control
{
    /// <summary>
    /// Backing field for <see cref="Text"/>.
    /// </summary>
    private string _text = string.Empty;

    /// <summary>
    /// Backing field for <see cref="Patterns"/>.
    /// </summary>
    private string[] _patterns = [];

    /// <summary>
    /// Backing field for <see cref="CaseSensitive"/>.
    /// </summary>
    private bool _caseSensitive;

    /// <summary>
    /// Backing field for <see cref="AutoEscape"/>.
    /// </summary>
    private bool _autoEscape = true;

    /// <summary>
    /// Backing field for <see cref="HighlightBackground"/>.
    /// </summary>
    private Color? _highlightBackground;

    /// <summary>
    /// Backing field for <see cref="HighlightForeground"/>.
    /// </summary>
    private Color? _highlightForeground;

    /// <summary>
    /// Backing field for <see cref="HighlightFontWeight"/>.
    /// </summary>
    private FontWeight? _highlightFontWeight;

    /// <summary>
    /// Backing field for <see cref="HighlightCornerRadius"/>.
    /// </summary>
    private double _highlightCornerRadius = 2.0;

    /// <summary>
    /// Backing field for <see cref="HighlightPaddingX"/>.
    /// </summary>
    private double _highlightPaddingX = 3.0;

    /// <summary>
    /// Backing field for <see cref="TextFontSize"/>.
    /// </summary>
    private double _textFontSize = 14.0;

    /// <summary>
    /// Backing field for <see cref="LineHeight"/>.
    /// </summary>
    private double? _lineHeight;

    /// <summary>
    /// Match timeout protecting unescaped user-supplied regular expressions from catastrophic backtracking.
    /// </summary>
    private static readonly TimeSpan RegexMatchTimeout = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Cached parsed highlight segments invalidated when text or pattern settings change.
    /// </summary>
    private List<NaiveHighlightSegment>? _cachedSegments;

    /// <summary>
    /// Cached positioned inline layout tokens reused across measure and paint passes when width and DPI are unchanged.
    /// </summary>
    private List<LayoutToken>? _cachedLayoutTokens;

    /// <summary>
    /// Maximum wrapping width used to compute <see cref="_cachedLayoutTokens"/>, or <see cref="double.NaN"/> when invalid.
    /// </summary>
    private double _cachedLayoutWidth = double.NaN;

    /// <summary>
    /// Widest laid-out line width corresponding to <see cref="_cachedLayoutTokens"/>.
    /// </summary>
    private double _cachedMaxLineWidth;

    /// <summary>
    /// Total laid-out line count corresponding to <see cref="_cachedLayoutTokens"/>.
    /// </summary>
    private int _cachedLineCount;

    /// <summary>
    /// DPI at which <see cref="_cachedLayoutTokens"/> was measured.
    /// </summary>
    private uint _cachedLayoutDpi;

    /// <summary>
    /// Font family name used when <see cref="_cachedLayoutTokens"/> was measured.
    /// </summary>
    private string? _cachedLayoutFontFamily;

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveHighlight"/> class.
    /// </summary>
    public NaiveHighlight()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NaiveHighlight"/> class with text and highlight patterns.
    /// </summary>
    /// <param name="text">
    /// Source text to display.
    /// </param>
    /// <param name="patterns">
    /// Highlight keywords or patterns.
    /// </param>
    public NaiveHighlight(string text, params string[] patterns)
        : this()
    {
        _text = text ?? string.Empty;
        _patterns = patterns ?? [];
    }

    /// <summary>
    /// Gets or sets the source text to render and search (mirrors <c>text</c>).
    /// </summary>
    public string Text
    {
        get => _text;
        set
        {
            string normalized = value ?? string.Empty;
            if (!string.Equals(_text, normalized, StringComparison.Ordinal))
            {
                _text = normalized;
                InvalidateSegments();
            }
        }
    }

    /// <summary>
    /// Gets or sets the list of patterns highlighted within <see cref="Text"/> (mirrors <c>patterns</c>).
    /// </summary>
    public IReadOnlyList<string> Patterns
    {
        get => _patterns;
        set
        {
            _patterns = value is null ? [] : [.. value];
            InvalidateSegments();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether pattern matching is case-sensitive (mirrors <c>case-sensitive</c>).
    /// </summary>
    public bool CaseSensitive
    {
        get => _caseSensitive;
        set
        {
            if (_caseSensitive != value)
            {
                _caseSensitive = value;
                InvalidateSegments();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether regex metacharacters in <see cref="Patterns"/> are automatically escaped (mirrors <c>auto-escape</c>).
    /// </summary>
    public bool AutoEscape
    {
        get => _autoEscape;
        set
        {
            if (_autoEscape != value)
            {
                _autoEscape = value;
                InvalidateSegments();
            }
        }
    }

    /// <summary>
    /// Gets or sets the custom highlight pill background color, or <c>null</c> for NaiveUI's default warm/primary highlight fill.
    /// </summary>
    public Color? HighlightBackground
    {
        get => _highlightBackground;
        set
        {
            if (_highlightBackground != value)
            {
                _highlightBackground = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the custom foreground text color for highlighted segments, or <c>null</c> for high-contrast default ink.
    /// </summary>
    public Color? HighlightForeground
    {
        get => _highlightForeground;
        set
        {
            if (_highlightForeground != value)
            {
                _highlightForeground = value;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an optional font weight override applied to highlighted segments.
    /// </summary>
    public FontWeight? HighlightFontWeight
    {
        get => _highlightFontWeight;
        set
        {
            if (_highlightFontWeight != value)
            {
                _highlightFontWeight = value;
                InvalidateLayoutCache();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the rounded pill corner radius for highlighted segments in DIPs.
    /// </summary>
    public double HighlightCornerRadius
    {
        get => _highlightCornerRadius;
        set
        {
            double clamped = Math.Max(0.0, value);
            if (Math.Abs(_highlightCornerRadius - clamped) > 0.001)
            {
                _highlightCornerRadius = clamped;
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the horizontal inner padding applied around each highlighted pill in DIPs.
    /// </summary>
    public double HighlightPaddingX
    {
        get => _highlightPaddingX;
        set
        {
            double clamped = Math.Max(0.0, value);
            if (Math.Abs(_highlightPaddingX - clamped) > 0.001)
            {
                _highlightPaddingX = clamped;
                InvalidateLayoutCache();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets the base text font size in DIPs.
    /// </summary>
    public double TextFontSize
    {
        get => _textFontSize;
        set
        {
            double normalized = Math.Max(8.0, value);
            if (Math.Abs(_textFontSize - normalized) > 0.001)
            {
                _textFontSize = normalized;
                InvalidateLayoutCache();
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Gets or sets an explicit line height in DIPs, or <c>null</c> for automatic scaling from <see cref="TextFontSize"/>.
    /// </summary>
    public double? LineHeight
    {
        get => _lineHeight;
        set
        {
            if (_lineHeight != value)
            {
                _lineHeight = value;
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
    }

    /// <summary>
    /// Configures <see cref="Patterns"/> fluently.
    /// </summary>
    /// <param name="patterns">
    /// Substrings or regex patterns to highlight.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHighlight"/> instance.
    /// </returns>
    public NaiveHighlight SetPatterns(params string[] patterns)
    {
        Patterns = patterns;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CaseSensitive"/> fluently.
    /// </summary>
    /// <param name="caseSensitive">
    /// Whether matching is case-sensitive.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHighlight"/> instance.
    /// </returns>
    public NaiveHighlight SetCaseSensitive(bool caseSensitive = true)
    {
        CaseSensitive = caseSensitive;
        return this;
    }

    /// <summary>
    /// Configures <see cref="AutoEscape"/> fluently.
    /// </summary>
    /// <param name="autoEscape">
    /// <c>true</c> for literal matching; <c>false</c> to treat patterns as regular expressions.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHighlight"/> instance.
    /// </returns>
    public NaiveHighlight SetAutoEscape(bool autoEscape)
    {
        AutoEscape = autoEscape;
        return this;
    }

    /// <summary>
    /// Configures highlight pill visual style fluently.
    /// </summary>
    /// <param name="background">
    /// Highlight background color.
    /// </param>
    /// <param name="foreground">
    /// Highlight foreground text color.
    /// </param>
    /// <param name="cornerRadius">
    /// Pill corner radius in DIPs.
    /// </param>
    /// <param name="fontWeight">
    /// Optional font weight override.
    /// </param>
    /// <returns>
    /// The current <see cref="NaiveHighlight"/> instance.
    /// </returns>
    public NaiveHighlight SetHighlightStyle(
        Color? background = null,
        Color? foreground = null,
        double? cornerRadius = null,
        FontWeight? fontWeight = null
    )
    {
        HighlightBackground = background;
        HighlightForeground = foreground;
        if (cornerRadius.HasValue)
        {
            HighlightCornerRadius = cornerRadius.Value;
        }

        HighlightFontWeight = fontWeight;
        return this;
    }

    /// <summary>
    /// Splits <paramref name="text"/> into ordered highlighted and non-highlighted segments, merging overlapping matches cleanly.
    /// </summary>
    /// <param name="text">
    /// Source text.
    /// </param>
    /// <param name="patterns">
    /// Match patterns.
    /// </param>
    /// <param name="caseSensitive">
    /// Whether matching is case-sensitive.
    /// </param>
    /// <param name="autoEscape">
    /// Whether regex metacharacters are escaped.
    /// </param>
    /// <returns>
    /// Ordered list of contiguous <see cref="NaiveHighlightSegment"/> spans covering <paramref name="text"/>.
    /// </returns>
    public static List<NaiveHighlightSegment> BuildSegments(
        string text,
        IReadOnlyList<string> patterns,
        bool caseSensitive = false,
        bool autoEscape = true
    )
    {
        List<NaiveHighlightSegment> result = [];
        if (string.IsNullOrEmpty(text))
        {
            return result;
        }

        List<(int Start, int End)> intervals = [];
        StringComparison comparison = caseSensitive
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        for (int i = 0; i < patterns.Count; i++)
        {
            string pattern = patterns[i];
            if (string.IsNullOrEmpty(pattern))
            {
                continue;
            }

            if (autoEscape)
            {
                int pos = 0;
                while (pos < text.Length)
                {
                    int idx = text.IndexOf(pattern, pos, comparison);
                    if (idx < 0)
                    {
                        break;
                    }

                    intervals.Add((idx, idx + pattern.Length));
                    pos = idx + pattern.Length;
                }
            }
            else
            {
                try
                {
                    RegexOptions options = caseSensitive
                        ? RegexOptions.CultureInvariant
                        : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
                    foreach (
                        Match match in Regex.Matches(text, pattern, options, RegexMatchTimeout)
                    )
                    {
                        if (match.Success && match.Length > 0)
                        {
                            intervals.Add((match.Index, match.Index + match.Length));
                        }
                    }
                }
                catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
                {
                    // Ignore malformed or pathologically backtracking user-supplied regex patterns gracefully.
                }
            }
        }

        if (intervals.Count == 0)
        {
            result.Add(new NaiveHighlightSegment(text, false));
            return result;
        }

        intervals.Sort(
            (a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End)
        );

        // Merge overlapping or directly adjacent match intervals.
        List<(int Start, int End)> merged = [];
        (int curStart, int curEnd) = intervals[0];
        for (int i = 1; i < intervals.Count; i++)
        {
            (int nextStart, int nextEnd) = intervals[i];
            if (nextStart <= curEnd)
            {
                curEnd = Math.Max(curEnd, nextEnd);
            }
            else
            {
                merged.Add((curStart, curEnd));
                curStart = nextStart;
                curEnd = nextEnd;
            }
        }

        merged.Add((curStart, curEnd));

        int cursor = 0;
        foreach ((int start, int end) in merged)
        {
            if (start > cursor)
            {
                result.Add(new NaiveHighlightSegment(text[cursor..start], false));
            }

            result.Add(new NaiveHighlightSegment(text[start..end], true));
            cursor = end;
        }

        if (cursor < text.Length)
        {
            result.Add(new NaiveHighlightSegment(text[cursor..], false));
        }

        return result;
    }

    /// <summary>
    /// Measures wrapped multi-line segment bounds with a headless fallback when no graphics backend is registered.
    /// </summary>
    /// <param name="availableSize">
    /// Available layout space.
    /// </param>
    /// <returns>
    /// Desired control size in DIPs.
    /// </returns>
    protected override Size MeasureContent(Size availableSize)
    {
        if (string.IsNullOrEmpty(_text))
        {
            return new Size(0.0, ResolveLineHeight());
        }

        double maxWidth = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(20.0, availableSize.Width);
        double lineH = ResolveLineHeight();

        List<LayoutToken> tokens = LayoutTokens(maxWidth, out double maxUsedW, out int lineCount);
        _ = tokens;
        double desiredW = double.IsInfinity(maxWidth) ? maxUsedW : Math.Min(maxWidth, maxUsedW);
        return new Size(Math.Ceiling(desiredW), Math.Ceiling(lineCount * lineH));
    }

    /// <summary>
    /// Renders wrapped text segments with rounded highlight pills behind every matched run.
    /// </summary>
    /// <param name="context">
    /// Target graphics context.
    /// </param>
    protected override void OnRender(IGraphicsContext context)
    {
        if (string.IsNullOrEmpty(_text) || Bounds.Width <= 0.0 || Bounds.Height <= 0.0)
        {
            return;
        }

        NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
        Color normalFg = palette.Text2;
        Color hiBg = _highlightBackground
            ?? (palette.IsDark ? palette.Primary.WithAlpha(64) : palette.Primary.WithAlpha(44));
        Color hiFg = _highlightForeground ?? palette.Text1;
        double lineH = ResolveLineHeight();
        double padX = _highlightPaddingX;

        List<LayoutToken> tokens = LayoutTokens(Bounds.Width, out _, out _);
        IGraphicsFactory factory = GetGraphicsFactory();
        uint dpi = GetDpi();
        TextRunStyle textRunStyle = GetTextRunStyle();

        int firstVisibleLine = 0;
        int lastVisibleLine = int.MaxValue;
        Rect? clipOpt = context.GetClipBoundsLocal();
        if (clipOpt is { Width: > 0.0, Height: > 0.0 } clip && lineH > 0.0)
        {
            firstVisibleLine = Math.Max(0, (int)Math.Floor((clip.Y - Bounds.Y) / lineH));
            lastVisibleLine = (int)Math.Floor((clip.Bottom - Bounds.Y) / lineH);
        }

        for (int i = 0; i < tokens.Count; i++)
        {
            LayoutToken tok = tokens[i];
            if (tok.LineIndex < firstVisibleLine)
            {
                continue;
            }

            if (tok.LineIndex > lastVisibleLine)
            {
                break;
            }

            double x = Bounds.X + tok.X;
            double y = Bounds.Y + tok.LineIndex * lineH;

            if (tok.IsHighlighted)
            {
                Rect pill = new(x, y + 1.0, tok.Width, Math.Max(0.0, lineH - 2.0));
                context.FillRoundedRectangle(
                    pill,
                    _highlightCornerRadius,
                    _highlightCornerRadius,
                    hiBg
                );
            }

            Rect textRect = new(
                x + (tok.IsHighlighted ? padX : 0.0),
                y,
                Math.Max(0.0, tok.Width - (tok.IsHighlighted ? padX * 2.0 : 0.0)),
                lineH
            );
            NaiveTextDrawing.Draw(
                context,
                factory,
                dpi,
                in textRunStyle,
                tok.Text,
                textRect,
                tok.IsHighlighted ? hiFg : normalFg,
                fontSize: _textFontSize,
                fontWeight: tok.IsHighlighted
                    ? (_highlightFontWeight ?? FontWeight.Medium)
                    : FontWeight.Normal,
                horizontalAlignment: TextAlignment.Left,
                verticalAlignment: TextAlignment.Center,
                wrapping: TextWrapping.NoWrap,
                trimming: TextTrimming.None,
                owner: this,
                transient: true
            );
        }
    }

    /// <summary>
    /// Invalidates cached highlight segments and positioned layout tokens, then triggers re-layout and repaint.
    /// </summary>
    private void InvalidateSegments()
    {
        _cachedSegments = null;
        InvalidateLayoutCache();
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Clears cached positioned inline layout tokens so the next measure or render recomputes line breaks.
    /// </summary>
    private void InvalidateLayoutCache()
    {
        _cachedLayoutTokens = null;
        _cachedLayoutWidth = double.NaN;
    }

    /// <summary>
    /// Resolves effective line height in DIPs.
    /// </summary>
    /// <returns>
    /// Line height in DIPs.
    /// </returns>
    private double ResolveLineHeight() =>
        _lineHeight ?? Math.Max(_textFontSize + 6.0, Math.Ceiling(_textFontSize * 1.55));

    /// <summary>
    /// Returns cached highlight segments for the current <see cref="Text"/> and <see cref="Patterns"/>.
    /// </summary>
    /// <returns>
    /// Cached list of segments.
    /// </returns>
    private List<NaiveHighlightSegment> GetSegments() =>
        _cachedSegments ??= BuildSegments(_text, _patterns, _caseSensitive, _autoEscape);

    /// <summary>
    /// Wraps highlight segments into positioned inline runs respecting newlines and <paramref name="maxWidth"/>.
    /// </summary>
    /// <param name="maxWidth">
    /// Maximum line width in DIPs.
    /// </param>
    /// <param name="maxLineWidth">
    /// Outputs the widest laid-out line width.
    /// </param>
    /// <param name="lineCount">
    /// Outputs total laid-out line count.
    /// </param>
    /// <returns>
    /// Positioned inline tokens ready for painting.
    /// </returns>
    private List<LayoutToken> LayoutTokens(
        double maxWidth,
        out double maxLineWidth,
        out int lineCount
    )
    {
        // Resolve the graphics backend once per layout pass so headless measurements do not throw per token.
        IGraphicsFactory? factory = null;
        uint dpi = 96;
        TextRunStyle textRunStyle = default;
        try
        {
            factory = GetGraphicsFactory();
            dpi = GetDpi();
            textRunStyle = GetTextRunStyle();
        }
        catch (InvalidOperationException)
        {
            factory = null;
        }

        string currentFontFamily = textRunStyle.FontFamily ?? FontFamily;
        bool widthMatches = double.IsPositiveInfinity(maxWidth)
            ? double.IsPositiveInfinity(_cachedLayoutWidth)
            : Math.Abs(_cachedLayoutWidth - maxWidth) <= 0.01;
        if (
            _cachedLayoutTokens is not null
            && widthMatches
            && _cachedLayoutDpi == dpi
            && string.Equals(_cachedLayoutFontFamily, currentFontFamily, StringComparison.Ordinal)
        )
        {
            maxLineWidth = _cachedMaxLineWidth;
            lineCount = _cachedLineCount;
            return _cachedLayoutTokens;
        }

        List<LayoutToken> placed = [];
        List<NaiveHighlightSegment> segments = GetSegments();

        double curX = 0.0;
        int curLine = 0;
        double widest = 0.0;

        foreach (NaiveHighlightSegment seg in segments)
        {
            string normalized = seg.Text.Replace("\r\n", "\n", StringComparison.Ordinal);
            string[] hardLines = normalized.Split('\n');

            for (int h = 0; h < hardLines.Length; h++)
            {
                if (h > 0)
                {
                    widest = Math.Max(widest, curX);
                    curX = 0.0;
                    curLine++;
                }

                string part = hardLines[h];
                if (part.Length == 0)
                {
                    continue;
                }

                // Tokenize non-highlighted spans at word/CJK boundaries for clean wrapping; keep highlighted matches intact when possible.
                IEnumerable<string> pieces = seg.IsHighlighted ? [part] : TokenizeWrappable(part);
                foreach (string piece in pieces)
                {
                    FontWeight weight = seg.IsHighlighted
                        ? (_highlightFontWeight ?? FontWeight.Medium)
                        : FontWeight.Normal;
                    double textW = MeasureSpanWidth(factory, dpi, in textRunStyle, piece, weight);
                    double totalW = textW + (seg.IsHighlighted ? _highlightPaddingX * 2.0 : 0.0);

                    if (!double.IsInfinity(maxWidth) && curX > 0.0 && curX + totalW > maxWidth)
                    {
                        widest = Math.Max(widest, curX);
                        curX = 0.0;
                        curLine++;
                        // Trim leading spaces after an automatic wrap so lines align cleanly at the left edge.
                        if (!seg.IsHighlighted && piece.TrimStart().Length != piece.Length)
                        {
                            string trimmed = piece.TrimStart();
                            if (trimmed.Length == 0)
                            {
                                continue;
                            }

                            textW = MeasureSpanWidth(
                                factory,
                                dpi,
                                in textRunStyle,
                                trimmed,
                                weight
                            );
                            totalW = textW;
                            placed.Add(new LayoutToken(trimmed, false, curX, curLine, totalW));
                            curX += totalW;
                            continue;
                        }
                    }

                    placed.Add(new LayoutToken(piece, seg.IsHighlighted, curX, curLine, totalW));
                    curX += totalW;
                }
            }
        }

        widest = Math.Max(widest, curX);
        maxLineWidth = widest;
        lineCount = curLine + 1;
        _cachedLayoutTokens = placed;
        _cachedLayoutWidth = maxWidth;
        _cachedMaxLineWidth = widest;
        _cachedLineCount = lineCount;
        _cachedLayoutDpi = dpi;
        _cachedLayoutFontFamily = currentFontFamily;
        return placed;
    }

    /// <summary>
    /// Splits a non-highlighted string into wrappable word/whitespace/CJK chunks.
    /// </summary>
    /// <param name="text">
    /// Input substring.
    /// </param>
    /// <returns>
    /// Sequence of wrappable chunks.
    /// </returns>
    private static IEnumerable<string> TokenizeWrappable(string text)
    {
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == ' ' || ch == '\t')
            {
                if (i > start)
                {
                    yield return text[start..i];
                }

                yield return text[i..(i + 1)];
                start = i + 1;
            }
            else if (ch >= '\u4E00' && ch <= '\u9FFF')
            {
                if (i > start)
                {
                    yield return text[start..i];
                }

                yield return text[i..(i + 1)];
                start = i + 1;
            }
        }

        if (start < text.Length)
        {
            yield return text[start..];
        }
    }

    /// <summary>
    /// Measures a single inline run width using hoisted graphics context state, falling back linearly in headless mode.
    /// </summary>
    /// <param name="factory">
    /// Graphics factory, or <see langword="null"/> when no backend is active.
    /// </param>
    /// <param name="dpi">
    /// Active monitor DPI.
    /// </param>
    /// <param name="textRunStyle">
    /// Hoisted base text run style.
    /// </param>
    /// <param name="text">
    /// Run text.
    /// </param>
    /// <param name="weight">
    /// Font weight.
    /// </param>
    /// <returns>
    /// Width in DIPs.
    /// </returns>
    private double MeasureSpanWidth(
        IGraphicsFactory? factory,
        uint dpi,
        in TextRunStyle textRunStyle,
        string text,
        FontWeight weight
    )
    {
        if (factory is null)
        {
            return text.Length * _textFontSize * 0.62;
        }

        Size s = NaiveTextDrawing.Measure(
            factory,
            dpi,
            in textRunStyle,
            text,
            double.PositiveInfinity,
            fontSize: _textFontSize,
            fontWeight: weight,
            wrapping: TextWrapping.NoWrap,
            transient: true
        );
        return s.Width;
    }

    /// <summary>
    /// Positioned inline layout run computed by <see cref="LayoutTokens"/>.
    /// </summary>
    /// <param name="Text">
    /// Run text.
    /// </param>
    /// <param name="IsHighlighted">
    /// Whether this run renders with a highlight badge.
    /// </param>
    /// <param name="X">
    /// Local X coordinate in DIPs.
    /// </param>
    /// <param name="LineIndex">
    /// Zero-based wrapped line index.
    /// </param>
    /// <param name="Width">
    /// Total rendered width including highlight padding in DIPs.
    /// </param>
    private readonly record struct LayoutToken(
        string Text,
        bool IsHighlighted,
        double X,
        int LineIndex,
        double Width
    );
}
