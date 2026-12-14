using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies Phase 3 advanced data entry controls (<see cref="NaiveRate"/>, <see cref="NaiveTransfer"/>, and <see cref="NaiveDynamicInput"/>).
/// </summary>
public sealed class NaiveDataEntryPhase3Tests
{
    /// <summary>
    /// Ensures <see cref="NaiveRate"/> clamps and quantizes whole and half-star values and notifies listeners.
    /// </summary>
    [Fact]
    public void NaiveRate_QuantizesWholeAndHalfValues()
    {
        double observed = -1;
        NaiveRate rate = new NaiveRate(0, 5).Half();
        rate.ValueChanged += v => observed = v;

        rate.Value = 3.4;
        Assert.Equal(3.5, rate.Value);
        Assert.Equal(3.5, observed);

        rate.Value = 99.0;
        Assert.Equal(5.0, rate.Value);

        rate.AllowHalf = false;
        rate.Value = 2.6;
        Assert.Equal(3.0, rate.Value);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTransfer"/> moves checked items bidirectionally between Source and Target panes.
    /// </summary>
    [Fact]
    public void NaiveTransfer_MovesItemsBetweenSourceAndTarget()
    {
        NaiveTransfer transfer = new NaiveTransfer()
            .Filterable()
            .SetItems(
                [
                    new NaiveTransferItem("1", "Option 1"),
                    new NaiveTransferItem("2", "Option 2"),
                    new NaiveTransferItem("3", "Option 3"),
                ],
                initialTargetKeys: ["3"]
            );

        Assert.Single(transfer.TargetKeys);

        transfer.SetSourceChecked("1", true);
        transfer.MoveCheckedToTarget();
        Assert.Contains("1", transfer.TargetKeys);
        Assert.Contains("3", transfer.TargetKeys);
        Assert.Equal(2, transfer.TargetKeys.Count);

        transfer.SetTargetChecked("3", true);
        transfer.MoveCheckedToSource();
        Assert.Single(transfer.TargetKeys);
        Assert.Contains("1", transfer.TargetKeys);
    }

    /// <summary>
    /// Ensures modernized <see cref="NaiveTransfer"/> supports immediate toggle/remove, select-all/clear,
    /// disabled item protection, independent filters, custom renderers, sizes, and <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public void NaiveTransfer_ModernWebInteractionDisabledProtectionAndFormValidation()
    {
        IReadOnlyCollection<string>? observed = null;
        NaiveTransfer transfer = new NaiveTransfer()
            .SetTitles("Source", "Selected")
            .SetSourceFilterable()
            .SetTargetFilterable()
            .SetSize(NaiveSize.Small)
            .SetHeaderActionTexts("Select All", "Unselect All", "Clear All")
            .SetItems(
                [
                    new NaiveTransferItem("a", "Alpha"),
                    new NaiveTransferItem("b", "Beta"),
                    new NaiveTransferItem("c", "Gamma", Disabled: true),
                ],
                initialTargetKeys: ["c"]
            );
        transfer.TargetKeysChanged += keys => observed = [.. keys];

        Assert.Equal("Source", transfer.SourceTitle);
        Assert.Equal("Selected", transfer.TargetTitle);
        Assert.True(transfer.SourceFilterable);
        Assert.True(transfer.TargetFilterable);
        Assert.Equal(NaiveSize.Small, transfer.TransferSize);

        // ToggleItem adds immediately and ignores disabled items.
        transfer.ToggleItem("a");
        Assert.Contains("a", transfer.TargetKeys);
        Assert.NotNull(observed);
        Assert.Equal(2, transfer.TargetKeys.Count);

        transfer.ToggleItem("c"); // Disabled item cannot be toggled off.
        Assert.Contains("c", transfer.TargetKeys);

        // SelectAll selects all remaining enabled items.
        transfer.SelectAll();
        Assert.Equal(3, transfer.TargetKeys.Count);

        // ClearTarget removes enabled items while preserving disabled items.
        transfer.ClearTarget();
        Assert.Single(transfer.TargetKeys);
        Assert.Contains("c", transfer.TargetKeys);

        // RemoveTargetItem removes an enabled item immediately.
        transfer.ToggleItem("b");
        Assert.Contains("b", transfer.TargetKeys);
        transfer.RemoveTargetItem("b");
        Assert.DoesNotContain("b", transfer.TargetKeys);

        // NaiveFormItem wires validation status onto NaiveTransfer.
        NaiveTransfer requiredTransfer = new NaiveTransfer().SetItems([
            new NaiveTransferItem("k1", "One"),
        ]);
        NaiveFormItem formItem = new("Roles", requiredTransfer, required: true, validator: () =>
            requiredTransfer.TargetKeys.Count > 0 ? null : "Select at least one"
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, requiredTransfer.Status);

        requiredTransfer.ToggleItem("k1");
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, requiredTransfer.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveDynamicInput"/> respects MinCount and MaxCount while adding and removing entries.
    /// </summary>
    [Fact]
    public void NaiveDynamicInput_EnforcesMinAndMaxBounds()
    {
        NaiveDynamicInput dynamicInput = new NaiveDynamicInput
        {
            MinCount = 1,
            MaxCount = 3,
        }.SetValues(["Alpha", "Beta"]);

        dynamicInput.AddItem("Gamma");
        Assert.Equal(3, dynamicInput.Values.Count);

        // Exceeding MaxCount is ignored.
        dynamicInput.AddItem("Delta");
        Assert.Equal(3, dynamicInput.Values.Count);

        dynamicInput.RemoveItemAt(0);
        dynamicInput.RemoveItemAt(0);
        Assert.Single(dynamicInput.Values);

        // Removing below MinCount is ignored.
        dynamicInput.RemoveItemAt(0);
        Assert.Single(dynamicInput.Values);
    }

    /// <summary>
    /// Ensures <see cref="NaiveDynamicInput"/> supports Pair preset, sorting, OnCreate/OnRemove hooks,
    /// generic <see cref="NaiveDynamicInput{TItem}"/> custom models, and <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public void NaiveDynamicInput_PairPresetSortingGenericAndFormValidation()
    {
        // Pair preset with OnCreatePair, sorting, and OnRemove guard.
        NaiveDynamicInput pairInput = new NaiveDynamicInput(NaiveDynamicInputPreset.Pair)
            .ShowSortButtons()
            .SetOnCreatePair(idx => new NaiveDynamicInputPair($"KEY_{idx}", $"VAL_{idx}"))
            .SetOnRemove(idx => idx != 0)
            .SetPairs([
                new NaiveDynamicInputPair("HOST", "localhost"),
                new NaiveDynamicInputPair("PORT", "8080"),
            ]);

        Assert.Equal(NaiveDynamicInputPreset.Pair, pairInput.Preset);
        Assert.Equal(2, pairInput.Pairs.Count);

        pairInput.CreateAt();
        Assert.Equal(3, pairInput.Pairs.Count);
        Assert.Equal("KEY_2", pairInput.Pairs[2].Key);

        pairInput.MoveUp(2);
        Assert.Equal("KEY_2", pairInput.Pairs[1].Key);
        Assert.Equal("PORT", pairInput.Pairs[2].Key);

        pairInput.MoveDown(0);
        Assert.Equal("HOST", pairInput.Pairs[1].Key);

        // Guard prevents removing row 0.
        pairInput.RemoveItemAt(0);
        Assert.Equal(3, pairInput.Pairs.Count);

        pairInput.RemoveItemAt(2);
        Assert.Equal(2, pairInput.Pairs.Count);

        // Strongly typed generic NaiveDynamicInput<TItem>.
        NaiveDynamicInput<int> genericInput = new NaiveDynamicInput<int>()
            .SetRange(0, 4)
            .ShowSortButtons()
            .SetOnCreate(idx => (idx + 1) * 10)
            .SetItems([10, 20]);

        genericInput.CreateItemAt();
        Assert.Equal([10, 20, 30], genericInput.Items);
        genericInput.MoveUp(2);
        Assert.Equal([10, 30, 20], genericInput.Items);
        genericInput.RemoveItemAt(1);
        Assert.Equal([10, 20], genericInput.Items);

        // NaiveFormItem wires validation status onto NaiveDynamicInput.
        NaiveDynamicInput validated = new();
        NaiveFormItem formItem = new("Endpoints", validated, required: true, validator: () =>
            validated.Count > 0 ? null : "Add at least one endpoint"
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, validated.Status);

        validated.AddItem("https://api.example.com");
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, validated.Status);
    }

    /// <summary>
    /// Ensures <see cref="NaiveDynamicTags"/> manages tags, respects <see cref="NaiveDynamicTags.Max"/>,
    /// <see cref="NaiveDynamicTags.AllowDuplicates"/>, <see cref="NaiveDynamicTags.OnCreate"/>, inline editing state,
    /// disabled state, and <see cref="NaiveForm"/> validation.
    /// </summary>
    [Fact]
    public void NaiveDynamicTags_ManagesTagsConstraintsHooksAndFormValidation()
    {
        string? lastAdded = null;
        string? lastRemoved = null;
        int lastRemovedIdx = -1;

        NaiveDynamicTags dynamicTags = new NaiveDynamicTags(["Teacher", "Programmer"])
            .SetType(NaiveStatus.Success)
            .SetSize(NaiveSize.Small)
            .Round()
            .SetMax(3)
            .SetAllowDuplicates(false)
            .SetOnCreate(raw => raw.StartsWith('!') ? null : raw.ToUpperInvariant());

        dynamicTags.TagAdded += t => lastAdded = t;
        dynamicTags.TagRemoved += (t, i) =>
        {
            lastRemoved = t;
            lastRemovedIdx = i;
        };

        Assert.Equal(["Teacher", "Programmer"], dynamicTags.Tags);

        // Rejected by OnCreate returning null.
        Assert.False(dynamicTags.AddTag("!blocked"));
        Assert.Equal(2, dynamicTags.Tags.Count);

        // Transformed by OnCreate and appended.
        Assert.True(dynamicTags.AddTag("  designer  "));
        Assert.Equal("DESIGNER", lastAdded);
        Assert.Equal(3, dynamicTags.Tags.Count);

        // Max = 3 blocks further additions and activating inline input.
        Assert.False(dynamicTags.AddTag("extra"));
        dynamicTags.ActivateInput();
        Assert.False(dynamicTags.IsEditing);

        // Remove by value and verify duplicate prevention.
        Assert.True(dynamicTags.RemoveTag("DESIGNER"));
        Assert.Equal("DESIGNER", lastRemoved);
        Assert.Equal(2, lastRemovedIdx);

        Assert.False(dynamicTags.AddTag("teacher") && dynamicTags.AddTag("TEACHER"));
        Assert.Equal(3, dynamicTags.Tags.Count);

        // Remove and test ActivateInput / DeactivateInput lifecycle.
        Assert.True(dynamicTags.RemoveTagAt(0));
        dynamicTags.ActivateInput();
        Assert.True(dynamicTags.IsEditing);
        dynamicTags.DeactivateInput();
        Assert.False(dynamicTags.IsEditing);

        // Disabled blocks add and remove.
        dynamicTags.Disabled();
        Assert.False(dynamicTags.AddTag("ignored"));
        Assert.False(dynamicTags.RemoveTagAt(0));

        // NaiveFormItem wires validation status onto NaiveDynamicTags.
        NaiveDynamicTags validated = new();
        NaiveFormItem formItem = new("Keywords", validated, required: true, validator: () =>
            validated.Tags.Count > 0 ? null : "Add at least one tag"
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, validated.Status);

        Assert.True(validated.AddTag("mewui"));
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, validated.Status);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveTransfer.SetTargetKeys"/> respects order-only changes, skips duplicate same-order
    /// notifications, emits defensive snapshots in <see cref="NaiveTransfer.TargetKeysChanged"/>, and preserves
    /// first-item-wins semantics when duplicate keys exist.
    /// </summary>
    [Fact]
    public void NaiveTransfer_SetTargetKeys_PreservesOrderChangesAndDefensiveSnapshots()
    {
        NaiveTransfer transfer = new NaiveTransfer().SetItems(
            [
                new NaiveTransferItem("a", "First A"),
                new NaiveTransferItem("a", "Duplicate A"),
                new NaiveTransferItem("b", "Item B"),
            ],
            ["a", "b"]
        );

        List<string[]> notifications = [];
        transfer.TargetKeysChanged += keys => notifications.Add([.. keys]);

        // Reordering ["a", "b"] -> ["b", "a"] must update order and raise TargetKeysChanged once.
        transfer.SetTargetKeys(["b", "a"]);
        Assert.Equal(["b", "a"], transfer.TargetKeys);
        Assert.Single(notifications);
        Assert.Equal(["b", "a"], notifications[0]);

        // Repeating the exact same order (even with duplicates) must not re-notify.
        transfer.SetTargetKeys(["b", "a", "b"]);
        Assert.Single(notifications);

        // Subsequent mutations must not mutate previously captured event payload snapshots.
        IReadOnlyCollection<string>? rawEventArg = null;
        transfer.TargetKeysChanged += keys => rawEventArg ??= keys;
        transfer.SetTargetKeys(["a"]);
        Assert.NotNull(rawEventArg);
        transfer.SetTargetKeys(["b"]);
        Assert.Equal(["a"], rawEventArg);
    }
}
