using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Unit tests covering upgraded <see cref="NaiveDataTable{TItem}"/> features matching NaiveUI's <c>n-data-table</c>.
/// </summary>
public sealed class NaiveDataTableUpgradeTests
{
    /// <summary>
    /// Sample employee record for table unit tests.
    /// </summary>
    /// <param name="Id">
    /// Unique identifier.
    /// </param>
    /// <param name="Name">
    /// Employee display name.
    /// </param>
    /// <param name="Department">
    /// Department label.
    /// </param>
    /// <param name="Score">
    /// Numeric performance score.
    /// </param>
    /// <param name="Children">
    /// Optional hierarchical sub-rows for tree data tests.
    /// </param>
    private sealed record EmployeeRow(
        string Id,
        string Name,
        string Department,
        int Score,
        IReadOnlyList<EmployeeRow>? Children = null
    );

    /// <summary>
    /// Verifies <see cref="NaiveDataTableSelectionMode.Multiple"/> (tri-state Select All + disabled rows)
    /// and <see cref="NaiveDataTableSelectionMode.Single"/> radio selection.
    /// </summary>
    [Fact]
    public void NaiveDataTable_MultipleAndSingleSelection_RespectsDisabledAndSelectAll()
    {
        EmployeeRow a = new("1", "Alice", "Eng", 95);
        EmployeeRow b = new("2", "Bob", "Design", 80);
        EmployeeRow c = new("3", "Charlie", "Eng", 70);

        NaiveDataTable<EmployeeRow> table = new NaiveDataTable<EmployeeRow>()
            .SetSelectionMode(NaiveDataTableSelectionMode.Multiple, r => r.Id)
            .SetRowCheckDisabled(r => r.Id == "2")
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name))
            .SetItems([a, b, c]);

        Assert.Equal(false, table.GetHeaderCheckState());

        // Disabled row cannot be toggled.
        table.ToggleRowChecked(b);
        Assert.Empty(table.CheckedRowKeys);

        // Checking one of two selectable rows yields indeterminate header state.
        table.ToggleRowChecked(a);
        Assert.Equal(["1"], table.CheckedRowKeys);
        Assert.Null(table.GetHeaderCheckState());

        // ToggleAllChecked selects all enabled rows (skipping disabled row "2").
        table.ToggleAllChecked();
        Assert.Equal(["1", "3"], table.CheckedRowKeys);
        Assert.Equal(true, table.GetHeaderCheckState());

        // ToggleAllChecked again clears all enabled rows.
        table.ToggleAllChecked();
        Assert.Empty(table.CheckedRowKeys);
        Assert.Equal(false, table.GetHeaderCheckState());

        // Single radio mode enforces at most one checked key.
        table.SetSelectionMode(NaiveDataTableSelectionMode.Single);
        table.ToggleRowChecked(a);
        Assert.Equal(["1"], table.CheckedRowKeys);
        table.ToggleRowChecked(c);
        Assert.Equal(["3"], table.CheckedRowKeys);
    }

    /// <summary>
    /// Verifies multi-column priority sorting and column filtering work together cleanly.
    /// </summary>
    [Fact]
    public void NaiveDataTable_MultiColumnPrioritySortAndFiltering_WorkTogether()
    {
        NaiveDataTable<EmployeeRow> table = new NaiveDataTable<EmployeeRow>()
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>("dept", "Dept", r => r.Department)
                    .SetSorter(r => r.Department, priority: 2)
                    .SetFilters(
                        [
                            new NaiveDataTableFilterOption("Eng", "Eng"),
                            new NaiveDataTableFilterOption("Design", "Design"),
                        ],
                        (val, row) => row.Department == val
                    )
            )
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>("score", "Score", r =>
                    r.Score.ToString()
                ).SetSorter(r => r.Score, priority: 1)
            )
            .SetItems([
                new EmployeeRow("1", "A", "Eng", 70),
                new EmployeeRow("2", "B", "Design", 90),
                new EmployeeRow("3", "C", "Eng", 95),
                new EmployeeRow("4", "D", "Design", 60),
            ]);

        // Multi-sort: Dept Ascend (priority 2), then Score Descend (priority 1).
        table.SetSortOrder("dept", NaiveDataTableSortOrder.Ascend);
        table.SetSortOrder("score", NaiveDataTableSortOrder.Descend);

        Assert.Equal(2, table.SortOrders.Count);
        Assert.Equal(["2", "4", "3", "1"], table.DisplayItems.Select(r => r.Id).ToArray());

        // Filter to Eng only -> preserves Score Descend order among Eng rows.
        table.SetColumnFilter("dept", ["Eng"]);
        Assert.Equal(["3", "1"], table.DisplayItems.Select(r => r.Id).ToArray());

        table.ClearFilters();
        Assert.Equal(4, table.DisplayItems.Count);

        table.ClearSorters();
        Assert.Empty(table.SortOrders);
        Assert.Equal("1", table.DisplayItems[0].Id);
    }

    /// <summary>
    /// Verifies client-side <see cref="NaiveDataTable{TItem}.SetPagination"/> slicing and page-size updates.
    /// </summary>
    [Fact]
    public void NaiveDataTable_PaginationAndSizeChange_SlicePagesCorrectly()
    {
        List<EmployeeRow> items = [];
        for (int i = 1; i <= 8; i++)
        {
            items.Add(new EmployeeRow(i.ToString(), $"User {i}", "Eng", i * 10));
        }

        NaiveDataTable<EmployeeRow> table = new NaiveDataTable<EmployeeRow>()
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name))
            .SetPagination(pageSize: 3, showSizePicker: true)
            .SetItems(items);

        Assert.Equal(8, table.DisplayItems.Count);
        Assert.Equal(3, table.CurrentPageItems.Count);
        Assert.Equal("User 1", table.CurrentPageItems[0].Name);

        table.Page = 3;
        Assert.Equal(3, table.Page);
        Assert.Equal(2, table.CurrentPageItems.Count);
        Assert.Equal("User 7", table.CurrentPageItems[0].Name);

        // Changing PageSize resets cleanly to Page 1.
        table.PageSize = 5;
        Assert.Equal(1, table.Page);
        Assert.Equal(5, table.CurrentPageItems.Count);
    }

    /// <summary>
    /// Verifies expandable detail rows (<see cref="NaiveDataTable{TItem}.RenderExpand"/>) and hierarchical tree data
    /// (<see cref="NaiveDataTable{TItem}.ChildrenSelector"/>) update flattened rows and measured height.
    /// </summary>
    [Fact]
    public void NaiveDataTable_ExpandableRowsAndTreeData_UpdateRowsAndMeasure()
    {
        EmployeeRow child1 = new("1-1", "Subtask A", "Eng", 50);
        EmployeeRow child2 = new("1-2", "Subtask B", "Eng", 60);
        EmployeeRow parent = new("1", "Epic", "Eng", 100, [child1, child2]);

        NaiveDataTable<EmployeeRow> treeTable = new NaiveDataTable<EmployeeRow>()
            .SetRowKey(r => r.Id)
            .SetTreeData(r => r.Children)
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name))
            .SetItems([parent]);

        Assert.Single(treeTable.DisplayItems);
        treeTable.ToggleRowExpand("1");
        Assert.Equal(3, treeTable.DisplayItems.Count);
        treeTable.CollapseAll();
        Assert.Single(treeTable.DisplayItems);

        // Detail expand row increases measured height when expanded.
        NaiveDataTable<EmployeeRow> expandTable = new NaiveDataTable<EmployeeRow>()
            .SetRowKey(r => r.Id)
            .SetExpandable(r => new TextBlock { Text = $"Details for {r.Name}" })
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name))
            .SetItems([new EmployeeRow("a", "Alpha", "Eng", 90)]);

        expandTable.Measure(new Size(480.0, 600.0));
        double collapsedH = expandTable.DesiredSize.Height;

        expandTable.ToggleRowExpand("a");
        expandTable.Measure(new Size(480.0, 600.0));
        Assert.True(expandTable.DesiredSize.Height > collapsedH);
    }

    /// <summary>
    /// Verifies grouped headers, summary row, <see cref="NaiveDataTable{TItem}.MaxHeightOverride"/> clamping,
    /// custom <see cref="NaiveTableColumn{TItem}.RenderCell"/>, and safe empty-slot disposal.
    /// </summary>
    [Fact]
    public void NaiveDataTable_GroupedHeadersSummaryMaxHeightAndEmptySlot_MeasureCleanly()
    {
        TextBlock reusableEmpty = new() { Text = "Nothing matched" };

        NaiveDataTable<EmployeeRow> table = new NaiveDataTable<EmployeeRow>()
            .SetBorders(bordered: true, singleLine: false, singleColumn: false)
            .SetScroll(maxHeight: 180.0, scrollX: 720.0)
            .SetEmpty(reusableEmpty)
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name, width: 140.0)
                    .SetFixed(NaiveDataTableFixedSide.Left)
                    .SetResizable(true)
                    .SetSummary(_ => "Total")
            )
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>(
                    "metrics",
                    "Metrics",
                    [
                        new NaiveTableColumn<EmployeeRow>("dept", "Dept", r => r.Department),
                        new NaiveTableColumn<EmployeeRow>(
                            "score",
                            "Score",
                            (r, _) => new NaiveTag(r.Score.ToString(), NaiveStatus.Success),
                            width: 110.0
                        ).SetSummary(rows => rows.Sum(x => x.Score).ToString()),
                    ]
                )
            );

        Assert.True(table.HasGroupedHeaders);
        Assert.True(table.HasSummaryRow);
        Assert.Equal(3, table.LeafColumns.Count);

        // Empty table measures cleanly.
        table.Measure(new Size(500.0, 600.0));
        Assert.True(table.DesiredSize.Height > 0.0);

        // Many rows clamp cleanly to MaxHeightOverride = 180.
        List<EmployeeRow> many = [];
        for (int i = 0; i < 20; i++)
        {
            many.Add(new EmployeeRow(i.ToString(), $"Row {i}", "Eng", 10));
        }

        table.SetItems(many);
        table.Measure(new Size(500.0, 600.0));
        Assert.True(table.DesiredSize.Height <= 180.5);

        table.Dispose();
    }

    /// <summary>
    /// Verifies that setting <see cref="NaiveDataTable{TItem}.Loading"/> to <c>true</c> disables pagination buttons
    /// and the page-size picker, and re-enables them when loading completes.
    /// </summary>
    [Fact]
    public void NaiveDataTable_LoadingTrue_DisablesPaginationControls()
    {
        List<EmployeeRow> items = [];
        for (int i = 1; i <= 15; i++)
        {
            items.Add(new EmployeeRow(i.ToString(), $"User {i}", "Eng", i * 5));
        }

        NaiveDataTable<EmployeeRow> table = new NaiveDataTable<EmployeeRow>()
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name))
            .SetPagination(pageSize: 5, showSizePicker: true)
            .SetItems(items);

        Assert.True(table.IsPaginationInteractive);

        table.SetLoading(true, "Fetching...");
        Assert.True(table.Loading);
        Assert.False(table.IsPaginationInteractive);

        // Refreshing items while still loading must keep pagination locked.
        table.SetItems(items);
        Assert.False(table.IsPaginationInteractive);

        table.SetLoading(false);
        Assert.False(table.Loading);
        Assert.True(table.IsPaginationInteractive);
    }

    /// <summary>
    /// Verifies 10,000-row big-data measurement clamping and <see cref="NaiveDataTable{TItem}.Remote"/> paging semantics.
    /// </summary>
    [Fact]
    public void NaiveDataTable_BigDataAndRemotePaging_WorkCleanly()
    {
        List<EmployeeRow> big = new(10_000);
        for (int i = 1; i <= 10_000; i++)
        {
            big.Add(new EmployeeRow(i.ToString(), $"Node {i}", "Eng", i % 100));
        }

        NaiveDataTable<EmployeeRow> bigTable = new NaiveDataTable<EmployeeRow>()
            .SetSize(NaiveSize.Small)
            .SetScroll(maxHeight: 280.0)
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Node", r => r.Name))
            .SetItems(big);

        bigTable.Measure(new Size(640.0, 800.0));
        Assert.Equal(10_000, bigTable.DisplayItems.Count);
        Assert.True(bigTable.DesiredSize.Height <= 280.5);

        // Remote mode preserves caller-supplied page slice even on Page > 1.
        NaiveDataTable<EmployeeRow> remoteTable = new NaiveDataTable<EmployeeRow>()
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name))
            .SetPagination(pageSize: 5, showSizePicker: true);
        remoteTable.Remote = true;
        remoteTable.RemoteItemCount = 128;
        remoteTable.Page = 4;
        remoteTable.SetItems([
            new EmployeeRow("16", "Remote 16", "Eng", 90),
            new EmployeeRow("17", "Remote 17", "Eng", 85),
        ]);

        Assert.Equal(4, remoteTable.Page);
        Assert.Equal(2, remoteTable.CurrentPageItems.Count);
        Assert.Equal("Remote 16", remoteTable.CurrentPageItems[0].Name);
    }

    /// <summary>
    /// Verifies that embedded built-in MewUI scrollbars become visible for overflowing tables, synchronize
    /// vertical/horizontal offsets when adjusted, and disable cleanly while <see cref="NaiveDataTable{TItem}.Loading"/> is active.
    /// </summary>
    [Fact]
    public void NaiveDataTable_EmbeddedScrollBars_SyncOffsetsAndRespectLoading()
    {
        List<EmployeeRow> rows = [];
        for (int i = 1; i <= 40; i++)
        {
            rows.Add(new EmployeeRow(i.ToString(), $"Employee {i}", "Eng", i));
        }

        NaiveDataTable<EmployeeRow> table = new NaiveDataTable<EmployeeRow>()
            .SetSize(NaiveSize.Small)
            .SetScroll(maxHeight: 220.0, scrollX: 900.0)
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Name", r => r.Name, width: 300.0))
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>("dept", "Dept", r => r.Department, width: 300.0)
            )
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>(
                    "score",
                    "Score",
                    r => r.Score.ToString(),
                    width: 300.0
                )
            )
            .SetItems(rows);

        table.Measure(new Size(500.0, 400.0));
        table.Arrange(new Rect(0.0, 0.0, 500.0, 220.0));

        Assert.True(table.VerticalScrollBar.IsVisible);
        Assert.True(table.HorizontalScrollBar.IsVisible);
        Assert.Equal(0.0, table.ScrollOffsetY);
        Assert.Equal(0.0, table.ScrollOffsetX);

        // Adjusting built-in ScrollBar values updates table scroll offsets synchronously.
        table.VerticalScrollBar.Value = 300.0;
        Assert.Equal(300.0, table.ScrollOffsetY, precision: 2);

        table.HorizontalScrollBar.Value = 150.0;
        Assert.Equal(150.0, table.ScrollOffsetX, precision: 2);

        // Loading state locks both embedded scrollbars alongside pagination.
        table.SetLoading(true);
        Assert.False(table.VerticalScrollBar.IsEnabled);
        Assert.False(table.HorizontalScrollBar.IsEnabled);

        table.SetLoading(false);
        Assert.True(table.VerticalScrollBar.IsEnabled);
        Assert.True(table.HorizontalScrollBar.IsEnabled);
    }

    /// <summary>
    /// Verifies that clicking empty track space on the embedded vertical or horizontal <see cref="ScrollBar"/>
    /// in a 10,000-row big-data table immediately jumps to the clicked ratio rather than paging by one viewport.
    /// </summary>
    [Fact]
    public void NaiveDataTable_BigData_ScrollBarTrackClick_JumpsDirectlyToPosition()
    {
        List<EmployeeRow> bigRows = new(10_000);
        for (int i = 1; i <= 10_000; i++)
        {
            bigRows.Add(new EmployeeRow(i.ToString(), $"Node {i:D5}", "Infra", i % 100));
        }

        NaiveDataTable<EmployeeRow> table = new NaiveDataTable<EmployeeRow>()
            .SetSize(NaiveSize.Small)
            .SetScroll(maxHeight: 280.0, scrollX: 1200.0)
            .AddColumn(new NaiveTableColumn<EmployeeRow>("name", "Node", r => r.Name, width: 400.0))
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>("dept", "Dept", r => r.Department, width: 400.0)
            )
            .AddColumn(
                new NaiveTableColumn<EmployeeRow>(
                    "score",
                    "Score",
                    r => r.Score.ToString(),
                    width: 400.0
                )
            )
            .SetItems(bigRows);

        table.Measure(new Size(600.0, 400.0));
        table.Arrange(new Rect(0.0, 0.0, 600.0, 280.0));

        Assert.True(table.VerticalScrollBar.IsVisible);
        Assert.True(table.HorizontalScrollBar.IsVisible);
        Assert.True(table.VerticalScrollBar.Maximum > 300_000.0);

        // Clicking directly on the top thumb must NOT jump.
        Assert.False(table.TryClickScrollBarTrack(vertical: true, localPosition: 8.0));
        Assert.Equal(0.0, table.ScrollOffsetY);

        // Clicking near 80% down the vertical track must jump directly into the bottom quarter of 10,000 rows.
        double trackH = table.VerticalScrollBar.Bounds.Height;
        Assert.True(table.TryClickScrollBarTrack(vertical: true, localPosition: trackH * 0.8));
        Assert.True(
            table.ScrollOffsetY > table.VerticalScrollBar.Maximum * 0.70,
            $"Expected direct jump past 70% of range, actual ScrollOffsetY={table.ScrollOffsetY}, Max={table.VerticalScrollBar.Maximum}"
        );

        // Clicking near the right side of the horizontal track jumps horizontal scroll directly as well.
        double trackW = table.HorizontalScrollBar.Bounds.Width;
        Assert.True(table.TryClickScrollBarTrack(vertical: false, localPosition: trackW * 0.85));
        Assert.True(table.ScrollOffsetX > table.HorizontalScrollBar.Maximum * 0.65);

        // While Loading is active, track clicks are ignored.
        double lockedY = table.ScrollOffsetY;
        table.SetLoading(true);
        Assert.False(table.TryClickScrollBarTrack(vertical: true, localPosition: trackH * 0.1));
        Assert.Equal(lockedY, table.ScrollOffsetY);
    }

    /// <summary>
    /// Verifies that default row keys never collide on identical hash codes (e.g. <c>0L</c> and <c>4294967297L</c>),
    /// and that selection survives toggling individual rows and sorting.
    /// </summary>
    [Fact]
    public void NaiveDataTable_DefaultRowKey_DistinguishesHashCollisionsAndPreservesSelectionAcrossSort()
    {
        NaiveDataTable<long> table = new NaiveDataTable<long>()
            .SetSelectionMode(NaiveDataTableSelectionMode.Multiple)
            .AddColumn(
                new NaiveTableColumn<long>("val", "Value", x => x.ToString()).SetSorter(x => x)
            )
            .SetItems([0L, 4294967297L]);

        table.ToggleAllChecked();
        Assert.Equal(2, table.CheckedRowKeys.Count);
        Assert.Equal(true, table.GetHeaderCheckState());

        // Unchecking the second row keeps the first row checked.
        table.ToggleRowChecked(4294967297L);
        Assert.Single(table.CheckedRowKeys);
        Assert.Null(table.GetHeaderCheckState());
        string remainingKey = table.CheckedRowKeys[0];

        // Sorting descending must preserve selection identity for 0L.
        table.SetSortOrder("val", NaiveDataTableSortOrder.Descend);
        Assert.Equal([4294967297L, 0L], table.DisplayItems);
        Assert.Equal([remainingKey], table.CheckedRowKeys);
        Assert.Null(table.GetHeaderCheckState());
    }

    /// <summary>
    /// Verifies that self-writeback via live collection properties (<see cref="NaiveDataTable{TItem}.CheckedRowKeys"/>
    /// and <see cref="NaiveDataTable{TItem}.Columns"/>) and mid-enumeration exceptions preserve existing state.
    /// </summary>
    [Fact]
    public void NaiveDataTable_SelfWritebackAndFailedEnumeration_PreserveState()
    {
        NaiveDataTable<int> table = new NaiveDataTable<int>()
            .SetSelectionMode(NaiveDataTableSelectionMode.Multiple)
            .SetRowKey(x => x.ToString())
            .AddColumn(new NaiveTableColumn<int>("id", "ID", x => x.ToString()))
            .SetItems([1, 2, 3]);

        table.SetCheckedRowKeys(["1", "2"]);
        table.SetCheckedRowKeys(table.CheckedRowKeys);
        Assert.Equal(["1", "2"], table.CheckedRowKeys);

        table.SetCheckedRowKeys(table.CheckedRowKeys.Where(k => k != "2"));
        Assert.Equal(["1"], table.CheckedRowKeys);

        table.SetColumns(table.Columns);
        Assert.Single(table.Columns);

        static IEnumerable<string> ThrowingKeys()
        {
            yield return "3";
            throw new InvalidOperationException("Simulated enumeration error");
        }

        Assert.Throws<InvalidOperationException>(() => table.SetCheckedRowKeys(ThrowingKeys()));
        Assert.Equal(["1"], table.CheckedRowKeys);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveDataTable{TItem}.ToggleAllChecked"/> preserves other-page and disabled keys
    /// in original order while emitting a single change notification.
    /// </summary>
    [Fact]
    public void NaiveDataTable_ToggleAllChecked_PreservesDisabledAndOtherPageKeys()
    {
        NaiveDataTable<int> table = new NaiveDataTable<int>()
            .SetSelectionMode(NaiveDataTableSelectionMode.Multiple)
            .SetRowKey(x => x.ToString())
            .SetRowCheckDisabled(x => x == 2)
            .SetPagination(pageSize: 3)
            .AddColumn(new NaiveTableColumn<int>("id", "ID", x => x.ToString()))
            .SetItems([1, 2, 3, 4, 5]);

        // Pre-check disabled row "2" and second-page row "5" in specific order.
        table.SetCheckedRowKeys(["5", "2"]);

        int eventCount = 0;
        table.CheckedRowKeysChanged += _ => eventCount++;

        // Select all enabled rows on page 1 ("1", "3").
        table.ToggleAllChecked();
        Assert.Equal(["5", "2", "1", "3"], table.CheckedRowKeys);
        Assert.Equal(1, eventCount);

        // Unselect all enabled rows on page 1; "5" and "2" must remain in original order.
        table.ToggleAllChecked();
        Assert.Equal(["5", "2"], table.CheckedRowKeys);
        Assert.Equal(2, eventCount);
    }

    /// <summary>
    /// Verifies that <see cref="NaiveDataTable{TItem}.GetHeaderCheckState"/> caches predicate results across repeated
    /// queries and refreshes cleanly via <see cref="NaiveDataTable{TItem}.RefreshSelectionState"/>.
    /// </summary>
    [Fact]
    public void NaiveDataTable_GetHeaderCheckState_CachesPredicateEvaluations()
    {
        bool disableTwo = false;
        int predicateCalls = 0;

        NaiveDataTable<int> table = new NaiveDataTable<int>()
            .SetSelectionMode(NaiveDataTableSelectionMode.Multiple)
            .SetRowKey(x => x.ToString())
            .SetRowCheckDisabled(x =>
            {
                predicateCalls++;
                return disableTwo && x == 2;
            })
            .AddColumn(new NaiveTableColumn<int>("id", "ID", x => x.ToString()))
            .SetItems([1, 2]);

        Assert.Equal(false, table.GetHeaderCheckState());
        int afterFirst = predicateCalls;
        Assert.Equal(2, afterFirst);

        // Repeated reads (simulating scroll/hover repaints) must not re-scan the page.
        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(false, table.GetHeaderCheckState());
        }

        Assert.Equal(afterFirst, predicateCalls);

        // Incremental toggle updates state without rescanning predicate.
        table.ToggleRowChecked(1);
        Assert.Null(table.GetHeaderCheckState());
        Assert.Equal(afterFirst + 1, predicateCalls);

        // External predicate state mutation refreshes cleanly when requested.
        disableTwo = true;
        table.RefreshSelectionState();
        Assert.Equal(true, table.GetHeaderCheckState());
        Assert.Equal(afterFirst + 3, predicateCalls);
    }

    /// <summary>
    /// Verifies that custom <see cref="NaiveTableColumn{TItem}.RenderCell"/> mounting virtualizes to the visible viewport
    /// on large scrollable tables and that scrolled-under center cells never hijack clicks on left-pinned columns.
    /// </summary>
    [Fact]
    public void NaiveDataTable_CustomCellVirtualizationAndPinnedColumnHitTesting()
    {
        int createdCells = 0;
        NaiveDataTable<int> bigCustom = new NaiveDataTable<int>()
            .SetRowKey(x => x.ToString())
            .SetScroll(maxHeight: 240.0)
            .AddColumn(new NaiveTableColumn<int>("cell", "Cell", (_, _) =>
                {
                    createdCells++;
                    return new NaiveDivider();
                }))
            .SetItems(Enumerable.Range(0, 2000));

        // Only visible rows + small overscan buffer should be mounted instead of all 2,000 rows.
        Assert.True(createdCells < 64, $"Expected virtualized mounting (<64), got {createdCells}.");

        // Verify pinned-column hit-testing does not hit a center RenderCell scrolled underneath.
        NaiveButton centerBtn = new("HiddenBtn");
        NaiveDataTable<int> pinnedTable = new NaiveDataTable<int>()
            .SetRowKey(x => x.ToString())
            .SetScroll(maxHeight: 200.0, scrollX: 700.0)
            .AddColumn(
                new NaiveTableColumn<int>("id", "ID", x => x.ToString(), width: 120.0)
                {
                    Fixed = NaiveDataTableFixedSide.Left,
                }
            )
            .AddColumn(new NaiveTableColumn<int>("act", "Act", (_, _) => centerBtn, width: 180.0))
            .AddColumn(new NaiveTableColumn<int>("extra", "Extra", x => x.ToString(), width: 400.0))
            .SetItems([1]);

        pinnedTable.Measure(new Size(320.0, 200.0));
        pinnedTable.Arrange(new Rect(0.0, 0.0, 320.0, 200.0));

        // Scroll right so the center button slides underneath the left-pinned "ID" column.
        double hTrackW = pinnedTable.HorizontalScrollBar.Bounds.Width;
        Assert.True(
            pinnedTable.TryClickScrollBarTrack(vertical: false, localPosition: hTrackW * 0.5)
        );
        pinnedTable.Arrange(new Rect(0.0, 0.0, 320.0, 200.0));

        // Clicking inside the left-pinned column (x=60) must NOT return centerBtn.
        UIElement? hit = pinnedTable.HitTest(new Point(60.0, 58.0));
        Assert.False(ReferenceEquals(hit, centerBtn));
    }
}
