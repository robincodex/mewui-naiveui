using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveTreeSelect"/> single/multiple selection, tri-state cascading checkboxes,
/// check strategies, path formatting, filtering, async lazy loading, click overrides, reusable popup slots,
/// and <see cref="NaiveForm"/> / <see cref="NaiveInputGroup"/> integration.
/// </summary>
public sealed class NaiveTreeSelectTests
{
    /// <summary>
    /// Ensures single-node selection, <see cref="NaiveTreeSelect.ShowPath"/>, <see cref="NaiveTreeSelect.FormatLabel"/>,
    /// disabled node rejection, and <see cref="NaiveTreeSelect.Clear"/> work accurately.
    /// </summary>
    [Fact]
    public void SingleSelection_ShowPathFormatDisabledAndClear()
    {
        string? observedKey = null;
        string? observedLabel = null;
        bool cleared = false;

        List<NaiveTreeSelectOption> tree = BuildSampleTree();
        NaiveTreeSelect ts = new NaiveTreeSelect("Pick node")
            .SetOptions(tree)
            .Clearable()
            .WithShowPath(true)
            .SetSeparator(" > ");

        ts.ValueChanged += (k, opt) =>
        {
            observedKey = k;
            observedLabel = opt?.Label;
        };
        ts.Cleared += () => cleared = true;

        NaiveTreeSelectOption leaf = tree[0].Children[0].Children[0];
        ts.SelectNode(leaf);
        Assert.Equal("leaf-1", ts.Value);
        Assert.Equal("leaf-1", observedKey);
        Assert.Equal("Leaf One", observedLabel);
        Assert.Equal("Root A > Branch A1 > Leaf One", ts.GetDisplayLabel(leaf));

        // Disabled node is ignored by SelectNode.
        NaiveTreeSelectOption disabledLeaf = tree[0].Children[0].Children[2];
        ts.SelectNode(disabledLeaf);
        Assert.Equal("leaf-1", ts.Value);

        // Custom FormatLabel applies across path segments.
        ts.SetFormatLabel(o => $"[{o.Label}]");
        Assert.Equal("[Root A] > [Branch A1] > [Leaf One]", ts.GetDisplayLabel(leaf));

        ts.Clear();
        Assert.Null(ts.Value);
        Assert.Null(ts.SelectedOption);
        Assert.True(cleared);
    }

    /// <summary>
    /// Ensures checkable cascading propagates downward and upward, computes indeterminate parent state,
    /// and honors <see cref="NaiveTreeSelectCheckStrategy.All"/>, <see cref="NaiveTreeSelectCheckStrategy.Parent"/>,
    /// and <see cref="NaiveTreeSelectCheckStrategy.Child"/>.
    /// </summary>
    [Fact]
    public void CheckableCascadeAndCheckStrategies_WorkCorrectly()
    {
        List<NaiveTreeSelectOption> tree = BuildSampleTree();
        NaiveTreeSelectOption rootA = tree[0];
        NaiveTreeSelectOption branchA1 = rootA.Children[0];
        NaiveTreeSelectOption leaf1 = branchA1.Children[0];
        NaiveTreeSelectOption leaf2 = branchA1.Children[1];

        IReadOnlyList<string>? lastValues = null;
        NaiveTreeSelect ts = new NaiveTreeSelect()
            .SetOptions(tree)
            .Multiple()
            .Checkable()
            .Cascade();
        ts.ValuesChanged += (vals, _) => lastValues = vals;

        // Checking one enabled leaf marks branchA1 and rootA indeterminate.
        ts.ToggleCheck(leaf1);
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Checked, ts.ComputeNodeCheckState(leaf1));
        Assert.Equal(
            NaiveTreeSelect.TreeCheckState.Indeterminate,
            ts.ComputeNodeCheckState(branchA1)
        );
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Indeterminate, ts.ComputeNodeCheckState(rootA));
        Assert.Equal(["leaf-1"], ts.Values);
        Assert.Equal(["leaf-1"], lastValues);

        // Checking the remaining enabled leaf completes branchA1 (disabled leaf-3 is skipped) and rootA.
        ts.ToggleCheck(leaf2);
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Checked, ts.ComputeNodeCheckState(branchA1));
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Checked, ts.ComputeNodeCheckState(rootA));

        // All strategy emits root, branch, and both checked leaves.
        ts.CheckStrategy = NaiveTreeSelectCheckStrategy.All;
        Assert.Equal(["root-a", "branch-a1", "leaf-1", "leaf-2"], ts.Values);

        // Parent strategy collapses to the highest fully checked ancestor.
        ts.CheckStrategy = NaiveTreeSelectCheckStrategy.Parent;
        Assert.Equal(["root-a"], ts.Values);

        // Child strategy emits only checked leaf nodes.
        ts.CheckStrategy = NaiveTreeSelectCheckStrategy.Child;
        Assert.Equal(["leaf-1", "leaf-2"], ts.Values);

        // Removing root-a via tag close cascades uncheck across its subtree.
        ts.RemoveValue("root-a");
        Assert.Empty(ts.Values);
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Unchecked, ts.ComputeNodeCheckState(leaf1));
    }

    /// <summary>
    /// Ensures tree filtering matches deep descendants, auto-expands ancestor branches, and respects custom filters.
    /// </summary>
    [Fact]
    public void Filtering_MatchesDeepLeavesAndCustomPredicates()
    {
        List<NaiveTreeSelectOption> tree = BuildSampleTree();
        NaiveTreeSelect ts = new NaiveTreeSelect().SetOptions(tree).Filterable();

        // Initially collapsed: only root nodes are visible.
        IReadOnlyList<NaiveTreeSelectOption> initial = ts.GetVisibleOptions();
        Assert.Equal(["root-a", "root-b"], initial.Select(o => o.Key).ToArray());

        // Filtering for "Leaf Two" includes its ancestor chain and auto-expands them.
        IReadOnlyList<NaiveTreeSelectOption> filtered = ts.GetVisibleOptions("Leaf Two");
        Assert.Equal(["root-a", "branch-a1", "leaf-2"], filtered.Select(o => o.Key).ToArray());

        // Custom filter predicate matches by Key.
        ts.SetFilter((q, opt) => opt.Key.Contains(q, StringComparison.OrdinalIgnoreCase));
        IReadOnlyList<NaiveTreeSelectOption> keyFiltered = ts.GetVisibleOptions("b1");
        Assert.Equal(["root-b", "leaf-b1"], keyFiltered.Select(o => o.Key).ToArray());
    }

    /// <summary>
    /// Ensures asynchronous <see cref="NaiveTreeSelect.OnLoad"/> populates lazy children, expands the node,
    /// and propagates parent check state when <see cref="NaiveTreeSelect.AllowCheckingNotLoaded"/> is enabled.
    /// </summary>
    [Fact]
    public void AsyncOnLoad_LoadsChildrenExpandsAndPropagatesCascade()
    {
        NaiveTreeSelectOption lazyRoot = new("lazy-1", "Lazy Branch", isLeaf: false);
        bool loadInvoked = false;

        NaiveTreeSelect ts = new NaiveTreeSelect()
            .SetOptions([lazyRoot])
            .Multiple()
            .Checkable()
            .Cascade()
            .WithAllowCheckingNotLoaded(true)
            .SetOnLoad(node =>
            {
                loadInvoked = true;
                node.SetChildren([
                    new NaiveTreeSelectOption("lazy-c1", "Loaded Child 1"),
                    new NaiveTreeSelectOption("lazy-c2", "Loaded Child 2"),
                ]);
                return Task.CompletedTask;
            });

        // Pre-check unloaded lazy parent.
        ts.ToggleCheck(lazyRoot);
        Assert.Equal(["lazy-1"], ts.Values);

        // Expanding triggers OnLoad synchronously for completed task, expands, and cascades to loaded children.
        ts.ToggleExpand(lazyRoot);
        Assert.True(loadInvoked);
        Assert.True(lazyRoot.HasChildren);
        Assert.Contains("lazy-1", ts.ExpandedKeys);
        Assert.Equal(["lazy-1", "lazy-c1", "lazy-c2"], ts.Values);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTreeSelect.OverrideNodeClickBehavior"/> customizes row clicks cleanly.
    /// </summary>
    [Fact]
    public void OverrideNodeClickBehavior_ExpandsBranchesAndSelectsLeaves()
    {
        List<NaiveTreeSelectOption> tree = BuildSampleTree();
        NaiveTreeSelect ts = new NaiveTreeSelect()
            .SetOptions(tree)
            .SetOverrideNodeClickBehavior(opt =>
                opt.CanExpand
                    ? NaiveTreeSelectNodeClickAction.ToggleExpand
                    : NaiveTreeSelectNodeClickAction.ToggleSelect
            );

        // Clicking a parent branch expands it instead of selecting it.
        ts.HandleNodeRowClick(tree[0]);
        Assert.Null(ts.Value);
        Assert.Contains("root-a", ts.ExpandedKeys);

        // Clicking a leaf node selects it.
        NaiveTreeSelectOption leaf = tree[1].Children[0];
        ts.HandleNodeRowClick(leaf);
        Assert.Equal("leaf-b1", ts.Value);
    }

    /// <summary>
    /// Ensures opening, closing, and reopening with reusable <c>#header</c>, <c>#action</c>, and <c>#empty</c>
    /// slot elements detaches cleanly without stale-parent exceptions.
    /// </summary>
    [Fact]
    public void OverlayLifecycle_ReusableSlotsSurviveReopen()
    {
        Window window = new();
        NaiveText header = new("Tree Header");
        NaiveButton action = new("Clear All");
        NaiveText empty = new("Nothing here");

        int openCount = 0;
        int closeCount = 0;

        NaiveTreeSelect ts = new NaiveTreeSelect()
            .SetOptions([])
            .SetHeader(header)
            .SetAction(action)
            .SetEmpty(empty);
        ts.ShowChanged += open =>
        {
            if (open)
            {
                openCount++;
            }
            else
            {
                closeCount++;
            }
        };

        ts.Open(window);
        Assert.True(ts.IsOpen);
        ts.Close();
        Assert.False(ts.IsOpen);

        // Reopen with non-empty options reuses header/action cleanly.
        ts.SetOptions(BuildSampleTree());
        ts.Open(window);
        Assert.True(ts.IsOpen);
        ts.Close();
        Assert.False(ts.IsOpen);

        Assert.Equal(2, openCount);
        Assert.Equal(2, closeCount);
    }

    /// <summary>
    /// Ensures <see cref="NaiveFormItem"/> propagates validation status and <see cref="NaiveInputGroup"/>
    /// / <see cref="NaiveGroupElevationStackPanel"/> integrate <see cref="NaiveTreeSelect"/> cleanly.
    /// </summary>
    [Fact]
    public void FormValidationAndInputGroupElevationIntegration()
    {
        Window window = new();
        NaiveTreeSelect ts = new NaiveTreeSelect().SetOptions(BuildSampleTree());
        NaiveFormItem item = new("Department", ts, required: true, validator: () =>
            ts.Value is null ? "Please select a department" : null
        );
        NaiveForm form = new NaiveForm().AddItem(item);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, ts.Status);
        Assert.Equal(
            NaiveGroupElevationStackPanel.StatusTier,
            NaiveGroupElevationStackPanel.GetElevationTier(ts)
        );

        ts.Open(window);
        Assert.Equal(
            NaiveGroupElevationStackPanel.ActiveTier,
            NaiveGroupElevationStackPanel.GetElevationTier(ts)
        );
        ts.Close();

        ts.Value = "leaf-b1";
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, ts.Status);

        NaiveInputGroup group = new NaiveInputGroup()
            .Size(NaiveSize.Small)
            .Add(new NaiveInputGroupLabel("Node"))
            .Add(ts)
            .Add(new NaiveButton("Go"));
        Assert.Equal(NaiveSize.Small, ts.TreeSelectSize);
        Assert.Equal(NaiveSize.Small, group.GroupSize);
    }

    /// <summary>
    /// Creates a reusable 3-level sample tree with an enabled branch, disabled leaf, and second root branch.
    /// </summary>
    /// <returns>
    /// Root option list.
    /// </returns>
    private static List<NaiveTreeSelectOption> BuildSampleTree() =>
        [
            new NaiveTreeSelectOption(
                "root-a",
                "Root A",
                [
                    new NaiveTreeSelectOption(
                        "branch-a1",
                        "Branch A1",
                        [
                            new NaiveTreeSelectOption("leaf-1", "Leaf One"),
                            new NaiveTreeSelectOption("leaf-2", "Leaf Two"),
                            new NaiveTreeSelectOption("leaf-3", "Leaf Disabled", disabled: true),
                        ]
                    ),
                ]
            ),
            new NaiveTreeSelectOption(
                "root-b",
                "Root B",
                [new NaiveTreeSelectOption("leaf-b1", "Branch B Leaf")]
            ),
        ];
}
