using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveCascader"/>, <see cref="NaiveUpload"/>, and <see cref="NaiveForm"/> validation controls.
/// </summary>
public sealed class NaiveFormAndUploadTests
{
    /// <summary>
    /// Ensures <see cref="NaiveCascader"/> resolves nested paths by leaf value and manages its overlay cleanly.
    /// </summary>
    [Fact]
    public void NaiveCascader_SelectsNestedPathAndManagesOverlay()
    {
        Window window = new();
        NaiveCascader cascader = new NaiveCascader().SetOptions([
            new NaiveCascaderOption(
                "cn",
                "China",
                [
                    new NaiveCascaderOption(
                        "zj",
                        "Zhejiang",
                        [new NaiveCascaderOption("hz", "Hangzhou")]
                    ),
                ]
            ),
        ]);

        Assert.True(cascader.SelectByValue("hz"));
        Assert.Equal("hz", cascader.SelectedValue);
        Assert.Equal("China / Zhejiang / Hangzhou", cascader.GetDisplayText());

        cascader.Open(window);
        Assert.True(cascader.IsOpen);
        Assert.Equal(1, window.OverlayLayer.Count);

        cascader.Close();
        Assert.False(cascader.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);
    }

    /// <summary>
    /// Ensures <see cref="NaiveUpload"/> enforces MaxFiles limits and supports file removal.
    /// </summary>
    [Fact]
    public void NaiveUpload_AddsAndRemovesFilesWithinMaxLimit()
    {
        NaiveUpload upload = new NaiveUpload { MaxFiles = 2 }.Dragger();
        upload.AddFilePaths(["C:\\docs\\a.pdf", "C:\\docs\\b.pdf", "C:\\docs\\c.pdf"]);

        Assert.Equal(2, upload.Files.Count);
        Assert.Equal("a.pdf", upload.Files[0].FileName);

        Assert.True(upload.RemoveFile(upload.Files[0].Id));
        Assert.Single(upload.Files);
    }

    /// <summary>
    /// Ensures <see cref="NaiveForm"/> validates all items, updates input error style names, and clears cleanly.
    /// </summary>
    [Fact]
    public void NaiveForm_ValidatesItemsAndClearsErrors()
    {
        TextBox username = new() { Text = string.Empty };
        NaiveFormItem item = new("Username", username, required: true, validator: () =>
            string.IsNullOrWhiteSpace(username.Text) ? "Username is required." : null
        );
        NaiveForm form = new NaiveForm { LabelPlacement = NaiveFormLabelPlacement.Left }.AddItem(
            item
        );

        Assert.False(form.Validate());
        Assert.Equal("Username is required.", item.ErrorMessage);
        Assert.Equal(NaiveStyleNames.InputError, username.StyleName);

        username.Text = "alice";
        Assert.True(form.Validate());
        Assert.Null(item.ErrorMessage);
        Assert.Null(username.StyleName);
    }
}
