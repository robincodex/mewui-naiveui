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

    /// <summary>
    /// Ensures <see cref="NaiveAutoComplete"/> evaluates dynamic option providers, respects <c>GetShow</c>,
    /// mounts/removes its overlay cleanly, and applies <c>ClearAfterSelect</c>.
    /// </summary>
    [Fact]
    public void NaiveAutoComplete_DynamicProviderGetShowAndOverlayLifecycle()
    {
        Window window = new();
        NaiveAutoComplete ac = new NaiveAutoComplete("Email")
            .Clearable()
            .SetGetShow(v => v.Contains('@'))
            .SetOptionsProvider(v =>
            {
                string prefix = v.Split('@')[0];
                return
                [
                    new NaiveAutoCompleteOption($"{prefix}@gmail.com", $"{prefix}@gmail.com"),
                    new NaiveAutoCompleteOption($"{prefix}@163.com", $"{prefix}@163.com"),
                ];
            });

        ac.Value = "alice";
        ac.Open(window);
        Assert.False(ac.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);

        ac.Value = "alice@";
        ac.Open(window);
        Assert.True(ac.IsOpen);
        Assert.Equal(1, window.OverlayLayer.Count);
        Assert.Equal(2, ac.FilteredOptions.Count);
        Assert.Equal("alice@gmail.com", ac.FilteredOptions[0].Value);

        NaiveAutoCompleteOption? picked = null;
        ac.OptionSelected += opt => picked = opt;
        ac.SelectOption(ac.FilteredOptions[1]);

        Assert.False(ac.IsOpen);
        Assert.Equal(0, window.OverlayLayer.Count);
        Assert.Equal("alice@163.com", ac.Value);
        Assert.Equal("alice@163.com", picked?.Value);

        // Verify ClearAfterSelect clears input text after raising OptionSelected.
        ac.WithClearAfterSelect(true);
        ac.SelectOption(new NaiveAutoCompleteOption("team@naiveui.com", "team@naiveui.com"));
        Assert.Equal(string.Empty, ac.Value);
        Assert.Equal("team@naiveui.com", picked?.Value);
    }

    /// <summary>
    /// Ensures <see cref="NaiveAutoComplete"/> filters grouped options, skips disabled rows during keyboard
    /// navigation, rejects disabled selection, and integrates with <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public void NaiveAutoComplete_GroupedOptionsKeyboardHighlightAndFormValidation()
    {
        NaiveAutoComplete ac = new NaiveAutoComplete("Framework")
            .SetSize(NaiveSize.Small)
            .Round()
            .Loading()
            .SetGroupedOptions([
                new NaiveAutoCompleteGroupOption(
                    "UI",
                    [
                        new NaiveAutoCompleteOption("MewUI.NaiveUI", "MewUI.NaiveUI"),
                        new NaiveAutoCompleteOption("Legacy", "Legacy", Disabled: true),
                        new NaiveAutoCompleteOption("Aprillz.MewUI", "Aprillz.MewUI"),
                    ]
                ),
            ]);

        Assert.Equal(28.0, ac.Height);
        Assert.True(ac.IsRound);
        Assert.True(ac.IsLoading);

        // Initial highlight sits on index 0 ("MewUI.NaiveUI"); MoveHighlight(+1) must skip disabled index 1 ("Legacy").
        Assert.Equal(0, ac.HighlightedOptionIndex);
        ac.MoveHighlight(1);
        Assert.Equal(2, ac.HighlightedOptionIndex);

        // Disabled option cannot be selected.
        ac.SelectOption(ac.FilteredOptions[1]);
        Assert.Equal(string.Empty, ac.Value);

        // Substring filtering narrows grouped results cleanly.
        ac.Value = "naive";
        Assert.Single(ac.FilteredOptions);
        Assert.Equal("MewUI.NaiveUI", ac.FilteredOptions[0].Value);

        // NaiveFormItem sets and clears NaiveAutoComplete.Status on validation.
        NaiveFormItem formItem = new("Framework", ac, required: true, validator: () =>
            string.IsNullOrWhiteSpace(ac.Value) ? "Required" : null
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        ac.Value = string.Empty;
        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, ac.Status);

        ac.Value = "MewUI.NaiveUI";
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, ac.Status);
    }
}
