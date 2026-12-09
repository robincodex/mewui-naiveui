# Data Entry & Data Display Controls

All controls live in `MewUI.NaiveUI.Controls`.

## Data Entry & Form Controls

### `NaiveForm` & `NaiveFormItem`

Validates child fields, displays required red `*` indicators and inline error messages, and automatically applies `.NaiveStatus(NaiveStatus.Error)` to hosted `TextBox`, `PasswordBox`, `NumericUpDown`, `ComboBox`, and `MultiLineTextBox` controls.

```csharp
var username = new TextBox { Placeholder = "At least 3 characters" };
var email    = new TextBox { Placeholder = "name@example.com" };
var dueDate  = new NaiveDatePicker { Placeholder = "Select due date" };

var form = new NaiveForm
{
    LabelPlacement = NaiveFormLabelPlacement.Left, // Top or Left
    LabelWidth = 110.0,
}
    .AddItem(new NaiveFormItem(
        "Username",
        username,
        required: true,
        validator: () => string.IsNullOrWhiteSpace(username.Text) || username.Text.Length < 3
            ? "Username must be at least 3 characters."
            : null
    ))
    .AddItem(new NaiveFormItem(
        "Email",
        email,
        required: true,
        validator: () => string.IsNullOrWhiteSpace(email.Text) || !email.Text.Contains('@')
            ? "Enter a valid email address."
            : null
    ))
    .AddItem(new NaiveFormItem(
        "Due Date",
        dueDate,
        required: true,
        validator: () => !dueDate.SelectedDate.HasValue ? "Due date is required." : null
    ));

var submitBtn = new NaiveButton("Submit").Type(NaiveButtonType.Primary);
submitBtn.Click += () =>
{
    if (form.Validate())
    {
        // All rules passed
    }
};
form.AddElement(submitBtn);
```

### `NaiveDatePicker`

34px NaiveUI input anchored to a monthly calendar popup with month navigation, today border highlight, Today button, and hover clear icon.

```csharp
var picker = new NaiveDatePicker
{
    SelectedDate = new DateOnly(2026, 12, 9),
    Placeholder = "Select date",
    Format = "yyyy-MM-dd",
    IsClearable = true,
};
picker.SelectedDateChanged += date => { /* DateOnly? */ };
```

### `NaiveTimePicker`

34px NaiveUI input anchored to a 3-column Hour / Minute / Second selector with `Now` and `OK` actions.

```csharp
var timePicker = new NaiveTimePicker
{
    SelectedTime = new TimeOnly(14, 30, 0),
    Placeholder = "Select time",
    Format = "HH:mm:ss",
    IsClearable = true,
};
timePicker.SelectedTimeChanged += time => { /* TimeOnly? */ };
```

### `NaiveCascader`

Multi-column hierarchical selector displaying the selected path joined by `Separator` (`" / "`).

```csharp
var cascader = new NaiveCascader().SetOptions([
    new NaiveCascaderOption(
        "cn", "China",
        [
            new NaiveCascaderOption("zj", "Zhejiang", [
                new NaiveCascaderOption("hz", "Hangzhou"),
                new NaiveCascaderOption("nb", "Ningbo"),
            ]),
        ]
    ),
]);

cascader.SelectByValue("hz"); // Programmatic leaf selection
cascader.SelectionChanged += path =>
{
    string? leaf = cascader.SelectedValue;
    string label = cascader.GetDisplayText();
};
```

### `NaiveUpload`

Supports standard Button mode and dashed Dragger drop-zone mode, invoking MewUI's native `FileDialog.OpenFilesAsync`.

```csharp
// Button mode
var upload = new NaiveUpload
{
    ButtonText = "Upload File",
    Multiple = true,
    MaxFiles = 5,
    Filters = [new FileFilter("Images", ["*.png", "*.jpg"])],
};

// Dashed dragger mode
var dragger = new NaiveUpload
{
    DraggerTitle = "Click to pick files",
    DraggerHint = "Supports PNG, JPG, and PDF up to 5 files.",
}.Dragger();

upload.FilesChanged += files => { /* IReadOnlyList<NaiveUploadFile> */ };
```

### `NaiveRate`

```csharp
var rate = new NaiveRate(value: 3.5, count: 5)
    .Half()       // Enables 0.5-star increments
    .SetColor(Color.FromHex("#FFCC33"));

rate.AllowClear = true; // Clicking the active value resets to 0
rate.ValueChanged += value => { /* double */ };

// Display-only mode
var readonlyRate = new NaiveRate(4.5, 5).Half().ReadOnly();
```

### `NaiveTransfer`

Dual-pane Source ↔ Target selection box with select-all headers and optional search filtering.

```csharp
var transfer = new NaiveTransfer
{
    SourceTitle = "Available",
    TargetTitle = "Selected",
}
    .Filterable()
    .SetItems(
        [
            new NaiveTransferItem("k1", "Alpha"),
            new NaiveTransferItem("k2", "Beta"),
            new NaiveTransferItem("k3", "Gamma", Disabled: true),
        ],
        initialTargetKeys: ["k2"]
    );

transfer.TargetKeysChanged += keys => { /* IReadOnlyCollection<string> */ };
```

### `NaiveDynamicInput`

```csharp
var dynamicInput = new NaiveDynamicInput
{
    Placeholder = "Enter tag...",
    MinCount = 1,
    MaxCount = 6,
}.SetValues(["Alpha", "Beta"]);

dynamicInput.ValuesChanged += values => { /* IReadOnlyList<string> */ };
```

---

## Data Display Controls

### `NaiveDataTable<TItem>`

Zero-reflection, NativeAOT-safe strongly-typed table with 3-state column sorting (Asc → Desc → Unsorted), zebra striping, vertical border toggles, and row selection.

```csharp
record UserRow(int Id, string Name, int Score);

var table = new NaiveDataTable<UserRow>()
    .Striped()
    .SetSize(NaiveSize.Medium) // Small=36px, Medium=44px, Large=46px headers
    .AddColumn(new NaiveTableColumn<UserRow>("id", "ID", r => r.Id.ToString(), width: 64, sortKeySelector: r => r.Id))
    .AddColumn(new NaiveTableColumn<UserRow>("name", "Name", r => r.Name, sortKeySelector: r => r.Name))
    .AddColumn(new NaiveTableColumn<UserRow>(
        "score", "Score", r => $"{r.Score} pts", width: 110,
        sortKeySelector: r => r.Score, alignment: TextAlignment.Right
    ))
    .SetItems([
        new UserRow(1, "Alice", 96),
        new UserRow(2, "Bob", 88),
    ]);

table.ShowVerticalBorders = false;
table.RowSelected += (row, index) => { /* handle row click */ };
table.SortChanged += (colKey, ascending) => { /* react */ };
```

### `NaiveTree`

Hierarchical tree with expand/collapse chevrons, optional cascading checkboxes, and disabled node protection.

```csharp
var tree = new NaiveTree()
    .Checkable()
    .SetNodes([
        new NaiveTreeNode("root", "Workspace", [
            new NaiveTreeNode("src", "src", [
                new NaiveTreeNode("file1", "Program.cs", icon: NaiveIconKind.File),
            ]),
            new NaiveTreeNode("locked", "Locked", disabled: true),
        ]),
    ])
    .ExpandAll();

tree.NodeSelected += node => { /* node.Key */ };
tree.CheckedKeysChanged += keys => { /* IReadOnlyCollection<string> */ };
```

### `NaiveStatistic`

```csharp
var stat = new NaiveStatistic("Active Users", "1,234,567")
    .SetPrefix("+")
    .SetSuffix("/ day")
    .SetStatus(NaiveStatus.Success);
```

### `NaiveTimeline`

```csharp
var timeline = new NaiveTimeline()
    .AddItem("Created", "Initialized repository", "09:00", NaiveStatus.Info)
    .AddItem("Verified", "All tests passed", "10:15", NaiveStatus.Success)
    .AddItem("Warning", "Memory spike observed", "11:00", NaiveStatus.Warning);
```
