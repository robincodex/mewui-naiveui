using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies data-intensive NaiveUI controls (<see cref="NaiveDataTable{TItem}"/> and <see cref="NaiveTree"/>).
/// </summary>
public sealed class NaiveDataControlsTests
{
    /// <summary>
    /// Sample row model for testing <see cref="NaiveDataTable{TItem}"/>.
    /// </summary>
    /// <param name="Name">
    /// Person name.
    /// </param>
    /// <param name="Score">
    /// Numeric score.
    /// </param>
    private sealed record SampleRow(string Name, int Score);

    /// <summary>
    /// Ensures <see cref="NaiveDataTable{TItem}"/> cycles column sorting through ascending, descending, and unsorted states.
    /// </summary>
    [Fact]
    public void NaiveDataTable_TogglesSortAscendingDescendingAndReset()
    {
        NaiveDataTable<SampleRow> table = new NaiveDataTable<SampleRow>()
            .AddColumn(new NaiveTableColumn<SampleRow>("name", "Name", r => r.Name))
            .AddColumn(
                new NaiveTableColumn<SampleRow>(
                    "score",
                    "Score",
                    r => r.Score.ToString(),
                    sortKeySelector: r => r.Score
                )
            )
            .SetItems([
                new SampleRow("Charlie", 80),
                new SampleRow("Alice", 95),
                new SampleRow("Bob", 70),
            ]);

        // Ascending
        table.ToggleSort("score");
        Assert.Equal("score", table.SortColumnKey);
        Assert.True(table.SortAscending);
        Assert.Equal("Bob", table.DisplayItems[0].Name);
        Assert.Equal("Alice", table.DisplayItems[2].Name);

        // Descending
        table.ToggleSort("score");
        Assert.False(table.SortAscending);
        Assert.Equal("Alice", table.DisplayItems[0].Name);

        // Reset to original source order
        table.ToggleSort("score");
        Assert.Null(table.SortColumnKey);
        Assert.Equal("Charlie", table.DisplayItems[0].Name);
    }

    /// <summary>
    /// Ensures <see cref="NaiveTree"/> expands/collapses parents and cascades checkbox state to enabled descendants.
    /// </summary>
    [Fact]
    public void NaiveTree_ExpandsCollapsesAndCascadesCheckState()
    {
        NaiveTreeNode leafA = new("leaf-a", "Leaf A");
        NaiveTreeNode leafDisabled = new("leaf-d", "Disabled Leaf", disabled: true);
        NaiveTreeNode root = new("root", "Root", [leafA, leafDisabled]);

        NaiveTree tree = new NaiveTree().Checkable().SetNodes([root]).ExpandAll();

        Assert.True(tree.IsExpanded("root"));

        tree.ToggleChecked(root);
        Assert.Contains("root", tree.CheckedKeys);
        Assert.Contains("leaf-a", tree.CheckedKeys);
        Assert.DoesNotContain("leaf-d", tree.CheckedKeys);

        tree.ToggleChecked(root);
        Assert.Empty(tree.CheckedKeys);

        tree.CollapseAll();
        Assert.False(tree.IsExpanded("root"));
    }
}
