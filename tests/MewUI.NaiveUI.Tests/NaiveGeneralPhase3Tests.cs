using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies Phase 3 general and navigation controls (<see cref="NaiveDropdown"/>, <see cref="NaivePageHeader"/>, and <see cref="NaiveBackTop"/>).
/// </summary>
public sealed class NaiveGeneralPhase3Tests
{
    /// <summary>
    /// Ensures <see cref="NaiveDropdown"/> manages options, dividers, and overlay open/close lifecycle cleanly.
    /// </summary>
    [Fact]
    public void NaiveDropdown_OpenAndClose_ManagesOptionsAndOverlay()
    {
        Window window = new();
        NaiveDropdown dropdown = new NaiveDropdown(new NaiveButton("Actions"))
            .AddOption("edit", "Edit", NaiveIconKind.Info)
            .AddDivider()
            .AddOption("delete", "Delete", NaiveIconKind.Close, disabled: true);

        Assert.Equal(3, dropdown.Options.Count);
        Assert.True(dropdown.Options[1].IsDivider);
        Assert.True(dropdown.Options[2].Disabled);

        dropdown.Open(window);
        Assert.True(dropdown.IsOpen);
        Assert.Equal(1, window.OverlayLayer.Count);

        dropdown.Close();
        Assert.False(dropdown.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);
    }

    /// <summary>
    /// Ensures <see cref="NaivePageHeader"/> wires title, subtitle, breadcrumb, avatar, extra, and content slots.
    /// </summary>
    [Fact]
    public void NaivePageHeader_ConfiguresAllSlots()
    {
        NaiveBreadcrumb bc = new NaiveBreadcrumb().AddItem("Home").AddItem("Detail");
        NaiveAvatar avatar = new("NH");
        NaiveButton action = new("Edit");
        NaiveText summary = new("Summary content");

        NaivePageHeader header = new NaivePageHeader("Release 1.0", "MewUI NaiveUI")
            .SetHeader(bc)
            .SetAvatar(avatar)
            .SetExtra(action)
            .SetContent(summary);

        Assert.Equal("Release 1.0", header.Title);
        Assert.Equal("MewUI NaiveUI", header.Subtitle);
        Assert.Same(bc, header.Header);
        Assert.Same(avatar, header.Avatar);
        Assert.Same(action, header.Extra);
        Assert.Same(summary, header.HeaderContent);
    }

    /// <summary>
    /// Ensures <see cref="NaiveBackTop"/> resets the bound <see cref="ScrollViewer"/> vertical offset and raises <see cref="NaiveBackTop.Clicked"/>.
    /// </summary>
    [Fact]
    public void NaiveBackTop_ScrollToTop_ResetsOffsetAndNotifies()
    {
        ScrollViewer scroll = new();
        scroll.SetScrollOffsets(0.0, 250.0);
        bool clicked = false;
        NaiveBackTop backTop = new(scroll);
        backTop.Clicked += () => clicked = true;

        backTop.ScrollToTop();

        Assert.Equal(0.0, scroll.VerticalOffset);
        Assert.True(clicked);
    }
}
