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
    /// Ensures <see cref="NaiveCascader"/> supports multiple selection with cascading tri-state check strategies
    /// (<c>Child</c>, <c>Parent</c>, <c>All</c>), non-cascading independent checks, <c>ShowPath</c>, filtering,
    /// remote lazy loading, and <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public async Task NaiveCascader_MultipleStrategiesFilteringRemoteAndFormValidation()
    {
        NaiveCascaderOption hz = new("hz", "Hangzhou");
        NaiveCascaderOption nb = new("nb", "Ningbo");
        NaiveCascaderOption zj = new("zj", "Zhejiang", [hz, nb]);
        NaiveCascaderOption cn = new("cn", "China", [zj]);

        // ShowPath and Separator formatting in single mode.
        NaiveCascader single = new NaiveCascader().SetSeparator(" > ").SetOptions([cn]);
        Assert.True(single.SelectByValue("hz"));
        Assert.Equal("China > Zhejiang > Hangzhou", single.GetDisplayText());
        single.SetShowPath(false);
        Assert.Equal("Hangzhou", single.GetDisplayText());

        // Path filtering matches leaf paths by default and includes parents under CheckStrategy.All.
        Assert.Single(single.FilterOptionPaths("hang"));
        single.SetCheckStrategy(NaiveCascaderCheckStrategy.All);
        Assert.Equal(3, single.FilterOptionPaths("zhe").Count);

        // Multiple mode with Cascade = true and CheckStrategy switching.
        NaiveCascader multi = new NaiveCascader()
            .Multiple()
            .SetCascade(true)
            .SetCheckStrategy(NaiveCascaderCheckStrategy.Child)
            .SetMaxTagCount(2)
            .SetOptions([cn])
            .SelectValues(["hz"]);

        Assert.Equal(["hz"], multi.SelectedValues);

        // Checking both leaves checks Zhejiang and China; Parent collapses to "cn", Child keeps ["hz", "nb"].
        multi.SelectValues(["hz", "nb"]);
        Assert.Equal(["hz", "nb"], multi.SelectedValues);

        multi.SetCheckStrategy(NaiveCascaderCheckStrategy.Parent);
        Assert.Equal(["cn"], multi.SelectedValues);

        multi.SetCheckStrategy(NaiveCascaderCheckStrategy.All);
        Assert.Equal(["cn", "zj", "hz", "nb"], multi.SelectedValues);

        // Non-cascading mode checks parents independently without selecting children.
        multi.SetCascade(false).SelectValues(["zj"]);
        Assert.Equal(["zj"], multi.SelectedValues);

        // Remote lazy-loadable node expands and populates children via OnLoad.
        NaiveCascaderOption lazyRoot = new("asia", "Asia", isLeaf: false);
        Assert.True(lazyRoot.CanExpand);
        Assert.False(lazyRoot.HasChildren);

        NaiveCascader remote = new NaiveCascader()
            .SetOptions([lazyRoot])
            .Remote(async node =>
            {
                await Task.Yield();
                node.SetChildren([new NaiveCascaderOption("tokyo", "Tokyo", isLeaf: true)]);
            });
        await remote.LoadNodeAsync(lazyRoot);
        Assert.True(lazyRoot.HasChildren);
        Assert.Single(lazyRoot.Children);
        Assert.Equal("tokyo", lazyRoot.Children[0].Value);

        // NaiveFormItem applies and clears NaiveCascader.Status automatically.
        NaiveCascader validated = new NaiveCascader().SetOptions([cn]);
        NaiveFormItem formItem = new("Region", validated, required: true, validator: () =>
            string.IsNullOrEmpty(validated.SelectedValue) ? "Region is required" : null
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, validated.Status);

        validated.SelectByValue("hz");
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, validated.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveUpload"/> enforces MaxFiles limits and supports file removal.
    /// </summary>
    [Fact]
    public void NaiveUpload_AddsAndRemovesFilesWithinMaxLimit()
    {
        NaiveUpload upload = new NaiveUpload { MaxFiles = 2 }.Dragger();
        upload.AddFilePaths([
            Path.Combine("docs", "a.pdf"),
            Path.Combine("docs", "b.pdf"),
            Path.Combine("docs", "c.pdf"),
        ]);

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
