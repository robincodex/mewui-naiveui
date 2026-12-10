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

        // DatePicker complete showcase matching n-date-picker.
        NaiveText dateReadout = new NaiveText("DatePicker: 2026-12-09").SetDepth(
            NaiveTypographyDepth.Depth3
        );

        DateOnly todayDate = DateOnly.FromDateTime(DateTime.Today);

        NaiveDatePicker basicDatePicker = new NaiveDatePicker(
            NaiveDatePickerType.Date
        ).SetShortcuts([
            NaiveDateShortcut.ForDate("Today", () => DateTime.Today),
            NaiveDateShortcut.ForDate("Yesterday", () => DateTime.Today.AddDays(-1)),
        ]);
        basicDatePicker.SelectedDate = new DateOnly(2026, 12, 9);
        basicDatePicker.SelectedDateChanged += d =>
            dateReadout.Text = $"Date: {(d.HasValue ? d.Value.ToString("yyyy-MM-dd") : "(none)")}";

        NaiveDatePicker dateTimePicker = new NaiveDatePicker(NaiveDatePickerType.DateTime)
            .SetPlaceholder("Select date & time")
            .SetShortcuts([NaiveDateShortcut.ForDate("Now", () => DateTime.Now)]);
        dateTimePicker.SelectedDateTime = new DateTime(2026, 12, 9, 14, 30, 0);
        dateTimePicker.SelectedDateTimeChanged += dt =>
            dateReadout.Text =
                $"DateTime: {(dt.HasValue ? dt.Value.ToString("yyyy-MM-dd HH:mm:ss") : "(none)")}";

        NaiveDatePicker rangePicker = new NaiveDatePicker(
            NaiveDatePickerType.DateRange
        ).SetShortcuts([
            NaiveDateShortcut.ForRange("Last 7 Days", () =>
                (DateTime.Today.AddDays(-6), DateTime.Today)
            ),
            NaiveDateShortcut.ForRange("This Month", () =>
                (
                    new DateTime(todayDate.Year, todayDate.Month, 1),
                    new DateTime(
                        todayDate.Year,
                        todayDate.Month,
                        DateTime.DaysInMonth(todayDate.Year, todayDate.Month)
                    )
                )
            ),
        ]);
        rangePicker.SelectedRange = (new DateTime(2026, 12, 5), new DateTime(2026, 12, 18));
        rangePicker.SelectedRangeChanged += r =>
            dateReadout.Text = r.HasValue
                ? $"DateRange: {r.Value.Start:yyyy-MM-dd} - {r.Value.End:yyyy-MM-dd}"
                : "DateRange: (none)";

        NaiveDatePicker dateTimeRangePicker = new NaiveDatePicker(
            NaiveDatePickerType.DateTimeRange
        );
        dateTimeRangePicker.SelectedRange = (
            new DateTime(2026, 12, 9, 9, 0, 0),
            new DateTime(2026, 12, 12, 18, 0, 0)
        );

        WrapPanel primaryDateRow = CreateWrapRow();
        primaryDateRow.Add(basicDatePicker);
        primaryDateRow.Add(dateTimePicker);
        primaryDateRow.Add(rangePicker);
        primaryDateRow.Add(dateTimeRangePicker);

        WrapPanel unitDateRow = CreateWrapRow();
        NaiveDatePicker monthPicker = new NaiveDatePicker(NaiveDatePickerType.Month).SetPlaceholder(
            "Select month"
        );
        monthPicker.SelectedDate = new DateOnly(2026, 12, 1);

        NaiveDatePicker yearPicker = new NaiveDatePicker(NaiveDatePickerType.Year).SetPlaceholder(
            "Select year"
        );
        yearPicker.SelectedDate = new DateOnly(2026, 1, 1);

        NaiveDatePicker quarterPicker = new NaiveDatePicker(
            NaiveDatePickerType.Quarter
        ).SetPlaceholder("Select quarter");
        quarterPicker.SelectedDate = new DateOnly(2026, 10, 1);

        NaiveDatePicker weekPicker = new NaiveDatePicker(NaiveDatePickerType.Week).SetPlaceholder(
            "Select week"
        );
        weekPicker.SelectedDate = new DateOnly(2026, 12, 9);

        unitDateRow.Add(monthPicker);
        unitDateRow.Add(yearPicker);
        unitDateRow.Add(quarterPicker);
        unitDateRow.Add(weekPicker);

        WrapPanel dateStatesRow = CreateWrapRow();
        NaiveDatePicker disabledPastPicker = new NaiveDatePicker(NaiveDatePickerType.Date)
            .SetPlaceholder("Weekends disabled")
            .SetDateDisabled(d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);

        NaiveDatePicker smallDatePicker = new NaiveDatePicker(NaiveDatePickerType.Date)
            .SetSize(NaiveSize.Small)
            .SetPlaceholder("Small 28px");
        smallDatePicker.SetWidth(160.0);

        NaiveDatePicker warnDatePicker = new NaiveDatePicker(NaiveDatePickerType.Date)
            .SetStatus(NaiveStatus.Warning)
            .SetPlaceholder("Warning status");
        warnDatePicker.SetWidth(160.0);

        NaiveDatePicker errDatePicker = new NaiveDatePicker(NaiveDatePickerType.Date)
            .SetStatus(NaiveStatus.Error)
            .SetPlaceholder("Error status");
        errDatePicker.SetWidth(160.0);

        NaiveDatePicker disabledDatePicker = new NaiveDatePicker(
            NaiveDatePickerType.Date
        ).Disabled();
        disabledDatePicker.SelectedDate = new DateOnly(2026, 12, 9);
        disabledDatePicker.SetWidth(160.0);

        dateStatesRow.Add(disabledPastPicker);
        dateStatesRow.Add(smallDatePicker);
        dateStatesRow.Add(warnDatePicker);
        dateStatesRow.Add(errDatePicker);
        dateStatesRow.Add(disabledDatePicker);

        NaiveDatePicker inlinePanel = new NaiveDatePicker(NaiveDatePickerType.Date)
            .AsPanel()
            .SetShortcuts([NaiveDateShortcut.ForDate("Today", () => DateTime.Today)]);
        inlinePanel.SelectedDate = new DateOnly(2026, 12, 9);
        inlinePanel.SelectedDateChanged += d =>
            dateReadout.Text =
                $"Inline Panel: {(d.HasValue ? d.Value.ToString("yyyy-MM-dd") : "(none)")}";

        StackPanel dtStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        dtStack.Add(primaryDateRow);
        dtStack.Add(unitDateRow);
        dtStack.Add(dateStatesRow);
        dtStack.Add(dateReadout);
        dtStack.Add(new NaiveDivider("Inline Panel Mode"));
        dtStack.Add(inlinePanel);
        page.Add(new NaiveCard("NaiveDatePicker Complete Variants (n-date-picker)").Body(dtStack));

        // TimePicker complete showcase matching n-time-picker.
        NaiveText timeReadout = new NaiveText("Selected Time: 12:30:00").SetDepth(
            NaiveTypographyDepth.Depth3
        );

        NaiveTimePicker basicTime = new NaiveTimePicker().SetActions(
            NaiveTimePickerActions.Clear
                | NaiveTimePickerActions.Now
                | NaiveTimePickerActions.Confirm
        );
        basicTime.SelectedTime = new TimeOnly(12, 30, 0);
        basicTime.SelectedTimeChanged += t =>
            timeReadout.Text =
                $"24-Hour Time: {(t.HasValue ? t.Value.ToString("HH:mm:ss") : "(none)")}";

        NaiveTimePicker twelveHourTime = new NaiveTimePicker()
            .SetUse12Hours()
            .SetPlaceholder("12-hour AM/PM");
        twelveHourTime.SelectedTime = new TimeOnly(14, 15, 0);
        twelveHourTime.SelectedTimeChanged += t =>
            timeReadout.Text =
                $"12-Hour Time: {(t.HasValue ? twelveHourTime.GetFormattedText() : "(none)")}";

        NaiveTimePicker hmOnlyTime = new NaiveTimePicker()
            .SetFormat("HH:mm")
            .SetPlaceholder("HH:mm (2 columns)")
            .SetActions(NaiveTimePickerActions.Now);
        hmOnlyTime.SelectedTime = new TimeOnly(9, 45, 0);

        NaiveTimePicker steppedTime = new NaiveTimePicker()
            .SetSteps(hourStep: 1, minuteStep: 15, secondStep: 30)
            .SetPlaceholder("15m / 30s steps");
        steppedTime.SelectedTime = new TimeOnly(10, 30, 0);

        NaiveTimePicker restrictedTime = new NaiveTimePicker()
            .SetPlaceholder("Business hours (09:00-18:00)")
            .SetDisabledTime(
                isHourDisabled: h => h < 9 || h > 18,
                isMinuteDisabled: (m, h) => h == 18 && m > 0
            );
        restrictedTime.Width = 220.0;

        WrapPanel timePrimaryRow = CreateWrapRow();
        timePrimaryRow.Add(basicTime);
        timePrimaryRow.Add(twelveHourTime);
        timePrimaryRow.Add(hmOnlyTime);
        timePrimaryRow.Add(steppedTime);
        timePrimaryRow.Add(restrictedTime);

        WrapPanel timeStatesRow = CreateWrapRow();
        NaiveTimePicker smallTime = new NaiveTimePicker()
            .SetSize(NaiveSize.Small)
            .SetPlaceholder("Small 28px");
        smallTime.Width = 160.0;

        NaiveTimePicker warnTime = new NaiveTimePicker()
            .SetStatus(NaiveStatus.Warning)
            .SetPlaceholder("Warning status");
        warnTime.Width = 160.0;

        NaiveTimePicker errTime = new NaiveTimePicker()
            .SetStatus(NaiveStatus.Error)
            .SetPlaceholder("Error status");
        errTime.Width = 160.0;

        NaiveTimePicker disabledTime = new NaiveTimePicker().Disabled();
        disabledTime.SelectedTime = new TimeOnly(12, 30, 0);
        disabledTime.Width = 160.0;

        timeStatesRow.Add(smallTime);
        timeStatesRow.Add(warnTime);
        timeStatesRow.Add(errTime);
        timeStatesRow.Add(disabledTime);

        StackPanel timeStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        timeStack.Add(timePrimaryRow);
        timeStack.Add(timeStatesRow);
        timeStack.Add(timeReadout);
        page.Add(
            new NaiveCard("NaiveTimePicker Complete Variants (n-time-picker)").Body(timeStack)
        );

        // Cascader complete showcase matching n-cascader.
        NaiveText cascaderReadout = new NaiveText("Selected: (none)").SetDepth(
            NaiveTypographyDepth.Depth3
        );

        WrapPanel cascaderPrimaryRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
        };

        NaiveCascader hoverCascader = new NaiveCascader()
            .SetPlaceholder("Hover Expand + Filterable...")
            .SetExpandTrigger(NaiveCascaderExpandTrigger.Hover)
            .Filterable()
            .SetOptions(BuildRegionOptions());
        hoverCascader.Width = 280.0;
        hoverCascader.SelectionChanged += path =>
        {
            string summary =
                path.Count > 0 ? string.Join(" / ", path.Select(p => p.Label)) : "(none)";
            cascaderReadout.Text = $"Single Selected: {summary}";
        };

        NaiveCascader multiCascader = new NaiveCascader()
            .SetPlaceholder("Multiple + Cascade + MaxTagCount...")
            .Multiple()
            .Filterable()
            .SetCheckStrategy(NaiveCascaderCheckStrategy.Child)
            .SetMaxTagCount(2)
            .SetShowPath(false)
            .SetOptions(BuildRegionOptions())
            .SelectValues(["hz", "nb", "sf"]);
        multiCascader.Width = 300.0;
        multiCascader.MultipleSelectionChanged += vals =>
        {
            cascaderReadout.Text =
                vals.Count > 0
                    ? $"Multiple Selected ({vals.Count}): {string.Join(", ", vals)}"
                    : "Multiple Selected: (none)";
        };

        cascaderPrimaryRow.Add(hoverCascader);
        cascaderPrimaryRow.Add(multiCascader);

        WrapPanel cascaderAdvancedRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
        };

        NaiveCascader checkAllCascader = new NaiveCascader()
            .SetPlaceholder("CheckStrategy.All + Action Footer...")
            .SetCheckStrategy(NaiveCascaderCheckStrategy.All)
            .SetSeparator(" > ")
            .SetOptions(BuildRegionOptions());
        checkAllCascader.Width = 280.0;
        checkAllCascader.SetAction(
            new NaiveText("Tip: Click any parent or leaf node to select.").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        checkAllCascader.SelectionChanged += path =>
        {
            string summary =
                path.Count > 0 ? string.Join(" > ", path.Select(p => p.Label)) : "(none)";
            cascaderReadout.Text = $"Any-Level Selected: {summary}";
        };

        NaiveCascader remoteCascader = new NaiveCascader()
            .SetPlaceholder("Remote Async Lazy Load...")
            .SetOptions([
                new NaiveCascaderOption("region-asia", "Asia (Lazy)", isLeaf: false),
                new NaiveCascaderOption("region-eu", "Europe (Lazy)", isLeaf: false),
            ])
            .Remote(async node =>
            {
                await Task.Delay(450);
                if (node.Value == "region-asia")
                {
                    node.SetChildren([
                        new NaiveCascaderOption("tokyo", "Tokyo", isLeaf: true),
                        new NaiveCascaderOption("singapore", "Singapore", isLeaf: true),
                        new NaiveCascaderOption("seoul", "Seoul", isLeaf: true),
                    ]);
                }
                else
                {
                    node.SetChildren([
                        new NaiveCascaderOption("berlin", "Berlin", isLeaf: true),
                        new NaiveCascaderOption("zurich", "Zurich", isLeaf: true),
                    ]);
                }
            });
        remoteCascader.Width = 280.0;
        remoteCascader.SelectionChanged += path =>
        {
            if (path.Count > 0)
            {
                NaiveMessage.Success(
                    owner,
                    $"Remote loaded & selected: {string.Join(" / ", path.Select(p => p.Label))}"
                );
            }
        };

        cascaderAdvancedRow.Add(checkAllCascader);
        cascaderAdvancedRow.Add(remoteCascader);

        WrapPanel cascaderStatesRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
        };
        NaiveCascader smallCascader = new NaiveCascader()
            .SetSize(NaiveSize.Small)
            .SetPlaceholder("Small 28px")
            .SetOptions(BuildRegionOptions());
        smallCascader.Width = 175.0;

        NaiveCascader warnCascader = new NaiveCascader()
            .SetStatus(NaiveStatus.Warning)
            .SetPlaceholder("Warning status")
            .SetOptions(BuildRegionOptions());
        warnCascader.Width = 175.0;

        NaiveCascader errCascader = new NaiveCascader()
            .SetStatus(NaiveStatus.Error)
            .SetPlaceholder("Error status")
            .SetOptions(BuildRegionOptions());
        errCascader.Width = 175.0;

        NaiveCascader disabledCascader = new NaiveCascader()
            .SetOptions(BuildRegionOptions())
            .Disabled();
        disabledCascader.SelectByValue("hz");
        disabledCascader.Width = 175.0;

        cascaderStatesRow.Add(smallCascader);
        cascaderStatesRow.Add(warnCascader);
        cascaderStatesRow.Add(errCascader);
        cascaderStatesRow.Add(disabledCascader);

        StackPanel cascaderStack = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        cascaderStack.Add(cascaderPrimaryRow);
        cascaderStack.Add(cascaderAdvancedRow);
        cascaderStack.Add(cascaderStatesRow);
        cascaderStack.Add(cascaderReadout);
        page.Add(new NaiveCard("NaiveCascader Complete Variants (n-cascader)").Body(cascaderStack));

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
    /// Builds the interactive <see cref="NaiveSlider"/> showcase mirroring NaiveUI web <c>n-slider</c> demos.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast feedback on drag events.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildSliderShowcase(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("Slider (NaiveSlider)", 2).PrefixBar());

        // 1. Basic single-thumb slider synchronized with NaiveInputNumber + disabled preview.
        NaiveText basicReadout = new NaiveText("Value: 30").SetDepth(NaiveTypographyDepth.Depth3);
        NaiveSlider basicSlider = new NaiveSlider(30.0).SetStep(1.0);
        NaiveInputNumber syncedNumber = new NaiveInputNumber(30m)
            .SetRange(0m, 100m)
            .SetSize(NaiveSize.Small);
        syncedNumber.Width = 110.0;

        bool syncingBasic = false;
        basicSlider.ValueChanged += v =>
        {
            basicReadout.Text = $"Value: {v:0.##}";
            if (!syncingBasic)
            {
                syncingBasic = true;
                syncedNumber.Value = (decimal)v;
                syncingBasic = false;
            }
        };
        syncedNumber.ValueChanged += v =>
        {
            if (!syncingBasic && v.HasValue)
            {
                syncingBasic = true;
                basicSlider.Value = (double)v.Value;
                syncingBasic = false;
            }
        };

        StackPanel basicPair = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        basicSlider.Width = 360.0;
        basicPair.Add(basicSlider);
        basicPair.Add(syncedNumber);

        NaiveSlider disabledSlider = new NaiveSlider(42.0).Disabled();
        disabledSlider.Width = 360.0;

        StackPanel basicBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        basicBody.Add(basicPair);
        basicBody.Add(basicReadout);
        basicBody.Add(new NaiveText("Disabled:").SetDepth(NaiveTypographyDepth.Depth3));
        basicBody.Add(disabledSlider);
        page.Add(new NaiveCard("Basic & InputNumber Sync").Body(basicBody));

        // 2. Dual-thumb range selection.
        NaiveText rangeReadout = new NaiveText(
            "Range: [20, 70]  |  Step 5 Range: [15, 85]"
        ).SetDepth(NaiveTypographyDepth.Depth3);
        NaiveSlider rangeSlider = new((20.0, 70.0));
        rangeSlider.Width = 420.0;
        NaiveSlider steppedRangeSlider = new NaiveSlider((15.0, 85.0)).SetStep(5.0);
        steppedRangeSlider.Width = 420.0;

        void UpdateRangeReadout() =>
            rangeReadout.Text =
                $"Range: [{rangeSlider.RangeStart:0.##}, {rangeSlider.RangeEnd:0.##}]  |  Step 5 Range: [{steppedRangeSlider.RangeStart:0.##}, {steppedRangeSlider.RangeEnd:0.##}]";

        rangeSlider.RangeValueChanged += (_, _) => UpdateRangeReadout();
        steppedRangeSlider.RangeValueChanged += (_, _) => UpdateRangeReadout();

        StackPanel rangeBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        rangeBody.Add(rangeSlider);
        rangeBody.Add(steppedRangeSlider);
        rangeBody.Add(rangeReadout);
        page.Add(new NaiveCard("Range Selection (Dual Thumbs & Smooth Crossing)").Body(rangeBody));

        // 3. Marks, custom step, and step="mark" (StepToMarks).
        Dictionary<double, string> tempMarks = new()
        {
            [0.0] = "0°C",
            [20.0] = "20°C",
            [37.0] = "37°C",
            [100.0] = "100°C",
        };
        NaiveText marksReadout = new NaiveText("Step 10: 30°C  |  Snap to Marks: 37°C").SetDepth(
            NaiveTypographyDepth.Depth3
        );

        NaiveSlider markedSlider = new NaiveSlider(30.0)
            .SetStep(10.0)
            .SetMarks(tempMarks)
            .SetFormatTooltip(v => $"{v:0}°C");
        markedSlider.Width = 440.0;

        NaiveSlider markOnlySlider = new NaiveSlider(37.0)
            .SetMarks(tempMarks)
            .SnapToMarks()
            .SetFormatTooltip(v => $"{v:0}°C");
        markOnlySlider.Width = 440.0;

        void UpdateMarksReadout() =>
            marksReadout.Text =
                $"Step 10: {markedSlider.Value:0}°C  |  Snap to Marks: {markOnlySlider.Value:0}°C";

        markedSlider.ValueChanged += _ => UpdateMarksReadout();
        markOnlySlider.ValueChanged += _ => UpdateMarksReadout();

        StackPanel marksBody = new() { Orientation = Orientation.Vertical, Spacing = 14.0 };
        marksBody.Add(
            new NaiveText("Step = 10 with temperature marks:").SetDepth(NaiveTypographyDepth.Depth3)
        );
        marksBody.Add(markedSlider);
        marksBody.Add(
            new NaiveText("StepToMarks (step=\"mark\") — snaps strictly to marks:").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        marksBody.Add(markOnlySlider);
        marksBody.Add(marksReadout);
        page.Add(new NaiveCard("Marks & Discrete Stepping").Body(marksBody));

        // 4. Custom tooltips, always-visible tooltips, placement, and disabled tooltips.
        NaiveSlider formattedSlider = new NaiveSlider(65.0)
            .SetFormatTooltip(v => $"{v:0}%")
            .SetTooltipPlacement(NaiveSliderTooltipPlacement.Bottom);
        formattedSlider.Width = 420.0;

        NaiveSlider alwaysTipSlider = new NaiveSlider(50.0)
            .AlwaysShowTooltip(true)
            .SetFormatTooltip(v => $"{v:0}px");
        alwaysTipSlider.Width = 420.0;
        alwaysTipSlider.Margin = new Thickness(0, 28, 0, 0);

        NaiveSlider noTipSlider = new NaiveSlider(40.0).Tooltip(false);
        noTipSlider.Width = 420.0;

        StackPanel tooltipBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        tooltipBody.Add(
            new NaiveText("FormatTooltip (\"%\") + Bottom Placement (hover or drag):").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        tooltipBody.Add(formattedSlider);
        tooltipBody.Add(
            new NaiveText("AlwaysShowTooltip = true (scroll-aware overlay):").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        tooltipBody.Add(alwaysTipSlider);
        tooltipBody.Add(
            new NaiveText("TooltipEnabled = false:").SetDepth(NaiveTypographyDepth.Depth3)
        );
        tooltipBody.Add(noTipSlider);
        page.Add(new NaiveCard("Tooltips (Format, Placement & Always Show)").Body(tooltipBody));

        // 5. Reverse direction.
        NaiveSlider reverseSingle = new NaiveSlider(35.0).Reverse();
        reverseSingle.Width = 420.0;
        NaiveSlider reverseRange = new NaiveSlider((20.0, 65.0)).Reverse();
        reverseRange.Width = 420.0;

        StackPanel reverseBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        reverseBody.Add(
            new NaiveText("Reversed single & range (right-to-left):").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        reverseBody.Add(reverseSingle);
        reverseBody.Add(reverseRange);
        page.Add(new NaiveCard("Reverse Direction").Body(reverseBody));

        // 6. Vertical sliders (single, range, marks, reversed).
        Dictionary<double, string> verticalMarks = new()
        {
            [0.0] = "0%",
            [50.0] = "50%",
            [100.0] = "100%",
        };

        NaiveSlider vSingle = new NaiveSlider(45.0).Vertical();
        vSingle.Height = 170.0;

        NaiveSlider vRange = new NaiveSlider((20.0, 75.0)).Vertical();
        vRange.Height = 170.0;

        NaiveSlider vMarks = new NaiveSlider(60.0)
            .Vertical()
            .SetMarks(verticalMarks)
            .SetFormatTooltip(v => $"{v:0}%");
        vMarks.Height = 170.0;

        NaiveSlider vReverse = new NaiveSlider(30.0).Vertical().Reverse();
        vReverse.Height = 170.0;

        StackPanel verticalRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 44.0,
            Padding = new Thickness(12, 8, 12, 8),
        };
        verticalRow.Add(WrapVerticalDemo("Single", vSingle));
        verticalRow.Add(WrapVerticalDemo("Range", vRange));
        verticalRow.Add(WrapVerticalDemo("Marks", vMarks));
        verticalRow.Add(WrapVerticalDemo("Reverse", vReverse));
        page.Add(new NaiveCard("Vertical Orientation").Body(verticalRow));

        // 7. Custom thumb (#thumb), semantic statuses, and DragStarted / DragEnded lifecycle.
        NaiveSlider iconThumbSlider = new NaiveSlider(55.0).SetThumbIcon(NaiveIconKind.Star);
        iconThumbSlider.HandleSize = 22.0;
        iconThumbSlider.Width = 420.0;

        NaiveSlider customThumbSlider = new NaiveSlider(72.0)
            .SetStatus(NaiveStatus.Info)
            .SetRenderThumb(
                (ctx, rect, state) =>
                {
                    Color accent = state.Palette.Info;
                    ctx.FillRoundedRectangle(rect, 6.0, 6.0, accent);
                    double inner = rect.Width * 0.42;
                    Rect dot = new(
                        rect.X + (rect.Width - inner) * 0.5,
                        rect.Y + (rect.Height - inner) * 0.5,
                        inner,
                        inner
                    );
                    ctx.FillEllipse(dot, Color.FromHex("#FFFFFF"));
                }
            );
        customThumbSlider.HandleSize = 20.0;
        customThumbSlider.Width = 420.0;

        NaiveText dragStatus = new NaiveText("Drag lifecycle: idle (0 commits)").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        int dragCommits = 0;
        NaiveSlider dragEventSlider = new NaiveSlider(40.0).SetStatus(NaiveStatus.Warning);
        dragEventSlider.Width = 420.0;
        dragEventSlider.DragStarted += () =>
            dragStatus.Text = $"Drag lifecycle: dragging... ({dragCommits} commits)";
        dragEventSlider.DragEnded += () =>
        {
            dragCommits++;
            dragStatus.Text =
                $"Drag lifecycle: committed {dragEventSlider.Value:0.##} ({dragCommits} commits)";
            NaiveMessage.Info(owner, $"Slider committed value: {dragEventSlider.Value:0.##}");
        };

        StackPanel customBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        customBody.Add(
            new NaiveText("ThumbIcon (NaiveIconKind.Star):").SetDepth(NaiveTypographyDepth.Depth3)
        );
        customBody.Add(iconThumbSlider);
        customBody.Add(
            new NaiveText("Custom RenderThumb (#thumb) + Info status:").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        customBody.Add(customThumbSlider);
        customBody.Add(
            new NaiveText("Warning status + DragStarted / DragEnded events:").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        customBody.Add(dragEventSlider);
        customBody.Add(dragStatus);
        page.Add(new NaiveCard("Custom Thumb, Semantic Status & Drag Events").Body(customBody));

        return page;
    }

    /// <summary>
    /// Builds the interactive <see cref="NaiveTreeSelect"/> showcase mirroring NaiveUI web <c>n-tree-select</c> demos.
    /// </summary>
    /// <param name="owner">
    /// Host gallery window for toast feedback.
    /// </param>
    /// <returns>
    /// Root section element.
    /// </returns>
    internal static Element BuildTreeSelectShowcase(Window owner)
    {
        StackPanel page = CreatePageStack();
        page.Add(new NaiveHeading("TreeSelect (NaiveTreeSelect)", 2).PrefixBar());

        // 1. Basic single selection, ShowPath, ShowLine, and Clearable.
        NaiveText basicReadout = new NaiveText("Selected: Drive My Car (drive-my-car)").SetDepth(
            NaiveTypographyDepth.Depth3
        );
        NaiveTreeSelect basicTree = new NaiveTreeSelect("Select a song or album")
            .SetOptions(BuildSampleTreeSelectOptions())
            .ExpandAll()
            .Clearable()
            .SetValue("drive-my-car");
        basicTree.Width = 340.0;
        basicTree.ValueChanged += (key, opt) =>
            basicReadout.Text = opt is not null
                ? $"Selected: {opt.Label} ({key})"
                : "Selected: (none)";

        NaiveSwitch showPathToggle = new NaiveSwitch(false);
        showPathToggle.CheckedChanged += on => basicTree.ShowPath = on;
        NaiveSwitch showLineToggle = new NaiveSwitch(false);
        showLineToggle.CheckedChanged += on => basicTree.ShowLine = on;

        StackPanel toggleRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        toggleRow.Add(new NaiveText("Show Path:"));
        toggleRow.Add(showPathToggle);
        toggleRow.Add(new NaiveText("Show Line:"));
        toggleRow.Add(showLineToggle);

        StackPanel basicBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        basicBody.Add(toggleRow);
        basicBody.Add(basicTree);
        basicBody.Add(basicReadout);
        page.Add(new NaiveCard("Basic, ShowPath, ShowLine & Clearable").Body(basicBody));

        // 2. Multiple, Checkable, Cascade, CheckStrategy, and Responsive MaxTagCount.
        NaiveText multiReadout = new NaiveText(
            "Effective Keys (All): [drive-my-car, norwegian-wood]"
        ).SetDepth(NaiveTypographyDepth.Depth3);

        NaiveTreeSelect checkableTree = new NaiveTreeSelect("Select multiple nodes")
            .SetOptions(BuildSampleTreeSelectOptions())
            .Multiple()
            .Checkable()
            .Cascade()
            .ExpandAll()
            .Clearable()
            .SetValues(["drive-my-car", "norwegian-wood"]);
        checkableTree.Width = 420.0;

        void RefreshMultiReadout() =>
            multiReadout.Text =
                $"Effective Keys ({checkableTree.CheckStrategy}): [{string.Join(", ", checkableTree.Values)}]";

        checkableTree.ValuesChanged += (_, _) => RefreshMultiReadout();

        NaiveSwitch cascadeToggle = new NaiveSwitch(true);
        cascadeToggle.CheckedChanged += on =>
        {
            checkableTree.Cascade(on);
            RefreshMultiReadout();
        };

        NaiveButton strategyAll = new NaiveButton("All").Size(NaiveSize.Tiny).Secondary();
        NaiveButton strategyParent = new NaiveButton("Parent").Size(NaiveSize.Tiny).Secondary();
        NaiveButton strategyChild = new NaiveButton("Child").Size(NaiveSize.Tiny).Secondary();
        strategyAll.Click += () =>
        {
            checkableTree.CheckStrategy = NaiveTreeSelectCheckStrategy.All;
            RefreshMultiReadout();
        };
        strategyParent.Click += () =>
        {
            checkableTree.CheckStrategy = NaiveTreeSelectCheckStrategy.Parent;
            RefreshMultiReadout();
        };
        strategyChild.Click += () =>
        {
            checkableTree.CheckStrategy = NaiveTreeSelectCheckStrategy.Child;
            RefreshMultiReadout();
        };

        StackPanel multiControls = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        multiControls.Add(new NaiveText("Cascade:"));
        multiControls.Add(cascadeToggle);
        multiControls.Add(new NaiveText("Strategy:"));
        multiControls.Add(
            new NaiveButtonGroup().Add(strategyAll).Add(strategyParent).Add(strategyChild)
        );

        NaiveTreeSelect responsiveTree = new NaiveTreeSelect("Responsive single-row tags")
            .SetOptions(BuildSampleTreeSelectOptions())
            .Multiple()
            .Checkable()
            .ExpandAll()
            .ResponsiveMaxTagCount()
            .Clearable()
            .SetValues(["drive-my-car", "norwegian-wood", "nowhere-man", "michelle"]);
        responsiveTree.Width = 340.0;

        StackPanel multiBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        multiBody.Add(multiControls);
        multiBody.Add(checkableTree);
        multiBody.Add(multiReadout);
        multiBody.Add(
            new NaiveText("Responsive MaxTagCount (single-row +N collapse):").SetDepth(
                NaiveTypographyDepth.Depth3
            )
        );
        multiBody.Add(responsiveTree);
        page.Add(new NaiveCard("Multiple, Checkable, Cascade & CheckStrategy").Body(multiBody));

        // 3. Inline Filterable & Async Lazy Loading (OnLoad).
        NaiveTreeSelect filterableTree = new NaiveTreeSelect("Type to filter tree nodes...")
            .SetOptions(BuildSampleTreeSelectOptions())
            .Filterable()
            .Clearable()
            .WithShowPath();
        filterableTree.Width = 340.0;

        NaiveTreeSelect asyncTree = new NaiveTreeSelect("Expand branches to lazy-load")
            .SetOptions([
                new NaiveTreeSelectOption(
                    "region-cn",
                    "China (Lazy)",
                    isLeaf: false,
                    prefixIcon: NaiveIconKind.Info
                ),
                new NaiveTreeSelectOption(
                    "region-us",
                    "United States (Lazy)",
                    isLeaf: false,
                    prefixIcon: NaiveIconKind.Info
                ),
            ])
            .SetOnLoad(async node =>
            {
                await Task.Delay(500);
                if (node.Key == "region-cn")
                {
                    node.SetChildren([
                        new NaiveTreeSelectOption(
                            "cn-hz",
                            "Hangzhou",
                            prefixIcon: NaiveIconKind.File
                        ),
                        new NaiveTreeSelectOption(
                            "cn-sh",
                            "Shanghai",
                            prefixIcon: NaiveIconKind.File
                        ),
                        new NaiveTreeSelectOption(
                            "cn-sz",
                            "Shenzhen",
                            prefixIcon: NaiveIconKind.File
                        ),
                    ]);
                }
                else
                {
                    node.SetChildren([
                        new NaiveTreeSelectOption(
                            "us-sf",
                            "San Francisco",
                            prefixIcon: NaiveIconKind.File
                        ),
                        new NaiveTreeSelectOption(
                            "us-sea",
                            "Seattle",
                            prefixIcon: NaiveIconKind.File
                        ),
                    ]);
                }
            })
            .Clearable();
        asyncTree.Width = 340.0;

        WrapPanel filterAsyncRow = CreateWrapRow();
        filterAsyncRow.Add(filterableTree);
        filterAsyncRow.Add(asyncTree);
        page.Add(new NaiveCard("Filterable & Async Lazy Loading (OnLoad)").Body(filterAsyncRow));

        // 4. Override Node Click Behavior (parent clicks expand; only leaves select) + Slots (#header / #action / #empty).
        NaiveTreeSelect leafOnlyTree = new NaiveTreeSelect(
            "Click branches to expand, leaves to select"
        )
            .SetOptions(BuildSampleTreeSelectOptions())
            .WithShowLine()
            .Clearable()
            .SetOverrideNodeClickBehavior(opt =>
                opt.CanExpand
                    ? NaiveTreeSelectNodeClickAction.ToggleExpand
                    : NaiveTreeSelectNodeClickAction.ToggleSelect
            );
        leafOnlyTree.Width = 340.0;

        NaiveTreeSelect slottedTree = new NaiveTreeSelect("With #header & #action slots")
            .SetOptions(BuildSampleTreeSelectOptions())
            .ExpandAll()
            .Multiple()
            .Checkable()
            .Cascade()
            .Clearable();
        slottedTree.Width = 340.0;

        NaiveButton expandAllBtn = new NaiveButton("Expand All").Size(NaiveSize.Tiny).Secondary();
        expandAllBtn.Click += () => slottedTree.ExpandAllNodes();
        NaiveButton clearAllBtn = new NaiveButton("Clear")
            .Size(NaiveSize.Tiny)
            .Type(NaiveButtonType.Warning)
            .Secondary();
        clearAllBtn.Click += () =>
        {
            slottedTree.Clear();
            NaiveMessage.Info(owner, "Cleared TreeSelect selection");
        };

        StackPanel actionFooter = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8.0,
            Padding = new Thickness(10, 6, 10, 6),
        };
        actionFooter.Add(expandAllBtn);
        actionFooter.Add(clearAllBtn);

        slottedTree
            .SetHeader(
                new NaiveText("Catalog Tree")
                {
                    Margin = new Thickness(10, 6, 10, 6),
                    FontWeight = FontWeight.SemiBold,
                }
            )
            .SetAction(actionFooter);

        WrapPanel behaviorRow = CreateWrapRow();
        behaviorRow.Add(leafOnlyTree);
        behaviorRow.Add(slottedTree);
        page.Add(
            new NaiveCard("Override Node Click Behavior & #header / #action Slots").Body(
                behaviorRow
            )
        );

        // 5. Sizes, Statuses, Disabled & NaiveInputGroup Joining.
        WrapPanel sizeRow = CreateWrapRow();
        foreach (NaiveSize sz in Enum.GetValues<NaiveSize>())
        {
            NaiveTreeSelect ts = new NaiveTreeSelect($"{sz} Size")
                .SetSize(sz)
                .SetOptions(BuildSampleTreeSelectOptions());
            ts.Width = 175.0;
            sizeRow.Add(ts);
        }

        WrapPanel statusRow = CreateWrapRow();
        NaiveTreeSelect warnTree = new NaiveTreeSelect("Warning status")
            .SetStatus(NaiveStatus.Warning)
            .SetOptions(BuildSampleTreeSelectOptions());
        warnTree.Width = 200.0;
        NaiveTreeSelect errTree = new NaiveTreeSelect("Error status")
            .SetStatus(NaiveStatus.Error)
            .SetOptions(BuildSampleTreeSelectOptions());
        errTree.Width = 200.0;
        NaiveTreeSelect disabledTree = new NaiveTreeSelect("Disabled")
            .SetOptions(BuildSampleTreeSelectOptions())
            .SetValue("drive-my-car")
            .Disabled();
        disabledTree.Width = 200.0;
        statusRow.Add(warnTree);
        statusRow.Add(errTree);
        statusRow.Add(disabledTree);

        NaiveTreeSelect groupTree = new NaiveTreeSelect("Select department")
            .SetOptions(BuildSampleTreeSelectOptions())
            .ExpandAll();
        groupTree.Width = 240.0;
        NaiveInputGroup joinedGroup = new NaiveInputGroup()
            .Add(new NaiveInputGroupLabel("Dept"))
            .Add(groupTree)
            .Add(new NaiveButton("Apply").Type(NaiveButtonType.Primary));

        StackPanel miscBody = new() { Orientation = Orientation.Vertical, Spacing = 12.0 };
        miscBody.Add(sizeRow);
        miscBody.Add(statusRow);
        miscBody.Add(
            new NaiveText("Joined inside NaiveInputGroup:").SetDepth(NaiveTypographyDepth.Depth3)
        );
        miscBody.Add(joinedGroup);
        page.Add(new NaiveCard("Sizes, Statuses, Disabled & InputGroup").Body(miscBody));

        return page;
    }

    /// <summary>
    /// Builds a hierarchical sample option tree used across <see cref="NaiveTreeSelect"/> demos.
    /// </summary>
    /// <returns>
    /// Root tree options.
    /// </returns>
    private static List<NaiveTreeSelectOption> BuildSampleTreeSelectOptions() =>
        [
            new NaiveTreeSelectOption(
                "rubber-soul",
                "Rubber Soul",
                [
                    new NaiveTreeSelectOption(
                        "side-a",
                        "Side A",
                        [
                            new NaiveTreeSelectOption(
                                "drive-my-car",
                                "Drive My Car",
                                prefixIcon: NaiveIconKind.Star
                            ),
                            new NaiveTreeSelectOption(
                                "norwegian-wood",
                                "Norwegian Wood",
                                prefixIcon: NaiveIconKind.Star
                            ),
                            new NaiveTreeSelectOption(
                                "nowhere-man",
                                "Nowhere Man",
                                prefixIcon: NaiveIconKind.Star
                            ),
                        ]
                    ),
                    new NaiveTreeSelectOption(
                        "side-b",
                        "Side B",
                        [
                            new NaiveTreeSelectOption("michelle", "Michelle"),
                            new NaiveTreeSelectOption("in-my-life", "In My Life"),
                            new NaiveTreeSelectOption(
                                "wait-disabled",
                                "Wait (Disabled)",
                                disabled: true
                            ),
                        ]
                    ),
                ]
            ),
            new NaiveTreeSelectOption(
                "revolver",
                "Revolver",
                [
                    new NaiveTreeSelectOption("taxman", "Taxman"),
                    new NaiveTreeSelectOption("eleanor-rigby", "Eleanor Rigby"),
                    new NaiveTreeSelectOption("yellow-submarine", "Yellow Submarine"),
                ]
            ),
        ];

    /// <summary>
    /// Pairs a vertical slider with a centered caption label underneath.
    /// </summary>
    /// <param name="caption">
    /// Demo column label.
    /// </param>
    /// <param name="slider">
    /// Vertical slider instance.
    /// </param>
    /// <returns>
    /// Vertical stack containing the slider and its caption.
    /// </returns>
    private static StackPanel WrapVerticalDemo(string caption, NaiveSlider slider)
    {
        StackPanel column = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 10.0,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        column.Add(slider);
        column.Add(new NaiveText(caption).SetDepth(NaiveTypographyDepth.Depth3));
        return column;
    }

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
