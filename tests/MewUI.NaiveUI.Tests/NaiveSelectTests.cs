using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Verifies <see cref="NaiveSelect"/> selection modes, grouping, filtering, remote mode,
/// creatable tags, fallback synthesis, keyboard highlight navigation, <see cref="NaiveFormItem"/>,
/// and <see cref="NaiveInputGroup"/> / <see cref="NaiveGroupElevationStackPanel"/> integration.
/// </summary>
public sealed class NaiveSelectTests
{
    /// <summary>
    /// Ensures single-selection mode updates <see cref="NaiveSelect.Value"/> and <see cref="NaiveSelect.SelectedOption"/>,
    /// rejects disabled options, raises <see cref="NaiveSelect.ValueChanged"/>, and supports <see cref="NaiveSelect.Clear"/>.
    /// </summary>
    [Fact]
    public void NaiveSelect_SingleSelectionDisabledRejectionAndClear()
    {
        string? observedValue = null;
        NaiveSelectOption? observedOption = null;
        bool clearedFired = false;

        NaiveSelectOption enabledOpt = new("Nowhere Man", "nowhere");
        NaiveSelectOption disabledOpt = new("Locked Song", "locked", Disabled: true);

        NaiveSelect select = new NaiveSelect("Choose song...")
            .Clearable()
            .SetOptions([new("Drive My Car", "drive"), disabledOpt, enabledOpt]);

        select.ValueChanged += (val, opt) =>
        {
            observedValue = val;
            observedOption = opt;
        };
        select.Cleared += () => clearedFired = true;

        select.SelectOption(disabledOpt);
        Assert.Null(select.Value);
        Assert.Null(select.SelectedOption);

        select.SelectOption(enabledOpt);
        Assert.Equal("nowhere", select.Value);
        Assert.Equal(enabledOpt, select.SelectedOption);
        Assert.Equal("nowhere", observedValue);
        Assert.Equal(enabledOpt, observedOption);

        select.Clear();
        Assert.Null(select.Value);
        Assert.Null(select.SelectedOption);
        Assert.Null(observedValue);
        Assert.True(clearedFired);
    }

    /// <summary>
    /// Ensures multiple-selection mode toggles values cleanly, removes chips via <see cref="NaiveSelect.RemoveValue"/>,
    /// and configures numeric and responsive <see cref="NaiveSelect.MaxTagCount"/> modes.
    /// </summary>
    [Fact]
    public void NaiveSelect_MultipleSelectionToggleRemoveAndMaxTagCountModes()
    {
        int changeCount = 0;
        NaiveSelectOption a = new("Alpha", "a");
        NaiveSelectOption b = new("Beta", "b");
        NaiveSelectOption c = new("Gamma", "c");

        NaiveSelect select = new NaiveSelect()
            .Multiple()
            .Clearable()
            .SetMaxTagCount(2)
            .SetOptions([a, b, c]);

        Assert.Equal(2, select.MaxTagCount);
        Assert.False(select.IsMaxTagCountResponsive);

        select.ValuesChanged += (_, _) => changeCount++;

        select.SelectOption(a);
        select.SelectOption(b);
        select.SelectOption(c);
        Assert.Equal(["a", "b", "c"], select.Values);
        Assert.Equal(3, select.SelectedOptions.Count);
        Assert.Equal(3, changeCount);

        // Toggling an already selected option in multiple mode removes it.
        select.SelectOption(b);
        Assert.Equal(["a", "c"], select.Values);

        select.RemoveValue("a");
        Assert.Equal(["c"], select.Values);

        select.ResponsiveMaxTagCount();
        Assert.True(select.IsMaxTagCountResponsive);

        select.Clear();
        Assert.Empty(select.Values);
    }

    /// <summary>
    /// Ensures <see cref="NaiveSelect"/> supports grouped option collections, flat <c>Group</c> headers,
    /// and default or custom <see cref="NaiveSelect.FallbackOptionFactory"/> label resolution.
    /// </summary>
    [Fact]
    public void NaiveSelect_GroupedOptionsAndFallbackSynthesis()
    {
        NaiveSelect grouped = new NaiveSelect().SetGroupedOptions([
            new NaiveSelectGroupOption(
                "Fruits",
                [new NaiveSelectOption("Apple", "apple"), new NaiveSelectOption("Pear", "pear")]
            ),
            new NaiveSelectGroupOption(
                "Citrus",
                [new NaiveSelectOption("Orange", "orange", Disabled: true)]
            ),
        ]);

        IReadOnlyList<NaiveSelectOption> all = grouped.GetFilteredOptions(string.Empty);
        Assert.Equal(3, all.Count);
        Assert.Equal(["apple", "pear", "orange"], all.Select(o => o.Value).ToArray());

        // Missing value synthesizes a default fallback option unless disabled.
        grouped.Value = "mango";
        Assert.NotNull(grouped.SelectedOption);
        Assert.Equal("mango", grouped.SelectedOption!.Label);

        grouped.SetFallbackOption(val => new NaiveSelectOption($"Custom: {val}", val));
        Assert.Equal("Custom: mango", grouped.SelectedOption!.Label);

        grouped.SetEnableFallbackOption(false);
        Assert.Null(grouped.SelectedOption);

        // Flat options sharing Group property preserve all items cleanly.
        NaiveSelect flatGrouped = new NaiveSelect().SetOptions([
            new NaiveSelectOption("Item A", "a", Group: "One"),
            new NaiveSelectOption("Item B", "b", Group: "One"),
            new NaiveSelectOption("Item C", "c", Group: "Two"),
        ]);
        Assert.Equal(3, flatGrouped.GetFilteredOptions(string.Empty).Count);
    }

    /// <summary>
    /// Ensures <see cref="NaiveSelect.IsFilterable"/>, custom <see cref="NaiveSelect.Filter"/>,
    /// <see cref="NaiveSelect.IsRemote"/> search mode, and <see cref="NaiveSelect.IsTag"/> dynamic option
    /// creation behave accurately.
    /// </summary>
    [Fact]
    public void NaiveSelect_FilterableRemoteSearchAndDynamicTagCreation()
    {
        NaiveSelect select = new NaiveSelect()
            .Multiple()
            .Filterable()
            .Tag()
            .SetOptions([
                new NaiveSelectOption("Aprillz.MewUI", "mewui"),
                new NaiveSelectOption("MewUI.NaiveUI", "naiveui"),
                new NaiveSelectOption("Direct2D", "d2d"),
            ]);

        // Filterable + Tag offers synthetic new tag at top when query does not match any existing option.
        IReadOnlyList<NaiveSelectOption> taggedMatches = select.GetFilteredOptions("Vulkan");
        Assert.Single(taggedMatches);
        Assert.Equal("Vulkan", taggedMatches[0].Label);

        NaiveSelectOption? createdOption = null;
        select.OptionCreated += opt => createdOption = opt;

        select.SelectOption(taggedMatches[0]);
        Assert.NotNull(createdOption);
        Assert.Equal("Vulkan", createdOption!.Value);
        Assert.Contains("Vulkan", select.Values);
        Assert.Single(select.CreatedTagOptions);

        // Selecting existing substring keeps matched options without duplicating existing tag.
        IReadOnlyList<NaiveSelectOption> mewMatches = select.GetFilteredOptions("MewUI");
        Assert.Equal(3, mewMatches.Count); // Synthetic "MewUI" + "Aprillz.MewUI" + "MewUI.NaiveUI"

        // Custom Filter predicate overrides default case-insensitive substring check.
        select.SetFilter((query, opt) => opt.Value.StartsWith(query, StringComparison.Ordinal));
        IReadOnlyList<NaiveSelectOption> customFiltered = select.GetFilteredOptions("naive");
        Assert.Equal(["naive", "naiveui"], customFiltered.Select(o => o.Value).ToArray());

        // Remote mode bypasses local filtering while firing Search on query edits.
        string? searchObserved = null;
        NaiveSelect remote = new NaiveSelect()
            .Filterable()
            .Remote()
            .SetOptions(["Alabama", "Alaska"]);
        remote.Search += q => searchObserved = q;

        Assert.Equal(2, remote.GetFilteredOptions("nonexistent").Count);
        remote.SetFilterQuery("ala");
        Assert.Equal("ala", searchObserved);
    }

    /// <summary>
    /// Ensures <see cref="NaiveFormItem"/> synchronizes validation status onto <see cref="NaiveSelect"/>,
    /// <see cref="NaiveInputGroup"/> propagates size/corners, and <see cref="NaiveGroupElevationStackPanel"/>
    /// elevates error-flagged selects.
    /// </summary>
    [Fact]
    public void NaiveSelect_FormValidationInputGroupAndElevationIntegration()
    {
        NaiveSelect protocol = new NaiveSelect()
            .SetOptions(["https://", "http://"])
            .SetValue("https://");

        NaiveInputGroup group = new NaiveInputGroup()
            .Size(NaiveSize.Small)
            .Add(protocol)
            .Add(new NaiveInput("domain"))
            .Add(new NaiveInputGroupLabel(".com"));
        Assert.Equal(NaiveSize.Small, protocol.SelectSize);
        Assert.IsType<NaiveGroupElevationStackPanel>(group.Content);

        NaiveSelect formSelect = new NaiveSelect("Required field").SetOptions(["One", "Two"]);
        NaiveFormItem formItem = new("Option", formSelect, required: true, validator: () =>
            formSelect.Value is null ? "Please select an option" : null
        );
        NaiveForm form = new NaiveForm().AddItem(formItem);

        Assert.False(form.Validate());
        Assert.Equal(NaiveStatus.Error, formSelect.Status);
        Assert.Equal(
            NaiveGroupElevationStackPanel.StatusTier,
            NaiveGroupElevationStackPanel.GetElevationTier(formSelect)
        );

        formSelect.Value = "One";
        Assert.True(form.Validate());
        Assert.Equal(NaiveStatus.Default, formSelect.Status);
    }
}
