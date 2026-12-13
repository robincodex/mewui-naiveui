using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery;

/// <summary>
/// Shared layout builders and helper utilities used across individual Gallery component pages.
/// </summary>
internal static class GalleryHelpers
{
    /// <summary>
    /// Creates a standard Gallery page root stack with a NaiveUI heading and subtitle description.
    /// </summary>
    /// <param name="title">
    /// Primary component page title.
    /// </param>
    /// <param name="subtitle">
    /// Concise summary describing the component and its NaiveUI web counterpart.
    /// </param>
    /// <returns>
    /// Configured vertical <see cref="StackPanel"/> ready for demo cards.
    /// </returns>
    internal static StackPanel CreatePage(string title, string? subtitle = null)
    {
        StackPanel page = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 18.0,
            Padding = new Thickness(28, 24, 28, 36),
        };
        page.Add(new NaiveHeading(title, 2).PrefixBar());
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            page.Add(new NaiveText(subtitle).SetDepth(NaiveTypographyDepth.Depth3));
        }

        return page;
    }

    /// <summary>
    /// Creates a standard vertical stack container for organizing items inside a demo card.
    /// </summary>
    /// <param name="spacing">
    /// Vertical spacing in DIPs between child elements.
    /// </param>
    /// <returns>
    /// Configured vertical <see cref="StackPanel"/>.
    /// </returns>
    internal static StackPanel CreateVerticalStack(double spacing = 12.0) =>
        new() { Orientation = Orientation.Vertical, Spacing = spacing };

    /// <summary>
    /// Creates a standard wrapping horizontal showcase row.
    /// </summary>
    /// <param name="spacing">
    /// Spacing in DIPs between wrapped children.
    /// </param>
    /// <returns>
    /// Configured horizontal <see cref="WrapPanel"/>.
    /// </returns>
    internal static WrapPanel CreateWrapRow(double spacing = 10.0) =>
        new() { Orientation = Orientation.Horizontal, Spacing = spacing };

    /// <summary>
    /// Creates a configured <see cref="NaiveButton"/> wired to a click handler.
    /// </summary>
    /// <param name="text">
    /// Button text.
    /// </param>
    /// <param name="type">
    /// Semantic button variant.
    /// </param>
    /// <param name="secondary">
    /// Whether to apply secondary soft styling.
    /// </param>
    /// <param name="onClick">
    /// Click callback.
    /// </param>
    /// <returns>
    /// Configured <see cref="NaiveButton"/>.
    /// </returns>
    internal static NaiveButton CreateActionButton(
        string text,
        NaiveButtonType type,
        bool secondary,
        Action onClick
    )
    {
        NaiveButton button = new NaiveButton(text).Type(type).Secondary(secondary);
        button.Click += onClick;
        return button;
    }

    /// <summary>
    /// Helper extension applying an inline configuration action to a control fluently.
    /// </summary>
    /// <typeparam name="T">
    /// Control type.
    /// </typeparam>
    /// <param name="target">
    /// Target instance.
    /// </param>
    /// <param name="configure">
    /// Inline configuration delegate.
    /// </param>
    /// <returns>
    /// The configured <paramref name="target"/> instance.
    /// </returns>
    internal static T Also<T>(this T target, Action<T> configure)
    {
        configure(target);
        return target;
    }

    /// <summary>
    /// Decorative vector banner used to demonstrate the full-bleed <see cref="NaiveCard.Cover"/> slot.
    /// </summary>
    internal sealed class GalleryCardCoverBanner : UserControl
    {
        /// <summary>
        /// Banner headline text block.
        /// </summary>
        private readonly TextBlock _headline;

        /// <summary>
        /// Banner subtitle text block.
        /// </summary>
        private readonly TextBlock _subtitle;

        /// <summary>
        /// Initializes a new instance of the <see cref="GalleryCardCoverBanner"/> class.
        /// </summary>
        /// <param name="title">
        /// Cover banner headline.
        /// </param>
        /// <param name="subtitle">
        /// Cover banner subtitle.
        /// </param>
        internal GalleryCardCoverBanner(string title, string subtitle)
        {
            HorizontalAlignment = HorizontalAlignment.Stretch;
            Height = 116.0;
            Padding = new Thickness(18, 16, 18, 16);

            _headline = new TextBlock
            {
                Text = title,
                FontSize = 18.0,
                FontWeight = FontWeight.SemiBold,
                Foreground = Color.FromHex("#FFFFFF"),
            };

            _subtitle = new TextBlock
            {
                Text = subtitle,
                FontSize = 12.0,
                Foreground = Color.FromArgb(220, 255, 255, 255),
            };

            StackPanel stack = new()
            {
                Orientation = Orientation.Vertical,
                Spacing = 4.0,
                VerticalAlignment = VerticalAlignment.Bottom,
            };
            stack.Add(_headline);
            stack.Add(_subtitle);
            Content = stack;
        }

        /// <summary>
        /// Draws a layered emerald-teal geometric cover graphic flush with the card top edge.
        /// </summary>
        /// <param name="context">
        /// Target graphics context.
        /// </param>
        protected override void OnRender(IGraphicsContext context)
        {
            NaivePalette palette = NaiveTheme.ResolvePalette(Theme);
            Color baseColor = palette.IsDark ? Color.FromHex("#1F5F4B") : Color.FromHex("#18A058");
            Color accentBubble = palette.IsDark
                ? Color.FromArgb(46, 99, 226, 183)
                : Color.FromArgb(52, 255, 255, 255);
            Color secondaryBubble = palette.IsDark
                ? Color.FromArgb(30, 112, 192, 232)
                : Color.FromArgb(36, 32, 128, 240);

            context.Save();
            context.SetClip(Bounds);
            context.FillRectangle(Bounds, baseColor);
            context.FillEllipse(
                new Rect(Bounds.Right - 96.0, Bounds.Y - 24.0, 120.0, 120.0),
                accentBubble
            );
            context.FillEllipse(
                new Rect(Bounds.Right - 148.0, Bounds.Y + 42.0, 88.0, 88.0),
                secondaryBubble
            );
            context.Restore();
        }
    }
}
