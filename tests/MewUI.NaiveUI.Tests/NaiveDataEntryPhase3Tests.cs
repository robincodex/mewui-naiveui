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
}
