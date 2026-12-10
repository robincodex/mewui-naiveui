using Aprillz.MewUI;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveQrCode"/> ISO/IEC 18004 encoding, finder/timing/dark-module invariants,
/// error correction level version scaling, headless measurement, and visual customization options.
/// </summary>
public sealed class NaiveQrCodeTests
{
    /// <summary>
    /// Ensures short payloads produce Version 1 (21×21) matrices with exact ISO/IEC 18004 finder patterns,
    /// separators, timing patterns, and the fixed dark module.
    /// </summary>
    [Fact]
    public void Encoder_ProducesValidVersion1StructuralPatterns()
    {
        NaiveQrCode qr = new("Hello", size: 120.0, NaiveQrCodeErrorCorrectionLevel.M);

        Assert.Equal(1, qr.Version);
        Assert.Equal(21, qr.ModuleCount);

        // Top-left 7×7 finder pattern outer dark ring, inner white ring, and 3×3 dark core.
        Assert.True(qr.IsDarkModule(0, 0));
        Assert.True(qr.IsDarkModule(0, 6));
        Assert.True(qr.IsDarkModule(6, 0));
        Assert.False(qr.IsDarkModule(1, 1));
        Assert.True(qr.IsDarkModule(3, 3));

        // Top-right and bottom-left finder centers.
        Assert.True(qr.IsDarkModule(3, 17));
        Assert.True(qr.IsDarkModule(17, 3));

        // 1-module white separator along top-left finder right edge (col 7, rows 0..7).
        for (int r = 0; r <= 7; r++)
        {
            Assert.False(qr.IsDarkModule(r, 7));
        }

        // Alternating timing pattern along row 6 (cols 8..12) and col 6 (rows 8..12).
        for (int i = 8; i <= 12; i++)
        {
            bool expected = (i & 1) == 0;
            Assert.Equal(expected, qr.IsDarkModule(6, i));
            Assert.Equal(expected, qr.IsDarkModule(i, 6));
        }

        // Fixed dark module at (4 * version + 9, 8) = (13, 8).
        Assert.True(qr.IsDarkModule(13, 8));
    }

    /// <summary>
    /// Ensures higher error correction levels and longer UTF-8 payloads scale up QR version cleanly,
    /// and empty values reset the matrix without throwing.
    /// </summary>
    [Fact]
    public void Encoder_ScalesVersionForErrorCorrectionAndUtf8Payloads()
    {
        string url = "https://www.naiveui.com/zh-CN/components/qr-code";
        NaiveQrCode qrL = new(url, 140.0, NaiveQrCodeErrorCorrectionLevel.L);
        NaiveQrCode qrH = new(url, 140.0, NaiveQrCodeErrorCorrectionLevel.H);

        Assert.True(qrL.Version >= 2);
        Assert.True(qrH.Version > qrL.Version);
        Assert.Equal(qrH.Version * 4 + 17, qrH.ModuleCount);

        // Multi-byte UTF-8 CJK payload encodes cleanly.
        NaiveQrCode qrZh = new(
            "你好，NaiveUI for MewUI！",
            140.0,
            NaiveQrCodeErrorCorrectionLevel.Q
        );
        Assert.True(qrZh.Version >= 2);
        Assert.Equal(qrZh.Version * 4 + 17, qrZh.ModuleCount);

        // Version 7+ (version info bits) encodes cleanly without index errors.
        NaiveQrCode qrLong = new(new string('A', 160), 160.0, NaiveQrCodeErrorCorrectionLevel.M);
        Assert.True(qrLong.Version >= 7);
        Assert.Equal(qrLong.Version * 4 + 17, qrLong.ModuleCount);

        // Empty value clears the matrix safely.
        qrL.Value = string.Empty;
        Assert.Equal(0, qrL.Version);
        Assert.Equal(0, qrL.ModuleCount);
        Assert.False(qrL.IsDarkModule(0, 0));
    }

    /// <summary>
    /// Ensures <see cref="NaiveQrCode"/> measures exact <c>QrSize + QrPadding</c> dimensions and applies fluent styling.
    /// </summary>
    [Fact]
    public void MeasurementAndFluentCustomization_WorkHeadless()
    {
        NaiveQrCode qr = new NaiveQrCode("https://www.naiveui.com/")
            .SetSize(140.0)
            .SetPadding(10.0)
            .SetColors(Color.FromHex("#18A058"), Color.FromHex("#F5F6F7"))
            .SetErrorCorrectionLevel(NaiveQrCodeErrorCorrectionLevel.H)
            .SetIcon(NaiveIconKind.Star, iconSize: 36.0);

        qr.Measure(new Size(500.0, 500.0));
        Assert.Equal(160.0, qr.DesiredSize.Width);
        Assert.Equal(160.0, qr.DesiredSize.Height);
        Assert.Equal(Color.FromHex("#18A058"), qr.Color);
        Assert.Equal(Color.FromHex("#F5F6F7"), qr.BackgroundColor);
        Assert.Equal(NaiveIconKind.Star, qr.IconKind);
        Assert.Equal(NaiveQrCodeErrorCorrectionLevel.H, qr.ErrorCorrectionLevel);
    }
}
