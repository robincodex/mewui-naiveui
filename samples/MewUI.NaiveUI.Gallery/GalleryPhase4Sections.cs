using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using MewUI.NaiveUI.Controls;

namespace MewUI.NaiveUI.Gallery;

/// <summary>
/// Builds interactive Phase 4 showcase pages (DatePicker, TimePicker, Cascader, Upload, and Form Validation).
/// </summary>
internal static class GalleryPhase4Sections
{
    /// <summary>
    /// Builds the Date, Time, and Cascader pickers showcase section.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildPickersShowcase(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Date, Time & Cascader", 2).PrefixBar());

        // DatePicker & TimePicker side-by-side.
        NaiveText dateReadout = new NaiveText("Selected Date: 2026-12-09").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveDatePicker datePicker = new() { SelectedDate = new DateOnly(2026, 12, 9) };
        datePicker.SelectedDateChanged += d =>
            dateReadout.Text =
                $"Selected Date: {(d.HasValue ? d.Value.ToString("yyyy-MM-dd") : "(none)")}";

        NaiveText timeReadout = new NaiveText("Selected Time: 12:30:00").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveTimePicker timePicker = new() { SelectedTime = new TimeOnly(12, 30, 0) };
        timePicker.SelectedTimeChanged += t =>
            timeReadout.Text =
                $"Selected Time: {(t.HasValue ? t.Value.ToString("HH:mm:ss") : "(none)")}";

        WrapPanel pickerRow = CreateWrapRow();
        pickerRow.Add(datePicker);
        pickerRow.Add(timePicker);

        StackPanel dtStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };
        dtStack.Add(pickerRow);
        dtStack.Add(dateReadout);
        dtStack.Add(timeReadout);
        page.Add(new NaiveCard("NaiveDatePicker & NaiveTimePicker").Body(dtStack));

        // Cascader.
        NaiveText cascaderReadout = new NaiveText("Selected Path: (none)").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveCascader cascader = new NaiveCascader().SetOptions(BuildRegionOptions());
        cascader.SelectionChanged += path =>
        {
            string summary =
                path.Count > 0 ? string.Join(" / ", path.Select(p => p.Label)) : "(none)";
            cascaderReadout.Text = $"Selected Path: {summary}";
            if (path.Count > 0)
            {
                NaiveMessage.Info(owner, $"Cascader selected: {summary}");
            }
        };

        StackPanel cascaderStack = new() { Orientation = Orientation.Vertical, Spacing = 10.0 };
        cascaderStack.Add(cascader);
        cascaderStack.Add(cascaderReadout);
        page.Add(new NaiveCard("NaiveCascader (Multi-Level Selector)").Body(cascaderStack));

        return page;
    }

    /// <summary>
    /// Builds the Upload and Form Validation showcase section.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for submission notifications.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildUploadAndFormShowcase(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Upload & Form Validation", 2).PrefixBar());

        // Upload (Button + Dragger modes).
        NaiveUpload buttonUpload = new() { ButtonText = "Choose Files" };
        buttonUpload.AddFilePaths(["design-tokens.json"]);

        NaiveUpload draggerUpload = new NaiveUpload
        {
            DraggerTitle = "Click to pick files for upload",
            DraggerHint = "Opens native OS FileDialog via Aprillz.MewUI.Core.",
        }.Dragger();

        StackPanel uploadStack = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };
        uploadStack.Add(buttonUpload);
        uploadStack.Add(new NaiveDivider("Dragger Mode"));
        uploadStack.Add(draggerUpload);
        page.Add(new NaiveCard("NaiveUpload").Body(uploadStack));

        // Interactive Form with live validation and label placement toggle.
        TextBox nameInput = new() { Placeholder = "Enter username (min 3 chars)" };
        TextBox emailInput = new() { Placeholder = "name@example.com" };
        NaiveDatePicker dueDate = new() { Placeholder = "Pick target date" };
        NaiveCascader regionCascader = new NaiveCascader().SetOptions(BuildRegionOptions());

        NaiveForm form = new NaiveForm
        {
            LabelPlacement = NaiveFormLabelPlacement.Left,
            LabelWidth = 110.0,
        }
            .AddItem(
                new NaiveFormItem("Username", nameInput, required: true, validator: () =>
                    string.IsNullOrWhiteSpace(nameInput.Text) || nameInput.Text.Trim().Length < 3
                        ? "Username must be at least 3 characters."
                        : null
                )
            )
            .AddItem(
                new NaiveFormItem("Email", emailInput, required: true, validator: () =>
                    string.IsNullOrWhiteSpace(emailInput.Text) || !emailInput.Text.Contains('@')
                        ? "Please enter a valid email address."
                        : null
                )
            )
            .AddItem(
                new NaiveFormItem("Target Date", dueDate, required: true, validator: () =>
                    !dueDate.SelectedDate.HasValue ? "Please select a target date." : null
                )
            )
            .AddItem(new NaiveFormItem("Region", regionCascader, required: false));

        WrapPanel formActions = CreateWrapRow();
        NaiveButton submitBtn = new NaiveButton("Validate & Submit").Type(NaiveButtonType.Primary);
        submitBtn.Click += () =>
        {
            if (form.Validate())
            {
                NaiveNotification.Create(
                    owner,
                    "Form Submitted",
                    $"Validated profile for {nameInput.Text} ({emailInput.Text}).",
                    NaiveStatus.Success
                );
            }
            else
            {
                NaiveMessage.Error(owner, "Please fix the highlighted validation errors.");
            }
        };

        NaiveButton clearBtn = new NaiveButton("Clear Errors").Secondary();
        clearBtn.Click += () => form.ClearValidation();

        NaiveButton layoutBtn = new NaiveButton("Toggle Top/Left Labels").Dashed();
        layoutBtn.Click += () =>
        {
            form.LabelPlacement =
                form.LabelPlacement == NaiveFormLabelPlacement.Left
                    ? NaiveFormLabelPlacement.Top
                    : NaiveFormLabelPlacement.Left;
        };

        formActions.Add(submitBtn);
        formActions.Add(clearBtn);
        formActions.Add(layoutBtn);
        form.AddElement(formActions);

        page.Add(new NaiveCard("NaiveForm & NaiveFormItem").Body(form));
        return page;
    }

    /// <summary>
    /// Builds sample hierarchical region options for <see cref="NaiveCascader"/> demos.
    /// </summary>
    /// <returns>
    /// Sample option hierarchy.
    /// </returns>
    private static IReadOnlyList<NaiveCascaderOption> BuildRegionOptions() =>
        [
            new NaiveCascaderOption(
                "cn",
                "China",
                [
                    new NaiveCascaderOption(
                        "zj",
                        "Zhejiang",
                        [
                            new NaiveCascaderOption("hz", "Hangzhou"),
                            new NaiveCascaderOption("nb", "Ningbo"),
                        ]
                    ),
                    new NaiveCascaderOption(
                        "sh",
                        "Shanghai",
                        [
                            new NaiveCascaderOption("pd", "Pudong"),
                            new NaiveCascaderOption("xh", "Xuhui"),
                        ]
                    ),
                ]
            ),
            new NaiveCascaderOption(
                "us",
                "United States",
                [
                    new NaiveCascaderOption(
                        "ca",
                        "California",
                        [
                            new NaiveCascaderOption("sf", "San Francisco"),
                            new NaiveCascaderOption("sj", "San Jose"),
                        ]
                    ),
                    new NaiveCascaderOption(
                        "wa",
                        "Washington",
                        [new NaiveCascaderOption("sea", "Seattle")]
                    ),
                ]
            ),
        ];

    /// <summary>
    /// Creates a standard vertical page stack container.
    /// </summary>
    /// <returns>
    /// Configured <see cref="StackPanel"/>.
    /// </returns>
    private static StackPanel CreatePageStack() =>
        new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 18.0,
            Padding = new Thickness(28, 24, 28, 32),
        };

    /// <summary>
    /// Creates a standard wrapping horizontal showcase row.
    /// </summary>
    /// <returns>
    /// Configured <see cref="WrapPanel"/>.
    /// </returns>
    private static WrapPanel CreateWrapRow() =>
        new() { Orientation = Orientation.Horizontal, Spacing = 10.0 };
}
