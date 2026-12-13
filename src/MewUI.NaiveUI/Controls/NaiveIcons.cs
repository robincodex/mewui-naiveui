using System.Collections.Concurrent;
using System.Numerics;
using Aprillz.MewUI;
using Aprillz.MewUI.Rendering;

namespace MewUI.NaiveUI.Controls;

/// <summary>
/// Identifies built-in NaiveUI vector icons extracted and normalized from the NaiveUI design library.
/// </summary>
public enum NaiveIconKind
{
    /// <summary>
    /// No icon rendered.
    /// </summary>
    None,

    /// <summary>
    /// Filled informational circle icon.
    /// </summary>
    Info,

    /// <summary>
    /// Filled success checkmark circle icon.
    /// </summary>
    Success,

    /// <summary>
    /// Filled warning exclamation triangle/circle icon.
    /// </summary>
    Warning,

    /// <summary>
    /// Filled error cross circle icon.
    /// </summary>
    Error,

    /// <summary>
    /// Stroked close (X) icon used in tags, alerts, modals, and cards.
    /// </summary>
    Close,

    /// <summary>
    /// Stroked checkmark icon used in checkboxes, selects, and progress indicators.
    /// </summary>
    Check,

    /// <summary>
    /// Downward chevron arrow icon.
    /// </summary>
    ChevronDown,

    /// <summary>
    /// Upward chevron arrow icon.
    /// </summary>
    ChevronUp,

    /// <summary>
    /// Leftward chevron arrow icon.
    /// </summary>
    ChevronLeft,

    /// <summary>
    /// Rightward chevron arrow icon.
    /// </summary>
    ChevronRight,

    /// <summary>
    /// Plus (add) icon.
    /// </summary>
    Plus,

    /// <summary>
    /// Minus (subtract) icon.
    /// </summary>
    Minus,

    /// <summary>
    /// Magnifying glass search icon.
    /// </summary>
    Search,

    /// <summary>
    /// Person/user silhouette icon for default avatars.
    /// </summary>
    User,

    /// <summary>
    /// Sun icon representing Light mode.
    /// </summary>
    Sun,

    /// <summary>
    /// Crescent moon icon representing Dark mode.
    /// </summary>
    Moon,

    /// <summary>
    /// Open arc spinner icon representing loading state.
    /// </summary>
    Loading,

    /// <summary>
    /// Five-pointed star icon used by <c>NaiveRate</c>.
    /// </summary>
    Star,

    /// <summary>
    /// Upward arrow icon used by <c>NaiveBackTop</c> and <c>NaiveDynamicInput</c>.
    /// </summary>
    ArrowUp,

    /// <summary>
    /// Downward arrow icon used by <c>NaiveDynamicInput</c> sort buttons.
    /// </summary>
    ArrowDown,

    /// <summary>
    /// Leftward back arrow icon used by <c>NaivePageHeader</c>.
    /// </summary>
    ArrowLeft,

    /// <summary>
    /// Rightward arrow icon used in date/time range separators and directional indicators.
    /// </summary>
    ArrowRight,

    /// <summary>
    /// Calendar icon used by <c>NaiveDatePicker</c>.
    /// </summary>
    Calendar,

    /// <summary>
    /// Clock icon used by <c>NaiveTimePicker</c>.
    /// </summary>
    Clock,

    /// <summary>
    /// Cloud/tray upload icon used by <c>NaiveUpload</c>.
    /// </summary>
    Upload,

    /// <summary>
    /// Document file icon used in upload lists.
    /// </summary>
    File,

    /// <summary>
    /// Open eye icon used by <c>NaiveInput</c> password visibility toggle.
    /// </summary>
    Eye,

    /// <summary>
    /// Slashed eye icon used by <c>NaiveInput</c> when password characters are masked.
    /// </summary>
    EyeOff,
}

/// <summary>
/// Describes a normalized vector icon geometry and its stroke/fill rendering mode.
/// </summary>
/// <param name="PathData">
/// SVG path data string defined on a <paramref name="ViewBoxSize"/> square coordinate grid.
/// </param>
/// <param name="IsFilled">
/// <c>true</c> to fill the path; <c>false</c> to stroke the path.
/// </param>
/// <param name="ViewBoxSize">
/// Square view-box side length used to scale the geometry uniformly.
/// </param>
/// <param name="DefaultStrokeWidth">
/// Stroke thickness in view-box units when <paramref name="IsFilled"/> is <c>false</c>.
/// </param>
public readonly record struct NaiveIconDefinition(
    string PathData,
    bool IsFilled = true,
    double ViewBoxSize = 24.0,
    double DefaultStrokeWidth = 2.0
);

/// <summary>
/// Registry and renderer for built-in and custom NaiveUI SVG path vector icons.
/// </summary>
/// <remarks>
/// All geometries are pure C# SVG path strings parsed via <see cref="PathGeometry.Parse(ReadOnlySpan{char})"/>
/// with thread-safe caching so icons require zero external font/image assets and remain fully NativeAOT-compatible.
/// </remarks>
public static class NaiveIcons
{
    /// <summary>
    /// Thread-safe cache of parsed base <see cref="PathGeometry"/> instances keyed by raw SVG path data.
    /// </summary>
    private static readonly ConcurrentDictionary<string, PathGeometry> GeometryCache = new(
        StringComparer.Ordinal
    );

    /// <summary>
    /// Resolves the vector geometry definition for a built-in <see cref="NaiveIconKind"/>.
    /// </summary>
    /// <param name="kind">
    /// The icon identifier.
    /// </param>
    /// <returns>
    /// The matching <see cref="NaiveIconDefinition"/>, or an empty definition for <see cref="NaiveIconKind.None"/>.
    /// </returns>
    public static NaiveIconDefinition GetDefinition(NaiveIconKind kind) =>
        kind switch
        {
            NaiveIconKind.Info => new NaiveIconDefinition(
                "M 12 2 C 6.48 2 2 6.48 2 12 C 2 17.52 6.48 22 12 22 C 17.52 22 22 17.52 22 12 C 22 6.48 17.52 2 12 2 Z M 13 17 L 11 17 L 11 11 L 13 11 Z M 13 9 L 11 9 L 11 7 L 13 7 Z",
                IsFilled: true
            ),
            NaiveIconKind.Success => new NaiveIconDefinition(
                "M 12 2 C 6.48 2 2 6.48 2 12 C 2 17.52 6.48 22 12 22 C 17.52 22 22 17.52 22 12 C 22 6.48 17.52 2 12 2 Z M 10.2 16.4 L 6.4 12.6 L 7.8 11.2 L 10.2 13.6 L 16.2 7.6 L 17.6 9.0 Z",
                IsFilled: true
            ),
            NaiveIconKind.Warning => new NaiveIconDefinition(
                "M 12 2 C 6.48 2 2 6.48 2 12 C 2 17.52 6.48 22 12 22 C 17.52 22 22 17.52 22 12 C 22 6.48 17.52 2 12 2 Z M 13 17 L 11 17 L 11 15 L 13 15 Z M 13 13 L 11 13 L 11 7 L 13 7 Z",
                IsFilled: true
            ),
            NaiveIconKind.Error => new NaiveIconDefinition(
                "M 12 2 C 6.48 2 2 6.48 2 12 C 2 17.52 6.48 22 12 22 C 17.52 22 22 17.52 22 12 C 22 6.48 17.52 2 12 2 Z M 15.6 14.2 L 14.2 15.6 L 12 13.4 L 9.8 15.6 L 8.4 14.2 L 10.6 12 L 8.4 9.8 L 9.8 8.4 L 12 10.6 L 14.2 8.4 L 15.6 9.8 L 13.4 12 Z",
                IsFilled: true
            ),
            NaiveIconKind.Close => new NaiveIconDefinition(
                "M 6 6 L 18 18 M 18 6 L 6 18",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.Check => new NaiveIconDefinition(
                "M 4.5 12.5 L 9.5 17.5 L 19.5 7.5",
                IsFilled: false,
                DefaultStrokeWidth: 2.2
            ),
            NaiveIconKind.ChevronDown => new NaiveIconDefinition(
                "M 6 9 L 12 15 L 18 9",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.ChevronUp => new NaiveIconDefinition(
                "M 6 15 L 12 9 L 18 15",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.ChevronLeft => new NaiveIconDefinition(
                "M 15 6 L 9 12 L 15 18",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.ChevronRight => new NaiveIconDefinition(
                "M 9 6 L 15 12 L 9 18",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.Plus => new NaiveIconDefinition(
                "M 12 5 L 12 19 M 5 12 L 19 12",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.Minus => new NaiveIconDefinition(
                "M 5 12 L 19 12",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.Search => new NaiveIconDefinition(
                "M 11 4 C 7.13 4 4 7.13 4 11 C 4 14.87 7.13 18 11 18 C 14.87 18 18 14.87 18 11 C 18 7.13 14.87 4 11 4 Z M 16.2 16.2 L 20.5 20.5",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.User => new NaiveIconDefinition(
                "M 12 12 C 14.76 12 17 9.76 17 7 C 17 4.24 14.76 2 12 2 C 9.24 2 7 4.24 7 7 C 7 9.76 9.24 12 12 12 Z M 12 14 C 7.58 14 4 16.24 4 19 L 4 21 L 20 21 L 20 19 C 20 16.24 16.42 14 12 14 Z",
                IsFilled: true
            ),
            NaiveIconKind.Sun => new NaiveIconDefinition(
                "M 12 7 C 9.24 7 7 9.24 7 12 C 7 14.76 9.24 17 12 17 C 14.76 17 17 14.76 17 12 C 17 9.24 14.76 7 12 7 Z M 12 2 L 12 4.5 M 12 19.5 L 12 22 M 4.22 4.22 L 6 6 M 18 18 L 19.78 19.78 M 2 12 L 4.5 12 M 19.5 12 L 22 12 M 4.22 19.78 L 6 18 M 18 6 L 19.78 4.22",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            NaiveIconKind.Moon => new NaiveIconDefinition(
                "M 20.5 14.5 C 19.2 15.1 17.7 15.4 16.2 15.4 C 11.4 15.4 7.6 11.6 7.6 6.8 C 7.6 5.3 7.9 3.8 8.5 2.5 C 4.9 3.9 2.5 7.4 2.5 11.5 C 2.5 16.8 6.8 21.1 12.1 21.1 C 16.2 21.1 19.7 18.6 20.5 14.5 Z",
                IsFilled: true
            ),
            NaiveIconKind.Loading => new NaiveIconDefinition(
                "M 12 3 A 9 9 0 1 1 3 12",
                IsFilled: false,
                DefaultStrokeWidth: 2.2
            ),
            NaiveIconKind.Star => new NaiveIconDefinition(
                "M 12 2 L 15.09 8.26 L 22 9.27 L 17 14.14 L 18.18 21.02 L 12 17.77 L 5.82 21.02 L 7 14.14 L 2 9.27 L 8.91 8.26 Z",
                IsFilled: true
            ),
            NaiveIconKind.ArrowUp => new NaiveIconDefinition(
                "M 12 19 L 12 5 M 5 12 L 12 5 L 19 12",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.ArrowDown => new NaiveIconDefinition(
                "M 12 5 L 12 19 M 5 12 L 12 19 L 19 12",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.ArrowLeft => new NaiveIconDefinition(
                "M 19 12 L 5 12 M 12 5 L 5 12 L 12 19",
                IsFilled: false,
                DefaultStrokeWidth: 2.0
            ),
            NaiveIconKind.ArrowRight => new NaiveIconDefinition(
                "M 5 12 L 19 12 M 12 5 L 19 12 L 12 19",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            NaiveIconKind.Calendar => new NaiveIconDefinition(
                "M 5 5 L 19 5 C 20.1 5 21 5.9 21 7 L 21 19 C 21 20.1 20.1 21 19 21 L 5 21 C 3.9 21 3 20.1 3 19 L 3 7 C 3 5.9 3.9 5 5 5 Z M 3 10 L 21 10 M 8 3 L 8 6 M 16 3 L 16 6",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            NaiveIconKind.Clock => new NaiveIconDefinition(
                "M 12 3 C 7.03 3 3 7.03 3 12 C 3 16.97 7.03 21 12 21 C 16.97 21 21 16.97 21 12 C 21 7.03 16.97 3 12 3 Z M 12 7 L 12 12 L 15.5 14",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            NaiveIconKind.Upload => new NaiveIconDefinition(
                "M 12 16 L 12 4 M 7 9 L 12 4 L 17 9 M 4 17 L 4 19 C 4 20.1 4.9 21 6 21 L 18 21 C 19.1 21 20 20.1 20 19 L 20 17",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            NaiveIconKind.File => new NaiveIconDefinition(
                "M 6 3 L 14 3 L 19 8 L 19 20 C 19 20.6 18.6 21 18 21 L 6 21 C 5.4 21 5 20.6 5 20 L 5 4 C 5 3.4 5.4 3 6 3 Z M 14 3 L 14 8 L 19 8",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            NaiveIconKind.Eye => new NaiveIconDefinition(
                "M 2 12 C 4.5 7 8 5 12 5 C 16 5 19.5 7 22 12 C 19.5 17 16 19 12 19 C 8 19 4.5 17 2 12 Z M 15 12 A 3 3 0 1 1 9 12 A 3 3 0 1 1 15 12 Z",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            NaiveIconKind.EyeOff => new NaiveIconDefinition(
                "M 3 3 L 21 21 M 10.5 5.2 C 11 5.07 11.5 5 12 5 C 16 5 19.5 7 22 12 C 21.1 13.8 19.9 15.2 18.5 16.3 M 14.1 14.1 A 3 3 0 0 1 9.9 9.9 M 6.6 6.6 C 4.7 7.9 3.2 9.7 2 12 C 4.5 17 8 19 12 19 C 13.8 19 15.4 18.5 16.9 17.6",
                IsFilled: false,
                DefaultStrokeWidth: 1.8
            ),
            _ => new NaiveIconDefinition(string.Empty),
        };

    /// <summary>
    /// Maps a semantic <see cref="NaiveStatus"/> to its corresponding built-in status icon.
    /// </summary>
    /// <param name="status">
    /// The semantic status.
    /// </param>
    /// <returns>
    /// The matching <see cref="NaiveIconKind"/>.
    /// </returns>
    public static NaiveIconKind FromStatus(NaiveStatus status) =>
        status switch
        {
            NaiveStatus.Info => NaiveIconKind.Info,
            NaiveStatus.Success => NaiveIconKind.Success,
            NaiveStatus.Warning => NaiveIconKind.Warning,
            NaiveStatus.Error => NaiveIconKind.Error,
            _ => NaiveIconKind.Info,
        };

    /// <summary>
    /// Parses and caches an SVG path data string into a <see cref="PathGeometry"/>.
    /// </summary>
    /// <param name="pathData">
    /// Valid SVG path data string.
    /// </param>
    /// <returns>
    /// The cached <see cref="PathGeometry"/>, or an empty geometry when <paramref name="pathData"/> is blank.
    /// </returns>
    public static PathGeometry ParseCached(string pathData)
    {
        if (string.IsNullOrWhiteSpace(pathData))
        {
            return new PathGeometry();
        }

        return GeometryCache.GetOrAdd(pathData, static data => PathGeometry.Parse(data));
    }

    /// <summary>
    /// Renders a built-in <see cref="NaiveIconKind"/> scaled, centered, and optionally rotated inside <paramref name="destRect"/>.
    /// </summary>
    /// <param name="context">
    /// Target MewUI graphics context.
    /// </param>
    /// <param name="kind">
    /// Built-in icon kind to draw.
    /// </param>
    /// <param name="destRect">
    /// Destination bounds in DIPs.
    /// </param>
    /// <param name="color">
    /// Fill or stroke color.
    /// </param>
    /// <param name="rotationRadians">
    /// Optional clockwise rotation angle in radians around the center of <paramref name="destRect"/>.
    /// </param>
    public static void Draw(
        IGraphicsContext context,
        NaiveIconKind kind,
        Rect destRect,
        Color color,
        double rotationRadians = 0.0
    )
    {
        if (kind == NaiveIconKind.None)
        {
            return;
        }

        NaiveIconDefinition def = GetDefinition(kind);
        Draw(
            context,
            def.PathData,
            destRect,
            color,
            def.IsFilled,
            def.ViewBoxSize,
            def.DefaultStrokeWidth,
            rotationRadians
        );
    }

    /// <summary>
    /// Cached rounded line cap/join style shared across stroked vector icon draws.
    /// </summary>
    private static readonly StrokeStyle RoundedStrokeStyle = new()
    {
        LineCap = StrokeLineCap.Round,
        LineJoin = StrokeLineJoin.Round,
    };

    /// <summary>
    /// Renders an SVG path string scaled uniformly and optionally rotated into <paramref name="destRect"/>.
    /// </summary>
    /// <param name="context">
    /// Target MewUI graphics context.
    /// </param>
    /// <param name="pathData">
    /// SVG path data string.
    /// </param>
    /// <param name="destRect">
    /// Destination bounds in DIPs.
    /// </param>
    /// <param name="color">
    /// Fill or stroke color.
    /// </param>
    /// <param name="isFilled">
    /// <c>true</c> to fill with even-odd rule; <c>false</c> to stroke with rounded line caps.
    /// </param>
    /// <param name="viewBoxSize">
    /// Square coordinate space size of the source path.
    /// </param>
    /// <param name="strokeWidth">
    /// Stroke width in view-box coordinates when stroked.
    /// </param>
    /// <param name="rotationRadians">
    /// Optional clockwise rotation angle in radians around the center of <paramref name="destRect"/>.
    /// </param>
    public static void Draw(
        IGraphicsContext context,
        string pathData,
        Rect destRect,
        Color color,
        bool isFilled = true,
        double viewBoxSize = 24.0,
        double strokeWidth = 2.0,
        double rotationRadians = 0.0
    )
    {
        if (
            string.IsNullOrWhiteSpace(pathData)
            || destRect.Width <= 0
            || destRect.Height <= 0
            || viewBoxSize <= 0
        )
        {
            return;
        }

        PathGeometry baseGeometry = ParseCached(pathData);
        if (baseGeometry.IsEmpty)
        {
            return;
        }

        // Render the cached geometry via GPU context transforms to avoid per-frame PathGeometry allocations.
        double side = Math.Min(destRect.Width, destRect.Height);
        double scale = side / viewBoxSize;
        if (scale <= 1e-6)
        {
            return;
        }

        double centerX = destRect.X + destRect.Width * 0.5;
        double centerY = destRect.Y + destRect.Height * 0.5;

        context.Save();
        try
        {
            if (Math.Abs(rotationRadians) > 0.0001)
            {
                context.Translate(centerX, centerY);
                context.Rotate(rotationRadians);
                context.Scale(scale, scale);
                context.Translate(-viewBoxSize * 0.5, -viewBoxSize * 0.5);
            }
            else
            {
                double offsetX = destRect.X + (destRect.Width - side) * 0.5;
                double offsetY = destRect.Y + (destRect.Height - side) * 0.5;
                context.Translate(offsetX, offsetY);
                context.Scale(scale, scale);
            }

            if (isFilled)
            {
                context.FillPath(baseGeometry, color, FillRule.EvenOdd);
            }
            else
            {
                // Preserve a minimum 1 DIP on-screen stroke thickness under uniform GPU scaling.
                double unscaledThickness = Math.Max(1.0 / scale, strokeWidth);
                context.DrawPath(
                    baseGeometry,
                    new Pen(color, unscaledThickness, RoundedStrokeStyle)
                );
            }
        }
        finally
        {
            context.Restore();
        }
    }
}
