using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies data display and extra NaiveUI controls (<see cref="NaiveStatistic"/>, <see cref="NaiveTimeline"/>, <see cref="NaiveBadge"/>, <see cref="NaiveCollapse"/>, and <see cref="NaiveResult"/>).
/// </summary>
public sealed class NaiveDataDisplayControlsTests
{
    /// <summary>
    /// Ensures <see cref="NaiveStatistic"/> configures label, value, prefix, suffix, and status cleanly.
    /// </summary>
    [Fact]
    public void NaiveStatistic_ConfiguresDisplayFields()
    {
        NaiveStatistic stat = new NaiveStatistic("Active Users", "1,234,567")
            .SetPrefix("+")
            .SetSuffix("/ day")
            .SetStatus(NaiveStatus.Success);

        Assert.Equal("Active Users", stat.Label);
        Assert.Equal("1,234,567", stat.Value);
        Assert.Equal("+", stat.Prefix);
        Assert.Equal("/ day", stat.Suffix);
        Assert.Equal(NaiveStatus.Success, stat.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTimeline"/> appends semantic items in chronological order.
    /// </summary>
    [Fact]
    public void NaiveTimeline_AppendsItems()
    {
        NaiveTimeline timeline = new NaiveTimeline()
            .AddItem("Created", "Initial repo setup", "09:00", NaiveStatus.Info)
            .AddItem("Released", "v1.0 published", "12:00", NaiveStatus.Success);

        Assert.Equal(2, timeline.Items.Count);
        Assert.Equal(NaiveStatus.Success, timeline.Items[1].Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveBadge"/> formats numeric counts and overflow ceilings accurately.
    /// </summary>
    [Fact]
    public void NaiveBadge_FormatsValueAndOverflow()
    {
        NaiveBadge badge = new NaiveBadge(150).SetMax(99);
        Assert.Equal("99+", badge.FormatBadgeText());

        badge.Value = 42;
        Assert.Equal("42", badge.FormatBadgeText());
    }

    /// <summary>
    /// Ensures <see cref="NaiveCollapse"/> enforces single-open accordion mode when enabled.
    /// </summary>
    [Fact]
    public void NaiveCollapse_AccordionCollapsesSiblings()
    {
        NaiveCollapse collapse = new NaiveCollapse()
            .Accordion()
            .AddItem("first", "Section 1", new NaiveText("Body 1"), isExpanded: true)
            .AddItem("second", "Section 2", new NaiveText("Body 2"), isExpanded: false);

        Assert.True(collapse.Items[0].IsExpanded);
        Assert.False(collapse.Items[1].IsExpanded);
        Assert.Equal(1.0, collapse.Items[0].AnimationProgress);
        Assert.Equal(0.0, collapse.Items[1].AnimationProgress);

        collapse.Toggle("second");

        Assert.False(collapse.Items[0].IsExpanded);
        Assert.True(collapse.Items[1].IsExpanded);
        Assert.Equal(0.0, collapse.Items[0].AnimationProgress);
        Assert.Equal(1.0, collapse.Items[1].AnimationProgress);
        Assert.Equal(["second"], collapse.ExpandedKeys);
    }

    /// <summary>
    /// Verifies <see cref="NaiveCollapse"/> programmatic expansion helpers, disabled guards, and event payloads.
    /// </summary>
    [Fact]
    public void NaiveCollapse_ProgrammaticControlsAndDisabledGuards()
    {
        List<string> changedSnapshots = [];
        NaiveCollapseItem disabledItem = new NaiveCollapseItem(
            "locked",
            "Locked Panel",
            new NaiveText("Secret")
        ).SetDisabled(true);

        NaiveCollapse collapse = new NaiveCollapse()
            .AddItem("a", "Panel A", new NaiveText("Body A"))
            .AddItem("b", "Panel B", new NaiveText("Body B"))
            .AddItem(disabledItem);

        collapse.ExpandedKeysChanged += keys => changedSnapshots.Add(string.Join(",", keys));

        collapse.ExpandAll();
        Assert.Equal(["a", "b"], collapse.ExpandedKeys);
        Assert.False(disabledItem.IsExpanded);

        collapse.Toggle("locked");
        Assert.False(disabledItem.IsExpanded);

        collapse.SetExpandedKeys("b");
        Assert.Equal(["b"], collapse.ExpandedKeys);

        collapse.CollapseAll();
        Assert.Empty(collapse.ExpandedKeys);
        Assert.Equal(["a,b", "b", ""], changedSnapshots);
    }

    /// <summary>
    /// Verifies <see cref="NaiveCollapse"/> inherits and overrides <see cref="NaiveCollapseArrowPlacement"/>,
    /// <see cref="NaiveCollapseTriggerAreas"/>, and <see cref="NaiveCollapseDisplayDirective"/> cleanly.
    /// </summary>
    [Fact]
    public void NaiveCollapse_ConfigurationInheritanceAndDisplayDirective()
    {
        NaiveCollapseItem itemA = new("a", "Alpha", new NaiveText("Content A"), isExpanded: false);
        NaiveCollapseItem itemB = new NaiveCollapseItem(
            "b",
            "Beta",
            new NaiveText("Content B"),
            isExpanded: false
        )
            .SetArrowPlacement(NaiveCollapseArrowPlacement.Left)
            .SetTriggerAreas(NaiveCollapseTriggerAreas.Arrow)
            .SetDisplayDirective(NaiveCollapseDisplayDirective.Show);

        NaiveCollapse collapse = new NaiveCollapse()
            .SetArrowPlacement(NaiveCollapseArrowPlacement.Right)
            .SetTriggerAreas(NaiveCollapseTriggerAreas.Main | NaiveCollapseTriggerAreas.Arrow)
            .SetDisplayDirective(NaiveCollapseDisplayDirective.If)
            .AddItem(itemA)
            .AddItem(itemB);

        // Item A inherits container settings, including DisplayDirective.If detaching collapsed body content.
        Assert.Equal(NaiveCollapseArrowPlacement.Right, itemA.EffectiveArrowPlacement);
        Assert.Equal(
            NaiveCollapseTriggerAreas.Main | NaiveCollapseTriggerAreas.Arrow,
            itemA.EffectiveTriggerAreas
        );
        Assert.False(itemA.IsBodyContentMounted);

        // Item B overrides container settings, keeping collapsed body mounted under DisplayDirective.Show.
        Assert.Equal(NaiveCollapseArrowPlacement.Left, itemB.EffectiveArrowPlacement);
        Assert.Equal(NaiveCollapseTriggerAreas.Arrow, itemB.EffectiveTriggerAreas);
        Assert.True(itemB.IsBodyContentMounted);

        // Expanding Item A mounts its content; collapsing detaches it again.
        collapse.Expand("a");
        Assert.True(itemA.IsBodyContentMounted);
        collapse.Collapse("a");
        Assert.False(itemA.IsBodyContentMounted);

        // Headless measurement must succeed without a registered graphics backend.
        collapse.Measure(new Size(480.0, 600.0));
        Assert.True(collapse.DesiredSize.Height > 0.0);

        Assert.True(collapse.RemoveItem("a"));
        Assert.Single(collapse.Items);
        collapse.ClearItems();
        Assert.Empty(collapse.Items);
    }

    /// <summary>
    /// Ensures <see cref="NaiveResult"/> configures HTTP and semantic status presets cleanly.
    /// </summary>
    [Fact]
    public void NaiveResult_ConfiguresStatusAndFooter()
    {
        NaiveButton retryBtn = new NaiveButton("Go Home").Type(NaiveButtonType.Primary);
        NaiveResult result = new NaiveResult(
            NaiveResultStatus.Http404,
            "404 Not Found",
            "The requested page does not exist."
        ).SetFooter(retryBtn);

        Assert.Equal(NaiveResultStatus.Http404, result.Status);
        Assert.Equal("404 Not Found", result.Title);
        Assert.Same(retryBtn, result.Footer);
    }

    /// <summary>
    /// Verifies <see cref="NaiveWatermark"/> property defaults, clamping, multi-line splitting, and fluent builders.
    /// </summary>
    [Fact]
    public void NaiveWatermark_ConfiguresLayoutTypographyAndLines()
    {
        NaiveWatermark watermark = new NaiveWatermark("Line 1\r\nLine 2\nLine 3")
            .SetTileSize(200.0, 120.0)
            .SetGap(24.0, 16.0)
            .SetOffset(10.0, -5.0)
            .SetRotate(-15.0)
            .SetGlobalRotate(8.0)
            .SetCross(true)
            .SetDebug(true)
            .SetIcon(NaiveIconKind.Star, size: 20.0, opacity: 0.8)
            .SetFont(
                fontSize: 16.0,
                lineHeight: 22.0,
                fontWeight: FontWeight.Medium,
                fontStyle: FontStyle.Italic,
                textAlign: TextAlignment.Right
            );

        Assert.Equal(["Line 1", "Line 2", "Line 3"], watermark.GetLines());
        Assert.Equal((224.0, 136.0), watermark.ResolveTileSteps());
        Assert.Equal(-15.0, watermark.Rotate);
        Assert.Equal(8.0, watermark.GlobalRotate);
        Assert.True(watermark.Cross);
        Assert.True(watermark.Debug);
        Assert.Equal(NaiveIconKind.Star, watermark.IconKind);
        Assert.Equal(20.0, watermark.ImageWidth);
        Assert.Equal(0.8, watermark.ImageOpacity);
        Assert.Equal(FontStyle.Italic, watermark.WatermarkFontStyle);
        Assert.Equal(TextAlignment.Right, watermark.TextAlign);

        // Extreme negative/small values clamp cleanly to minimum safe dimensions.
        watermark.TileWidth = 2.0;
        watermark.TileHeight = -10.0;
        watermark.XGap = -100.0;
        watermark.YGap = -100.0;
        watermark.ImageOpacity = 2.5;
        watermark.WatermarkFontSize = 1.0;

        Assert.Equal(16.0, watermark.TileWidth);
        Assert.Equal(16.0, watermark.TileHeight);
        Assert.Equal((16.0, 16.0), watermark.ResolveTileSteps());
        Assert.Equal(1.0, watermark.ImageOpacity);
        Assert.Equal(6.0, watermark.WatermarkFontSize);
    }

    /// <summary>
    /// Verifies <see cref="NaiveWatermark"/> fullscreen empty measurement and Light/Dark default foreground colors.
    /// </summary>
    [Fact]
    public void NaiveWatermark_FullscreenMeasureAndThemeDefaultColor()
    {
        NaiveWatermark fullscreen = new NaiveWatermark("Secret").SetFullscreen(true);
        fullscreen.Measure(new Size(800.0, 600.0));
        Assert.Equal(Size.Empty, fullscreen.DesiredSize);
        Assert.False(fullscreen.IsFullscreenOverlayMounted);

        bool wasDark = NaiveTheme.IsDark;
        try
        {
            NaiveTheme.Apply(ThemeVariant.Light);
            Color lightColor = fullscreen.ResolveForegroundColor(null);

            NaiveTheme.Apply(ThemeVariant.Dark);
            Color darkColor = fullscreen.ResolveForegroundColor(null);

            Assert.True(lightColor.A > 0 && lightColor.A < 128);
            Assert.True(darkColor.A > 0 && darkColor.A < 128);
            Assert.NotEqual(lightColor, darkColor);

            Color custom = Color.FromArgb(90, 24, 160, 88);
            fullscreen.FontColor = custom;
            Assert.Equal(custom, fullscreen.ResolveForegroundColor(null));
        }
        finally
        {
            NaiveTheme.Apply(wasDark ? ThemeVariant.Dark : ThemeVariant.Light);
        }
    }

    /// <summary>
    /// Verifies <see cref="NaiveColorPicker"/> HEX/RGB/HSL/HSV formatting, parsing, alpha clamping, and mode transitions.
    /// </summary>
    [Fact]
    public void NaiveColorPicker_FormatsAndParsesAllModes()
    {
        Color emerald = Color.FromArgb(255, 24, 160, 88);
        Assert.Equal("#18A058", NaiveColorPicker.FormatColor(emerald, NaiveColorMode.Hex, true));
        Assert.Equal(
            "rgb(24, 160, 88)",
            NaiveColorPicker.FormatColor(emerald, NaiveColorMode.Rgb, false)
        );
        Assert.Equal(
            "rgba(24, 160, 88, 1)",
            NaiveColorPicker.FormatColor(emerald, NaiveColorMode.Rgb, true)
        );

        Assert.True(NaiveColorPicker.TryParseColor("#18A058", out Color parsedHex));
        Assert.Equal(emerald, parsedHex);

        Assert.True(NaiveColorPicker.TryParseColor("#18A05880", out Color parsedHexAlpha));
        Assert.Equal((byte)0x80, parsedHexAlpha.A);

        Assert.True(NaiveColorPicker.TryParseColor("rgba(24, 160, 88, 0.5)", out Color parsedRgba));
        Assert.Equal(24, parsedRgba.R);
        Assert.Equal(160, parsedRgba.G);
        Assert.Equal(88, parsedRgba.B);
        Assert.InRange(parsedRgba.A, (byte)127, (byte)128);

        Assert.True(NaiveColorPicker.TryParseColor("hsl(148, 74%, 36%)", out Color parsedHsl));
        Assert.InRange(parsedHsl.G, (byte)155, (byte)165);

        Assert.True(NaiveColorPicker.TryParseColor("hsv(148, 85%, 63%)", out Color parsedHsv));
        Assert.InRange(parsedHsv.G, (byte)155, (byte)165);

        NaiveColorPicker picker = new NaiveColorPicker(Color.FromArgb(128, 24, 160, 88))
            .SetShowAlpha(false)
            .SetSize(NaiveSize.Large)
            .SetPickerKind(ColorPickerKind.Wheel);

        Assert.Equal((byte)255, picker.Value!.Value.A);
        Assert.Equal(ColorPickerKind.Wheel, picker.PickerKind);
        picker.Measure(new Size(220.0, 100.0));
        Assert.Equal(40.0, picker.DesiredSize.Height);
    }

    /// <summary>
    /// Verifies <see cref="NaiveImage"/> object-fit geometry calculations, missing-file error handling, and <see cref="NaiveImageGroup"/> registration.
    /// </summary>
    [Fact]
    public void NaiveImage_FitGeometryFallbackAndGroupRegistration()
    {
        Rect box = new(0.0, 0.0, 200.0, 100.0);
        Rect contain = NaiveImage.ComputeFitRect(box, 100.0, 100.0, NaiveImageFit.Contain);
        Assert.Equal(new Rect(50.0, 0.0, 100.0, 100.0), contain);

        Rect cover = NaiveImage.ComputeFitRect(box, 100.0, 100.0, NaiveImageFit.Cover);
        Assert.Equal(new Rect(0.0, -50.0, 200.0, 200.0), cover);

        Rect fill = NaiveImage.ComputeFitRect(box, 100.0, 100.0, NaiveImageFit.Fill);
        Assert.Equal(box, fill);

        bool failedFired = false;
        NaiveImage broken = new();
        broken.LoadFailed += _ => failedFired = true;
        broken.Src = "__nonexistent_file_for_test__.png";
        Assert.True(broken.HasError);
        Assert.True(failedFired);

        NaiveImageGroup group = new NaiveImageGroup().AddImage(broken);
        Assert.Single(group.Images);
    }

    /// <summary>
    /// Verifies <see cref="NaiveList"/>, <see cref="NaiveListItem"/>, and <see cref="NaiveThing"/> item registration and click dispatch.
    /// </summary>
    [Fact]
    public void NaiveList_ManagesItemsAndClickEvents()
    {
        int clickedIndex = -1;
        NaiveThing thing = new NaiveThing("Title", "Desc", new NaiveText("Body"))
            .SetAvatar(new NaiveAvatar("A"))
            .SetContentIndented(true);

        NaiveList list = new NaiveList()
            .SetBordered(true)
            .SetHoverable(true)
            .SetClickable(true)
            .SetHeader("Header")
            .SetFooter("Footer")
            .AddItem(thing)
            .AddItem(new NaiveText("Second"));

        list.ItemClicked += (idx, _) => clickedIndex = idx;
        Assert.Equal(2, list.Items.Count);
        Assert.True(thing.ContentIndented);

        list.NotifyItemClicked(list.Items[1]);
        Assert.Equal(1, clickedIndex);

        list.ClearItems();
        Assert.Empty(list.Items);
    }

    /// <summary>
    /// Verifies <see cref="NaiveNumberAnimation"/> headless playback, formatting, precision, and separator options.
    /// </summary>
    [Fact]
    public void NaiveNumberAnimation_FormatsPrecisionSeparatorsAndCompletesHeadless()
    {
        bool finished = false;
        NaiveNumberAnimation anim = new NaiveNumberAnimation(0.0, 12345.678, active: false)
            .SetPrecision(2)
            .SetShowSeparator(true)
            .SetAffixes("$", " USD");
        anim.Finished += () => finished = true;

        Assert.Equal(0.0, anim.CurrentValue);
        Assert.Equal("$0.00 USD", anim.FormatNumber(anim.CurrentValue));

        anim.Play();
        Assert.True(finished);
        Assert.Equal(12345.678, anim.CurrentValue);
        Assert.Equal("$12,345.68 USD", anim.FormatNumber(anim.CurrentValue));

        anim.Reset();
        Assert.Equal(0.0, anim.CurrentValue);
    }

    /// <summary>
    /// Verifies <see cref="NaiveHighlight.BuildSegments"/> merges overlapping matches, handles case sensitivity, and supports regex mode.
    /// </summary>
    [Fact]
    public void NaiveHighlight_BuildsMergedSegmentsCaseAndRegexModes()
    {
        List<NaiveHighlightSegment> segs = NaiveHighlight.BuildSegments(
            "Hello NaiveUI and naive world",
            ["NaiveUI", "naive"],
            caseSensitive: false,
            autoEscape: true
        );
        Assert.Equal(5, segs.Count);
        Assert.Equal(new NaiveHighlightSegment("Hello ", false), segs[0]);
        Assert.Equal(new NaiveHighlightSegment("NaiveUI", true), segs[1]);
        Assert.Equal(new NaiveHighlightSegment(" and ", false), segs[2]);
        Assert.Equal(new NaiveHighlightSegment("naive", true), segs[3]);
        Assert.Equal(new NaiveHighlightSegment(" world", false), segs[4]);

        List<NaiveHighlightSegment> caseSegs = NaiveHighlight.BuildSegments(
            "Naive and naive",
            ["Naive"],
            caseSensitive: true,
            autoEscape: true
        );
        Assert.Equal(2, caseSegs.Count);
        Assert.True(caseSegs[0].IsHighlighted);
        Assert.Equal("Naive", caseSegs[0].Text);

        List<NaiveHighlightSegment> regexSegs = NaiveHighlight.BuildSegments(
            "Version v1.2.3 released",
            [@"v\d+\.\d+\.\d+"],
            caseSensitive: false,
            autoEscape: false
        );
        Assert.Equal(3, regexSegs.Count);
        Assert.True(regexSegs[1].IsHighlighted);
        Assert.Equal("v1.2.3", regexSegs[1].Text);
    }

    /// <summary>
    /// Verifies <see cref="NaiveHeatmap"/> calendar matrix construction, color level quantization, and headless sizing.
    /// </summary>
    [Fact]
    public void NaiveHeatmap_BuildsMatrixAndQuantizesLevels()
    {
        Assert.Equal(-1, NaiveHeatmap.ResolveColorLevel(null, 10.0, 4));
        Assert.Equal(-1, NaiveHeatmap.ResolveColorLevel(0.0, 10.0, 4));
        Assert.Equal(0, NaiveHeatmap.ResolveColorLevel(1.0, 10.0, 4));
        Assert.Equal(1, NaiveHeatmap.ResolveColorLevel(4.0, 10.0, 4));
        Assert.Equal(2, NaiveHeatmap.ResolveColorLevel(7.0, 10.0, 4));
        Assert.Equal(3, NaiveHeatmap.ResolveColorLevel(10.0, 10.0, 4));

        DateOnly start = new(2026, 1, 1);
        DateOnly end = new(2026, 3, 31);
        NaiveHeatmap heatmap = new NaiveHeatmap()
            .SetDateRange(start, end)
            .SetData([
                new NaiveHeatmapDataPoint(new DateOnly(2026, 1, 5), 3),
                new NaiveHeatmapDataPoint(new DateOnly(2026, 2, 14), 10),
                NaiveHeatmapDataPoint.FromUnixMilliseconds(
                    new DateTimeOffset(
                        2026,
                        3,
                        20,
                        0,
                        0,
                        0,
                        TimeSpan.Zero
                    ).ToUnixTimeMilliseconds(),
                    6
                ),
            ])
            .SetColorTheme(NaiveHeatmapColorTheme.Purple);

        Assert.Equal(90, heatmap.CellCount);
        Assert.True(heatmap.WeekCount >= 13);
        heatmap.Measure(new Size(800.0, 400.0));
        Assert.True(heatmap.DesiredSize.Width > 150.0);
        Assert.True(heatmap.DesiredSize.Height > 100.0);
    }
}
