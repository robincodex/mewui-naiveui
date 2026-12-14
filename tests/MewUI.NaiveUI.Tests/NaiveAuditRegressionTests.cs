using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Regression tests verifying lifecycle, overlay detachment, layout invalidation, and headless safety fixes
/// discovered during the repository-wide audit.
/// </summary>
public class NaiveAuditRegressionTests
{
    /// <summary>
    /// Verifies that <see cref="NaivePopover"/> detaches reusable custom <see cref="NaivePopover.PopoverContent"/>
    /// on close so reopening never throws or retains a stale visual parent.
    /// </summary>
    [Fact]
    public void NaivePopover_ReopenWithCustomContent_DetachesCleanly()
    {
        Window window = new();
        StackPanel customBody = new();
        NaivePopover popover = new(new NaiveButton("Open"), "Fallback")
        {
            PopoverContent = customBody,
        };

        popover.Open(window);
        Assert.True(popover.IsOpen);
        Assert.NotNull(customBody.Parent);

        popover.Close();
        Assert.False(popover.IsOpen);
        Assert.Null(customBody.Parent);

        // Reopen with the exact same custom element.
        popover.Open(window);
        Assert.True(popover.IsOpen);
        popover.Close();
        Assert.Null(customBody.Parent);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveDropdownMenuList"/> measures safely in headless tests without a graphics backend.
    /// </summary>
    [Fact]
    public void NaiveDropdown_MeasureAndLifecycle_AreHeadlessSafe()
    {
        Window window = new();
        NaiveDropdown dropdown = new NaiveDropdown(new NaiveButton("Menu"))
            .AddOption("edit", "Edit Item", NaiveIconKind.Info)
            .AddDivider()
            .AddOption("delete", "Delete Item", NaiveIconKind.Close);

        dropdown.Open(window);
        Assert.True(dropdown.IsOpen);
        dropdown.Close();
        Assert.False(dropdown.IsOpen);

        NaiveDropdownMenuList menuList = new(dropdown.Options, _ => { });
        menuList.Measure(new Size(300.0, 300.0));
        Assert.True(menuList.DesiredSize.Width >= 148.0);
        Assert.Equal(34.0 * 2 + 9.0, menuList.DesiredSize.Height);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveTree"/> updates measured height when nodes are expanded, toggled, or collapsed.
    /// </summary>
    [Fact]
    public void NaiveTree_ExpandAndCollapse_InvalidateAndUpdateMeasure()
    {
        NaiveTree tree = new NaiveTree().SetNodes([
            new NaiveTreeNode(
                "root",
                "Root",
                [new NaiveTreeNode("c1", "Child 1"), new NaiveTreeNode("c2", "Child 2")]
            ),
        ]);

        tree.Measure(new Size(260.0, 400.0));
        double collapsedH = tree.DesiredSize.Height;

        tree.ExpandAll();
        tree.Measure(new Size(260.0, 400.0));
        double expandedH = tree.DesiredSize.Height;

        Assert.True(expandedH > collapsedH);
        Assert.Equal(28.0 * 3, expandedH);

        tree.CollapseAll();
        tree.Measure(new Size(260.0, 400.0));
        Assert.Equal(collapsedH, tree.DesiredSize.Height);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveDataTable{TItem}"/> updates measured height when items or <see cref="NaiveDataTable{TItem}.TableSize"/> change.
    /// </summary>
    [Fact]
    public void NaiveDataTable_SetItemsAndTableSize_UpdateMeasure()
    {
        NaiveDataTable<string> table = new NaiveDataTable<string>()
            .AddColumn(new NaiveTableColumn<string>("name", "Name", s => s))
            .SetItems(["A", "B"]);

        table.Measure(new Size(400.0, 600.0));
        double hTwoMedium = table.DesiredSize.Height;

        table.SetItems(["A", "B", "C", "D"]);
        table.Measure(new Size(400.0, 600.0));
        double hFourMedium = table.DesiredSize.Height;
        Assert.True(hFourMedium > hTwoMedium);

        table.SetSize(NaiveSize.Small);
        table.Measure(new Size(400.0, 600.0));
        Assert.True(table.DesiredSize.Height < hFourMedium);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveMessageService"/> and <see cref="NaiveNotificationService"/> handle duplicate
    /// close calls and immediate window-close cleanup cleanly.
    /// </summary>
    [Fact]
    public void NaiveMessageAndNotification_DuplicateCloseAndImmediateClear_AreSafe()
    {
        Window window = new();
        NaiveMessageService msgService = NaiveMessage.GetService(window);
        NaiveMessageHandle msgHandle = msgService.Show(
            new NaiveMessageOptions { Content = "Hello", DurationMs = 0 }
        );
        Assert.Equal(1, msgService.ActiveCount);

        // Duplicate close must be a safe no-op.
        msgHandle.Close();
        msgHandle.Close();
        Assert.Equal(0, msgService.ActiveCount);

        msgService.Show(new NaiveMessageOptions { Content = "Pending", DurationMs = 0 });
        msgService.ClearAllImmediate();
        Assert.Equal(0, msgService.ActiveCount);

        NaiveNotificationService notifService = NaiveNotification.GetService(window);
        NaiveNotificationHandle notifHandle = notifService.Show(
            new NaiveNotificationOptions
            {
                Title = "Notice",
                Content = "Body",
                DurationMs = 0,
            }
        );
        Assert.Equal(1, notifService.ActiveCount);
        notifHandle.Close();
        notifHandle.Close();
        Assert.Equal(0, notifService.ActiveCount);

        notifService.Show(
            new NaiveNotificationOptions
            {
                Title = "Pending",
                Content = "Body",
                DurationMs = 0,
            }
        );
        notifService.ClearAllImmediate();
        Assert.Equal(0, notifService.ActiveCount);
    }

    /// <summary>
    /// Verifies that collection setters across NaiveUI controls materialize incoming sequences before mutating
    /// backing lists so direct self-writeback, deferred LINQ queries, and mid-enumeration exceptions never lose data.
    /// </summary>
    [Fact]
    public void CollectionSetters_SelfWritebackDeferredLinqAndExceptions_PreserveState()
    {
        // NaiveDynamicTags: deferred LINQ query over own Tags property + exception safety.
        NaiveDynamicTags tags = new NaiveDynamicTags().SetTags(["a", "b", "c"]);
        tags.SetTags(tags.Tags.Where(x => x != "b"));
        Assert.Equal(["a", "c"], tags.Tags);

        static IEnumerable<string> ThrowingStrings()
        {
            yield return "ok";
            throw new InvalidOperationException("Enumeration failed");
        }

        Assert.Throws<InvalidOperationException>(() => tags.SetTags(ThrowingStrings()));
        Assert.Equal(["a", "c"], tags.Tags);

        // NaiveDynamicInput & NaiveDynamicInput<TItem>.
        NaiveDynamicInput dynInput = new NaiveDynamicInput().SetValues(["x", "y"]);
        dynInput.SetValues(dynInput.Values.Where(v => v != "y"));
        Assert.Equal(["x"], dynInput.Values);

        NaiveDynamicInput<int> genericDyn = new NaiveDynamicInput<int>().SetItems([1, 2, 3]);
        genericDyn.SetItems(genericDyn.Items.Where(i => i % 2 == 1));
        Assert.Equal([1, 3], genericDyn.Items);

        // NaiveTransfer.
        NaiveTransfer transfer = new NaiveTransfer().SetItems(
            [new NaiveTransferItem("a", "A"), new NaiveTransferItem("b", "B")],
            ["a"]
        );
        transfer.SetItems(transfer.Items, transfer.TargetKeys);
        Assert.Equal(2, transfer.Items.Count);
        Assert.Equal(["a"], transfer.TargetKeys);

        // NaiveSelect & NaiveTreeSelect.
        NaiveSelect select = new NaiveSelect().SetOptions([
            new NaiveSelectOption("1", "One"),
            new NaiveSelectOption("2", "Two"),
        ]);
        select.SetOptions(select.Options.Where(o => o.Value == "One"));
        Assert.Single(select.Options);

        NaiveTreeSelect treeSelect = new NaiveTreeSelect().SetOptions([
            new NaiveTreeSelectOption("1", "One"),
            new NaiveTreeSelectOption("2", "Two"),
        ]);
        treeSelect.SetOptions(treeSelect.Options);
        Assert.Equal(2, treeSelect.Options.Count);

        // NaiveMenu, NaiveCascader, NaivePopselect, NaiveBreadcrumb, NaiveTree, NaiveDatePicker, NaiveCarousel.
        NaiveMenu menu = new NaiveMenu().SetOptions([new NaiveMenuOption("m1", "M1")]);
        menu.SetOptions(menu.Options);
        Assert.Single(menu.Options);

        NaiveCascader cascader = new NaiveCascader().SetOptions([
            new NaiveCascaderOption("c1", "C1"),
        ]);
        cascader.SetOptions(cascader.Options);
        Assert.Single(cascader.Options);

        NaivePopselect pop = new NaivePopselect()
            .SetOptions([new NaiveSelectOption("p1", "P1")])
            .SetSelectedValues(["p1"]);
        pop.SetOptions(pop.Options);
        pop.SetSelectedValues(pop.SelectedValues);
        Assert.Single(pop.Options);
        Assert.Equal(["p1"], pop.SelectedValues);

        NaiveBreadcrumb breadcrumb = new NaiveBreadcrumb().SetItems([
            new NaiveBreadcrumbItem("Home"),
        ]);
        breadcrumb.SetItems(breadcrumb.Items);
        Assert.Single(breadcrumb.Items);

        NaiveTree tree = new NaiveTree().SetNodes([new NaiveTreeNode("n1", "N1")]);
        tree.SetNodes(tree.Nodes);
        Assert.Single(tree.Nodes);

        NaiveDatePicker picker = new NaiveDatePicker().SetShortcuts([
            NaiveDateShortcut.ForDate("Today", () => DateTime.Today),
        ]);
        picker.SetShortcuts(picker.Shortcuts);
        Assert.Single(picker.Shortcuts);

        NaiveCarousel carousel = new NaiveCarousel().SetSlides([new NaiveDivider()]);
        carousel.SetSlides(carousel.Slides);
        Assert.Single(carousel.Slides);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveTimeline.AddItem"/> invalidates layout measure so subsequent
    /// <see cref="UIElement.Measure"/> calls grow <see cref="UIElement.DesiredSize"/> rather than returning a cached height.
    /// </summary>
    [Fact]
    public void NaiveTimeline_AddItem_InvalidatesMeasureAndUpdatesDesiredHeight()
    {
        NaiveTimeline timeline = new NaiveTimeline().AddItem("Step 1");
        Size constraint = new(360.0, 2000.0);

        timeline.Measure(constraint);
        double heightWithOne = timeline.DesiredSize.Height;

        timeline.AddItem("Step 2").AddItem("Step 3");
        timeline.Measure(constraint);
        double heightWithThree = timeline.DesiredSize.Height;

        Assert.True(heightWithThree > heightWithOne);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveSteps"/> invalidates layout measure when orientation, step size, or step count changes.
    /// </summary>
    [Fact]
    public void NaiveSteps_LayoutMutations_InvalidateMeasureAndUpdateDesiredSize()
    {
        NaiveSteps steps = new NaiveSteps().AddStep("One", "First").AddStep("Two", "Second");
        Size constraint = new(480.0, 2000.0);

        steps.Measure(constraint);
        double horizontalHeight = steps.DesiredSize.Height;

        steps.Orientation = Orientation.Vertical;
        steps.Measure(constraint);
        double verticalHeightTwo = steps.DesiredSize.Height;
        Assert.True(verticalHeightTwo > horizontalHeight);

        steps.AddStep("Three", "Third");
        steps.Measure(constraint);
        double verticalHeightThree = steps.DesiredSize.Height;
        Assert.True(verticalHeightThree > verticalHeightTwo);
    }

    /// <summary>
    /// Verifies that closing the host <see cref="Window"/> resolves pending overlay modal and drawer tasks
    /// and removes their overlay hosts cleanly instead of hanging callers indefinitely.
    /// </summary>
    [Fact]
    public async Task NaiveModalAndDrawer_WhenOwnerWindowCloses_ResolvePendingTasks()
    {
        Window modalOwner = new();
        Task<bool> modalTask = NaiveModal.ShowAsync(
            modalOwner,
            new NaiveModalOptions
            {
                Title = "Confirm",
                Message = "Pending modal",
                Mode = NaiveModalMode.Overlay,
            }
        );
        Assert.False(modalTask.IsCompleted);

        modalOwner.Close();
        bool accepted = await modalTask.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.False(accepted);

        Window drawerOwner = new();
        NaiveDrawerHandle drawerHandle = NaiveDrawer.Show(
            drawerOwner,
            new NaiveDrawerOptions { Title = "Drawer", Size = 320.0 }
        );
        Assert.False(drawerHandle.ClosedTask.IsCompleted);

        drawerOwner.Close();
        await drawerHandle.ClosedTask.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(drawerHandle.ClosedTask.IsCompletedSuccessfully);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveTreeSelect"/> preserves cascade tri-state accuracy (unchecked, indeterminate, checked)
    /// across mutations and handles large multi-selection sets without O(K * N) key lookup regressions.
    /// </summary>
    [Fact]
    public void NaiveTreeSelect_CascadeIndeterminateAndLargeSetValues_RemainAccurate()
    {
        NaiveTreeSelectOption leafA = new("leaf-a", "Leaf A");
        NaiveTreeSelectOption leafB = new("leaf-b", "Leaf B");
        NaiveTreeSelectOption branch = new("branch", "Branch", [leafA, leafB]);
        NaiveTreeSelectOption root = new("root", "Root", [branch]);

        NaiveTreeSelect tree = new NaiveTreeSelect()
            .Multiple()
            .Checkable()
            .Cascade()
            .SetOptions([root]);

        Assert.Equal(NaiveTreeSelect.TreeCheckState.Unchecked, tree.ComputeNodeCheckState(root));
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Unchecked, tree.ComputeNodeCheckState(branch));

        // Partial child check marks ancestors indeterminate.
        tree.ToggleCheck(leafA);
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Checked, tree.ComputeNodeCheckState(leafA));
        Assert.Equal(
            NaiveTreeSelect.TreeCheckState.Indeterminate,
            tree.ComputeNodeCheckState(branch)
        );
        Assert.Equal(
            NaiveTreeSelect.TreeCheckState.Indeterminate,
            tree.ComputeNodeCheckState(root)
        );

        // Checking remaining sibling promotes ancestors to fully checked.
        tree.ToggleCheck(leafB);
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Checked, tree.ComputeNodeCheckState(branch));
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Checked, tree.ComputeNodeCheckState(root));

        // Removing one leaf demotes ancestors back to indeterminate; clearing resets to unchecked.
        tree.RemoveValue("leaf-a");
        Assert.Equal(
            NaiveTreeSelect.TreeCheckState.Indeterminate,
            tree.ComputeNodeCheckState(branch)
        );
        tree.Clear();
        Assert.Equal(NaiveTreeSelect.TreeCheckState.Unchecked, tree.ComputeNodeCheckState(root));

        // Large-tree SetValues using indexed O(1) lookup.
        List<NaiveTreeSelectOption> manyRoots = [];
        List<string> keysToSelect = [];
        for (int i = 0; i < 1000; i++)
        {
            string childKey = $"c-{i}";
            manyRoots.Add(
                new NaiveTreeSelectOption($"p-{i}", $"Parent {i}", [new(childKey, $"Child {i}")])
            );
            keysToSelect.Add(childKey);
        }

        tree.SetOptions(manyRoots);
        tree.SetValues(keysToSelect);
        Assert.Equal(2000, tree.Values.Count);
        Assert.Equal(
            NaiveTreeSelect.TreeCheckState.Checked,
            tree.ComputeNodeCheckState(manyRoots[999])
        );
    }

    /// <summary>
    /// Verifies that <see cref="NaiveSelect"/> indexes flat, grouped, and created tag options for O(1) value resolution.
    /// </summary>
    [Fact]
    public void NaiveSelect_IndexedOptionLookup_ResolvesFlatGroupedAndLargeSelections()
    {
        List<NaiveSelectOption> options = [];
        List<string> selectedValues = [];
        for (int i = 0; i < 1000; i++)
        {
            string val = $"v-{i}";
            options.Add(new NaiveSelectOption($"Label {i}", val));
            if (i % 2 == 0)
            {
                selectedValues.Add(val);
            }
        }

        NaiveSelect select = new NaiveSelect().Multiple().SetOptions(options);
        select.SetValues(selectedValues);

        Assert.Equal(500, select.Values.Count);
        Assert.Equal(500, select.SelectedOptions.Count);
        Assert.Equal("Label 0", select.SelectedOptions[0].Label);
        Assert.Equal("Label 998", select.SelectedOptions[^1].Label);

        // Switching to grouped options refreshes the index cleanly.
        select.SetGroupedOptions([
            new NaiveSelectGroupOption(
                "Group A",
                [new NaiveSelectOption("Alpha", "a"), new NaiveSelectOption("Beta", "b")]
            ),
        ]);
        select.SetValues(["b"]);
        Assert.Single(select.SelectedOptions);
        Assert.Equal("Beta", select.SelectedOptions[0].Label);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveHighlight"/> guards unescaped regex patterns against catastrophic backtracking
    /// and caches inline token layout cleanly across repeated measure passes.
    /// </summary>
    [Fact]
    public void NaiveHighlight_RegexTimeoutAndLayoutCache_HandleReDoSAndRepeatedMeasure()
    {
        // Pathological ReDoS pattern must terminate safely due to the built-in Regex match timeout.
        string evilInput = new string('a', 30) + "X";
        List<NaiveHighlightSegment> segments = NaiveHighlight.BuildSegments(
            evilInput,
            ["(a+)+$"],
            caseSensitive: false,
            autoEscape: false
        );
        Assert.Single(segments);
        Assert.False(segments[0].IsHighlighted);
        Assert.Equal(evilInput, segments[0].Text);

        // Repeated measure passes on long CJK text must remain deterministic and invalidate when TextFontSize changes.
        NaiveHighlight highlight = new(
            string.Concat(Enumerable.Repeat("中文高亮性能测试", 250)),
            "高亮"
        );
        Size constraint = new(360.0, 10000.0);
        highlight.Measure(constraint);
        Size firstSize = highlight.DesiredSize;
        Assert.True(firstSize.Height > 0.0);

        highlight.Measure(constraint);
        Assert.Equal(firstSize, highlight.DesiredSize);

        highlight.TextFontSize = 20.0;
        highlight.Measure(constraint);
        Assert.True(highlight.DesiredSize.Height > firstSize.Height);
    }
}
