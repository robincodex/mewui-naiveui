using System.Globalization;

namespace MewUI.NaiveUI;

/// <summary>
/// Immutable localization pack supplying built-in UI text, calendar labels, and pluralized formatters
/// for all <see cref="MewUI.NaiveUI"/> controls.
/// </summary>
/// <remarks>
/// Mirrors NaiveUI's <c>NLocale</c> model in a NativeAOT-safe, zero-reflection C# record.
/// Built-in presets cover English (<see cref="EnUS"/>), Simplified Chinese (<see cref="ZhCN"/>),
/// Traditional Chinese (<see cref="ZhTW"/>), Japanese (<see cref="JaJP"/>), Korean (<see cref="KoKR"/>),
/// and Russian (<see cref="RuRU"/>). Applications can customize individual strings concisely via C#
/// <c>with</c> expressions (e.g. <c>NaiveLocale.ZhCN with { Confirm = "好的" }</c>).
/// </remarks>
public sealed record NaiveLocale
{
    /// <summary>
    /// Gets the BCP-47 locale identifier (for example <c>"en-US"</c> or <c>"zh-CN"</c>).
    /// </summary>
    public string Name { get; init; } = "en-US";

    /// <summary>
    /// Gets the human-readable native display name of this locale (for example <c>"简体中文"</c>).
    /// </summary>
    public string NativeName { get; init; } = "English";

    /// <summary>
    /// Gets the primary confirmation button label used across modals, popconfirms, pickers, and filters.
    /// </summary>
    public string Confirm { get; init; } = "Confirm";

    /// <summary>
    /// Gets the compact acknowledgement button label used by time pickers.
    /// </summary>
    public string Ok { get; init; } = "OK";

    /// <summary>
    /// Gets the negative/cancel button label used across modals and popconfirms.
    /// </summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>
    /// Gets the clear action label used across pickers and transfer headers.
    /// </summary>
    public string Clear { get; init; } = "Clear";

    /// <summary>
    /// Gets the reset action label used in data-table column filter popovers.
    /// </summary>
    public string Reset { get; init; } = "Reset";

    /// <summary>
    /// Gets the default add-row button label used by dynamic input lists.
    /// </summary>
    public string Add { get; init; } = "Add";

    /// <summary>
    /// Gets the default empty-state label displayed when no data or options are available.
    /// </summary>
    public string NoData { get; init; } = "No Data";

    /// <summary>
    /// Gets the empty-state label displayed when search filtering yields no matching cascader options.
    /// </summary>
    public string NoMatchingOptions { get; init; } = "No matching options";

    /// <summary>
    /// Gets the loading indicator label shown in asynchronous dropdown menus.
    /// </summary>
    public string Loading { get; init; } = "Loading...";

    /// <summary>
    /// Gets the default search box placeholder text.
    /// </summary>
    public string Search { get; init; } = "Search";

    /// <summary>
    /// Gets the default placeholder text for text and numeric input controls.
    /// </summary>
    public string InputPlaceholder { get; init; } = "Please input";

    /// <summary>
    /// Gets the default start placeholder for paired range inputs.
    /// </summary>
    public string InputPairStartPlaceholder { get; init; } = "From";

    /// <summary>
    /// Gets the default end placeholder for paired range inputs.
    /// </summary>
    public string InputPairEndPlaceholder { get; init; } = "To";

    /// <summary>
    /// Gets the default placeholder text for select and tree-select controls.
    /// </summary>
    public string SelectPlaceholder { get; init; } = "Please Select";

    /// <summary>
    /// Gets the default placeholder text for cascader triggers.
    /// </summary>
    public string CascaderPlaceholder { get; init; } = "Please select...";

    /// <summary>
    /// Gets the default search placeholder text for filterable cascaders.
    /// </summary>
    public string CascaderFilterPlaceholder { get; init; } = "Search options...";

    /// <summary>
    /// Gets the default placeholder text for color pickers.
    /// </summary>
    public string ColorPickerPlaceholder { get; init; } = "Select color";

    /// <summary>
    /// Gets the default row placeholder text for dynamic inputs.
    /// </summary>
    public string DynamicInputPlaceholder { get; init; } = "Please enter value...";

    /// <summary>
    /// Gets the default key placeholder text for key-value pair dynamic inputs.
    /// </summary>
    public string DynamicInputKeyPlaceholder { get; init; } = "Key";

    /// <summary>
    /// Gets the default value placeholder text for key-value pair dynamic inputs.
    /// </summary>
    public string DynamicInputValuePlaceholder { get; init; } = "Value";

    /// <summary>
    /// Gets the default placeholder text for single date pickers.
    /// </summary>
    public string DatePlaceholder { get; init; } = "Select date";

    /// <summary>
    /// Gets the default start-date placeholder text for range date pickers.
    /// </summary>
    public string StartDatePlaceholder { get; init; } = "Start date";

    /// <summary>
    /// Gets the default end-date placeholder text for range date pickers.
    /// </summary>
    public string EndDatePlaceholder { get; init; } = "End date";

    /// <summary>
    /// Gets the default start-time placeholder text for datetime range pickers.
    /// </summary>
    public string StartTimePlaceholder { get; init; } = "Start time";

    /// <summary>
    /// Gets the default end-time placeholder text for datetime range pickers.
    /// </summary>
    public string EndTimePlaceholder { get; init; } = "End time";

    /// <summary>
    /// Gets the default placeholder text for time pickers.
    /// </summary>
    public string TimePlaceholder { get; init; } = "Select time";

    /// <summary>
    /// Gets the shortcut label for jumping to today's date in date pickers.
    /// </summary>
    public string Today { get; init; } = "Today";

    /// <summary>
    /// Gets the shortcut label for jumping to the current timestamp in date/time pickers.
    /// </summary>
    public string Now { get; init; } = "Now";

    /// <summary>
    /// Gets the ante-meridiem (morning) label for 12-hour time pickers.
    /// </summary>
    public string Am { get; init; } = "AM";

    /// <summary>
    /// Gets the post-meridiem (afternoon/evening) label for 12-hour time pickers.
    /// </summary>
    public string Pm { get; init; } = "PM";

    /// <summary>
    /// Gets the 7 compact weekday column headers starting on Sunday (index 0 = Sunday, index 6 = Saturday).
    /// </summary>
    public IReadOnlyList<string> WeekdaysMin { get; init; } =
    ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"];

    /// <summary>
    /// Gets the 7 short weekday labels starting on Sunday (index 0 = Sunday, index 6 = Saturday) used by heatmaps.
    /// </summary>
    public IReadOnlyList<string> WeekdaysShort { get; init; } =
    ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

    /// <summary>
    /// Gets the 12 short month names (index 0 = January, index 11 = December) used by date pickers and heatmaps.
    /// </summary>
    public IReadOnlyList<string> MonthsShort { get; init; } =
    ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    /// <summary>
    /// Gets the 4 short quarter labels (index 0 = Q1, index 3 = Q4) used by quarter date pickers.
    /// </summary>
    public IReadOnlyList<string> QuartersShort { get; init; } = ["Q1", "Q2", "Q3", "Q4"];

    /// <summary>
    /// Gets the default confirmation prompt text for popconfirm overlays.
    /// </summary>
    public string PopconfirmMessage { get; init; } = "Are you sure?";

    /// <summary>
    /// Gets the select-all header action label for transfer controls.
    /// </summary>
    public string SelectAll { get; init; } = "Select all";

    /// <summary>
    /// Gets the unselect-all header action label for transfer controls.
    /// </summary>
    public string UnselectAll { get; init; } = "Unselect all";

    /// <summary>
    /// Gets the low-intensity legend label for calendar heatmaps.
    /// </summary>
    public string HeatmapLess { get; init; } = "Less";

    /// <summary>
    /// Gets the high-intensity legend label for calendar heatmaps.
    /// </summary>
    public string HeatmapMore { get; init; } = "More";

    /// <summary>
    /// Gets the default upload trigger button label.
    /// </summary>
    public string UploadButtonText { get; init; } = "Upload File";

    /// <summary>
    /// Gets the default headline text for upload dragger drop zones.
    /// </summary>
    public string UploadDraggerTitle { get; init; } = "Click to choose files to upload";

    /// <summary>
    /// Gets the default helper hint text for upload dragger drop zones.
    /// </summary>
    public string UploadDraggerHint { get; init; } = "Supports single or multiple file selection.";

    /// <summary>
    /// Gets the fallback label rendered when an image fails to load and no <c>Alt</c> text is provided.
    /// </summary>
    public string ImageLoadFailed { get; init; } = "Load Failed";

    /// <summary>
    /// Gets the tooltip label for the previous-image preview toolbar action.
    /// </summary>
    public string ImagePreviewPrevious { get; init; } = "Previous";

    /// <summary>
    /// Gets the tooltip label for the next-image preview toolbar action.
    /// </summary>
    public string ImagePreviewNext { get; init; } = "Next";

    /// <summary>
    /// Gets the tooltip label for the rotate-left preview toolbar action.
    /// </summary>
    public string ImagePreviewRotateLeft { get; init; } = "Rotate Left";

    /// <summary>
    /// Gets the tooltip label for the rotate-right preview toolbar action.
    /// </summary>
    public string ImagePreviewRotateRight { get; init; } = "Rotate Right";

    /// <summary>
    /// Gets the tooltip label for the flip-horizontal preview toolbar action.
    /// </summary>
    public string ImagePreviewFlipHorizontal { get; init; } = "Flip Horizontal";

    /// <summary>
    /// Gets the tooltip label for the flip-vertical preview toolbar action.
    /// </summary>
    public string ImagePreviewFlipVertical { get; init; } = "Flip Vertical";

    /// <summary>
    /// Gets the tooltip label for the zoom-out preview toolbar action.
    /// </summary>
    public string ImagePreviewZoomOut { get; init; } = "Zoom Out";

    /// <summary>
    /// Gets the tooltip label for the zoom-in preview toolbar action.
    /// </summary>
    public string ImagePreviewZoomIn { get; init; } = "Zoom In";

    /// <summary>
    /// Gets the tooltip label for the reset-scale preview toolbar action.
    /// </summary>
    public string ImagePreviewReset { get; init; } = "Reset 1:1";

    /// <summary>
    /// Gets the formatter producing the page-size picker button text (for example <c>"10 / page"</c>).
    /// </summary>
    public Func<int, string> FormatPageSize { get; init; } = static size => $"{size} / page";

    /// <summary>
    /// Gets the formatter producing the pagination total-item summary text (for example <c>"Total 120"</c>).
    /// </summary>
    public Func<int, string> FormatTotalItems { get; init; } =
        static total => $"Total {total.ToString("N0", CultureInfo.InvariantCulture)}";

    /// <summary>
    /// Gets the formatter producing the transfer pane item count summary (for example <c>"1 item"</c> or <c>"5 items"</c>).
    /// </summary>
    public Func<int, string> FormatTransferCount { get; init; } =
        static count => count == 1 ? "1 item" : $"{count} items";

    /// <summary>
    /// Gets the built-in English (United States) locale preset (<c>en-US</c>).
    /// </summary>
    public static NaiveLocale EnUS { get; } = new();

    /// <summary>
    /// Gets the built-in Simplified Chinese locale preset (<c>zh-CN</c>).
    /// </summary>
    public static NaiveLocale ZhCN { get; } =
        new()
        {
            Name = "zh-CN",
            NativeName = "简体中文",
            Confirm = "确定",
            Ok = "确定",
            Cancel = "取消",
            Clear = "清除",
            Reset = "重置",
            Add = "添加",
            NoData = "无数据",
            NoMatchingOptions = "无匹配选项",
            Loading = "加载中...",
            Search = "搜索",
            InputPlaceholder = "请输入",
            InputPairStartPlaceholder = "从",
            InputPairEndPlaceholder = "到",
            SelectPlaceholder = "请选择",
            CascaderPlaceholder = "请选择...",
            CascaderFilterPlaceholder = "搜索选项...",
            ColorPickerPlaceholder = "选择颜色",
            DynamicInputPlaceholder = "请输入...",
            DynamicInputKeyPlaceholder = "键",
            DynamicInputValuePlaceholder = "值",
            DatePlaceholder = "选择日期",
            StartDatePlaceholder = "开始日期",
            EndDatePlaceholder = "结束日期",
            StartTimePlaceholder = "开始时间",
            EndTimePlaceholder = "结束时间",
            TimePlaceholder = "选择时间",
            Today = "今天",
            Now = "此刻",
            Am = "上午",
            Pm = "下午",
            WeekdaysMin = ["日", "一", "二", "三", "四", "五", "六"],
            WeekdaysShort = ["周日", "周一", "周二", "周三", "周四", "周五", "周六"],
            MonthsShort =
            [
                "1月",
                "2月",
                "3月",
                "4月",
                "5月",
                "6月",
                "7月",
                "8月",
                "9月",
                "10月",
                "11月",
                "12月",
            ],
            QuartersShort = ["Q1", "Q2", "Q3", "Q4"],
            PopconfirmMessage = "确定执行此操作吗？",
            SelectAll = "全选",
            UnselectAll = "取消全选",
            HeatmapLess = "少",
            HeatmapMore = "多",
            UploadButtonText = "上传文件",
            UploadDraggerTitle = "点击选择文件上传",
            UploadDraggerHint = "支持单选或多选文件上传。",
            ImageLoadFailed = "加载失败",
            ImagePreviewPrevious = "上一张",
            ImagePreviewNext = "下一张",
            ImagePreviewRotateLeft = "向左旋转",
            ImagePreviewRotateRight = "向右旋转",
            ImagePreviewFlipHorizontal = "水平翻转",
            ImagePreviewFlipVertical = "垂直翻转",
            ImagePreviewZoomOut = "缩小",
            ImagePreviewZoomIn = "放大",
            ImagePreviewReset = "原始尺寸",
            FormatPageSize = static size => $"{size} 条/页",
            FormatTotalItems = static total =>
                $"共 {total.ToString("N0", CultureInfo.InvariantCulture)} 条",
            FormatTransferCount = static count => $"共 {count} 项",
        };

    /// <summary>
    /// Gets the built-in Traditional Chinese locale preset (<c>zh-TW</c>).
    /// </summary>
    public static NaiveLocale ZhTW { get; } =
        new()
        {
            Name = "zh-TW",
            NativeName = "繁體中文",
            Confirm = "確定",
            Ok = "確定",
            Cancel = "取消",
            Clear = "清除",
            Reset = "重設",
            Add = "新增",
            NoData = "無資料",
            NoMatchingOptions = "無符合選項",
            Loading = "載入中...",
            Search = "搜尋",
            InputPlaceholder = "請輸入",
            InputPairStartPlaceholder = "從",
            InputPairEndPlaceholder = "到",
            SelectPlaceholder = "請選擇",
            CascaderPlaceholder = "請選擇...",
            CascaderFilterPlaceholder = "搜尋選項...",
            ColorPickerPlaceholder = "選擇顏色",
            DynamicInputPlaceholder = "請輸入...",
            DynamicInputKeyPlaceholder = "鍵",
            DynamicInputValuePlaceholder = "值",
            DatePlaceholder = "選擇日期",
            StartDatePlaceholder = "開始日期",
            EndDatePlaceholder = "結束日期",
            StartTimePlaceholder = "開始時間",
            EndTimePlaceholder = "結束時間",
            TimePlaceholder = "選擇時間",
            Today = "今天",
            Now = "此刻",
            Am = "上午",
            Pm = "下午",
            WeekdaysMin = ["日", "一", "二", "三", "四", "五", "六"],
            WeekdaysShort = ["週日", "週一", "週二", "週三", "週四", "週五", "週六"],
            MonthsShort =
            [
                "1月",
                "2月",
                "3月",
                "4月",
                "5月",
                "6月",
                "7月",
                "8月",
                "9月",
                "10月",
                "11月",
                "12月",
            ],
            QuartersShort = ["Q1", "Q2", "Q3", "Q4"],
            PopconfirmMessage = "確定要執行此操作嗎？",
            SelectAll = "全選",
            UnselectAll = "取消全選",
            HeatmapLess = "少",
            HeatmapMore = "多",
            UploadButtonText = "上傳檔案",
            UploadDraggerTitle = "點擊選擇檔案上傳",
            UploadDraggerHint = "支援單選或多選檔案上傳。",
            ImageLoadFailed = "載入失敗",
            ImagePreviewPrevious = "上一張",
            ImagePreviewNext = "下一張",
            ImagePreviewRotateLeft = "向左旋轉",
            ImagePreviewRotateRight = "向右旋轉",
            ImagePreviewFlipHorizontal = "水平翻轉",
            ImagePreviewFlipVertical = "垂直翻轉",
            ImagePreviewZoomOut = "縮小",
            ImagePreviewZoomIn = "放大",
            ImagePreviewReset = "原始尺寸",
            FormatPageSize = static size => $"{size} 筆/頁",
            FormatTotalItems = static total =>
                $"共 {total.ToString("N0", CultureInfo.InvariantCulture)} 筆",
            FormatTransferCount = static count => $"共 {count} 項",
        };

    /// <summary>
    /// Gets the built-in Japanese locale preset (<c>ja-JP</c>).
    /// </summary>
    public static NaiveLocale JaJP { get; } =
        new()
        {
            Name = "ja-JP",
            NativeName = "日本語",
            Confirm = "確認",
            Ok = "OK",
            Cancel = "キャンセル",
            Clear = "クリア",
            Reset = "リセット",
            Add = "追加",
            NoData = "データなし",
            NoMatchingOptions = "一致する項目がありません",
            Loading = "読み込み中...",
            Search = "検索",
            InputPlaceholder = "入力してください",
            InputPairStartPlaceholder = "開始",
            InputPairEndPlaceholder = "終了",
            SelectPlaceholder = "選択してください",
            CascaderPlaceholder = "選択してください...",
            CascaderFilterPlaceholder = "項目を検索...",
            ColorPickerPlaceholder = "色を選択",
            DynamicInputPlaceholder = "入力してください...",
            DynamicInputKeyPlaceholder = "キー",
            DynamicInputValuePlaceholder = "値",
            DatePlaceholder = "日付を選択",
            StartDatePlaceholder = "開始日",
            EndDatePlaceholder = "終了日",
            StartTimePlaceholder = "開始時刻",
            EndTimePlaceholder = "終了時刻",
            TimePlaceholder = "時刻を選択",
            Today = "今日",
            Now = "現在",
            Am = "午前",
            Pm = "午後",
            WeekdaysMin = ["日", "月", "火", "水", "木", "金", "土"],
            WeekdaysShort = ["日", "月", "火", "水", "木", "金", "土"],
            MonthsShort =
            [
                "1月",
                "2月",
                "3月",
                "4月",
                "5月",
                "6月",
                "7月",
                "8月",
                "9月",
                "10月",
                "11月",
                "12月",
            ],
            QuartersShort = ["Q1", "Q2", "Q3", "Q4"],
            PopconfirmMessage = "実行してもよろしいですか？",
            SelectAll = "すべて選択",
            UnselectAll = "選択解除",
            HeatmapLess = "少",
            HeatmapMore = "多",
            UploadButtonText = "ファイルをアップロード",
            UploadDraggerTitle = "クリックしてファイルを選択",
            UploadDraggerHint = "単一または複数のファイル選択に対応しています。",
            ImageLoadFailed = "読み込み失敗",
            ImagePreviewPrevious = "前へ",
            ImagePreviewNext = "次へ",
            ImagePreviewRotateLeft = "左に回転",
            ImagePreviewRotateRight = "右に回転",
            ImagePreviewFlipHorizontal = "左右反転",
            ImagePreviewFlipVertical = "上下反転",
            ImagePreviewZoomOut = "縮小",
            ImagePreviewZoomIn = "拡大",
            ImagePreviewReset = "等倍 1:1",
            FormatPageSize = static size => $"{size} 件/ページ",
            FormatTotalItems = static total =>
                $"全 {total.ToString("N0", CultureInfo.InvariantCulture)} 件",
            FormatTransferCount = static count => $"{count} 件",
        };

    /// <summary>
    /// Gets the built-in Korean locale preset (<c>ko-KR</c>).
    /// </summary>
    public static NaiveLocale KoKR { get; } =
        new()
        {
            Name = "ko-KR",
            NativeName = "한국어",
            Confirm = "확인",
            Ok = "확인",
            Cancel = "취소",
            Clear = "지우기",
            Reset = "초기화",
            Add = "추가",
            NoData = "데이터 없음",
            NoMatchingOptions = "일치하는 항목 없음",
            Loading = "로딩 중...",
            Search = "검색",
            InputPlaceholder = "입력해 주세요",
            InputPairStartPlaceholder = "시작",
            InputPairEndPlaceholder = "종료",
            SelectPlaceholder = "선택해 주세요",
            CascaderPlaceholder = "선택해 주세요...",
            CascaderFilterPlaceholder = "항목 검색...",
            ColorPickerPlaceholder = "색상 선택",
            DynamicInputPlaceholder = "값을 입력해 주세요...",
            DynamicInputKeyPlaceholder = "키",
            DynamicInputValuePlaceholder = "값",
            DatePlaceholder = "날짜 선택",
            StartDatePlaceholder = "시작 날짜",
            EndDatePlaceholder = "종료 날짜",
            StartTimePlaceholder = "시작 시간",
            EndTimePlaceholder = "종료 시간",
            TimePlaceholder = "시간 선택",
            Today = "오늘",
            Now = "현재",
            Am = "오전",
            Pm = "오후",
            WeekdaysMin = ["일", "월", "화", "수", "목", "금", "토"],
            WeekdaysShort = ["일", "월", "화", "수", "목", "금", "토"],
            MonthsShort =
            [
                "1월",
                "2월",
                "3월",
                "4월",
                "5월",
                "6월",
                "7월",
                "8월",
                "9월",
                "10월",
                "11월",
                "12월",
            ],
            QuartersShort = ["1분기", "2분기", "3분기", "4분기"],
            PopconfirmMessage = "정말 진행하시겠습니까?",
            SelectAll = "전체 선택",
            UnselectAll = "선택 해제",
            HeatmapLess = "적음",
            HeatmapMore = "많음",
            UploadButtonText = "파일 업로드",
            UploadDraggerTitle = "클릭하여 업로드할 파일 선택",
            UploadDraggerHint = "단일 또는 다중 파일 선택을 지원합니다.",
            ImageLoadFailed = "불러오기 실패",
            ImagePreviewPrevious = "이전",
            ImagePreviewNext = "다음",
            ImagePreviewRotateLeft = "왼쪽으로 회전",
            ImagePreviewRotateRight = "오른쪽으로 회전",
            ImagePreviewFlipHorizontal = "좌우 반전",
            ImagePreviewFlipVertical = "상하 반전",
            ImagePreviewZoomOut = "축소",
            ImagePreviewZoomIn = "확대",
            ImagePreviewReset = "원래 크기",
            FormatPageSize = static size => $"{size}개 / 페이지",
            FormatTotalItems = static total =>
                $"총 {total.ToString("N0", CultureInfo.InvariantCulture)}개",
            FormatTransferCount = static count => $"{count}개",
        };

    /// <summary>
    /// Gets the built-in Russian locale preset (<c>ru-RU</c>).
    /// </summary>
    public static NaiveLocale RuRU { get; } =
        new()
        {
            Name = "ru-RU",
            NativeName = "Русский",
            Confirm = "Подтвердить",
            Ok = "ОК",
            Cancel = "Отмена",
            Clear = "Очистить",
            Reset = "Сбросить",
            Add = "Добавить",
            NoData = "Нет данных",
            NoMatchingOptions = "Нет совпадений",
            Loading = "Загрузка...",
            Search = "Поиск",
            InputPlaceholder = "Введите значение",
            InputPairStartPlaceholder = "От",
            InputPairEndPlaceholder = "До",
            SelectPlaceholder = "Выберите",
            CascaderPlaceholder = "Выберите...",
            CascaderFilterPlaceholder = "Поиск...",
            ColorPickerPlaceholder = "Выберите цвет",
            DynamicInputPlaceholder = "Введите значение...",
            DynamicInputKeyPlaceholder = "Ключ",
            DynamicInputValuePlaceholder = "Значение",
            DatePlaceholder = "Выберите дату",
            StartDatePlaceholder = "Дата начала",
            EndDatePlaceholder = "Дата окончания",
            StartTimePlaceholder = "Время начала",
            EndTimePlaceholder = "Время окончания",
            TimePlaceholder = "Выберите время",
            Today = "Сегодня",
            Now = "Сейчас",
            Am = "AM",
            Pm = "PM",
            WeekdaysMin = ["Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб"],
            WeekdaysShort = ["Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб"],
            MonthsShort =
            [
                "Янв",
                "Фев",
                "Мар",
                "Апр",
                "Май",
                "Июн",
                "Июл",
                "Авг",
                "Сен",
                "Окт",
                "Ноя",
                "Дек",
            ],
            QuartersShort = ["1 кв.", "2 кв.", "3 кв.", "4 кв."],
            PopconfirmMessage = "Вы уверены?",
            SelectAll = "Выбрать все",
            UnselectAll = "Снять все",
            HeatmapLess = "Меньше",
            HeatmapMore = "Больше",
            UploadButtonText = "Загрузить файл",
            UploadDraggerTitle = "Нажмите, чтобы выбрать файлы",
            UploadDraggerHint = "Поддерживается выбор одного или нескольких файлов.",
            ImageLoadFailed = "Ошибка загрузки",
            ImagePreviewPrevious = "Предыдущее",
            ImagePreviewNext = "Следующее",
            ImagePreviewRotateLeft = "Повернуть влево",
            ImagePreviewRotateRight = "Повернуть вправо",
            ImagePreviewFlipHorizontal = "Отразить по горизонтали",
            ImagePreviewFlipVertical = "Отразить по вертикали",
            ImagePreviewZoomOut = "Уменьшить",
            ImagePreviewZoomIn = "Увеличить",
            ImagePreviewReset = "Сброс 1:1",
            FormatPageSize = static size => $"{size} / стр.",
            FormatTotalItems = static total =>
                $"Всего {total.ToString("N0", CultureInfo.InvariantCulture)}",
            FormatTransferCount = FormatRussianTransferCount,
        };

    /// <summary>
    /// Gets all built-in locale presets ordered as English, Simplified Chinese, Traditional Chinese,
    /// Japanese, Korean, and Russian.
    /// </summary>
    public static IReadOnlyList<NaiveLocale> BuiltInLocales { get; } =
    [EnUS, ZhCN, ZhTW, JaJP, KoKR, RuRU];

    /// <summary>
    /// Resolves the closest built-in <see cref="NaiveLocale"/> matching <paramref name="culture"/>,
    /// falling back to <see cref="EnUS"/> when no built-in translation matches.
    /// </summary>
    /// <param name="culture">
    /// Target culture, or <see langword="null"/> to fall back to <see cref="EnUS"/>.
    /// </param>
    /// <returns>
    /// Matching built-in <see cref="NaiveLocale"/> preset.
    /// </returns>
    public static NaiveLocale FromCulture(CultureInfo? culture) =>
        culture is null ? EnUS : FromName(culture.Name);

    /// <summary>
    /// Resolves the closest built-in <see cref="NaiveLocale"/> from a BCP-47 or underscore-delimited
    /// locale tag (such as <c>"zh-CN"</c>, <c>"zh_TW"</c>, <c>"zh-Hant"</c>, <c>"ja"</c>, <c>"ko-KR"</c>, or <c>"ru"</c>).
    /// </summary>
    /// <param name="localeName">
    /// Locale tag string, or <see langword="null"/>/whitespace to fall back to <see cref="EnUS"/>.
    /// </param>
    /// <returns>
    /// Matching built-in <see cref="NaiveLocale"/> preset, or <see cref="EnUS"/> when unrecognized.
    /// </returns>
    public static NaiveLocale FromName(string? localeName)
    {
        if (string.IsNullOrWhiteSpace(localeName))
        {
            return EnUS;
        }

        string normalized = localeName.Trim().Replace('_', '-').ToLowerInvariant();
        if (
            normalized == "zh-tw"
            || normalized == "zh-hk"
            || normalized == "zh-mo"
            || normalized == "zh-hant"
            || normalized.StartsWith("zh-hant-", StringComparison.Ordinal)
        )
        {
            return ZhTW;
        }

        if (normalized == "zh" || normalized.StartsWith("zh-", StringComparison.Ordinal))
        {
            return ZhCN;
        }

        if (normalized == "ja" || normalized.StartsWith("ja-", StringComparison.Ordinal))
        {
            return JaJP;
        }

        if (normalized == "ko" || normalized.StartsWith("ko-", StringComparison.Ordinal))
        {
            return KoKR;
        }

        if (normalized == "ru" || normalized.StartsWith("ru-", StringComparison.Ordinal))
        {
            return RuRU;
        }

        return EnUS;
    }

    /// <summary>
    /// Returns a weekday label from <see cref="WeekdaysMin"/> safely clamped to a 7-day cycle,
    /// optionally rotating the week start to Monday.
    /// </summary>
    /// <param name="columnIndex">
    /// Zero-based calendar column index (<c>0..6</c>).
    /// </param>
    /// <param name="mondayFirst">
    /// <see langword="true"/> when column 0 represents Monday; <see langword="false"/> for Sunday.
    /// </param>
    /// <returns>
    /// Compact weekday header string.
    /// </returns>
    internal string GetWeekdayMin(int columnIndex, bool mondayFirst)
    {
        IReadOnlyList<string> source = WeekdaysMin is { Count: >= 7 }
            ? WeekdaysMin
            : EnUS.WeekdaysMin;
        int dayIndex = mondayFirst ? (columnIndex + 1) % 7 : columnIndex % 7;
        return source[dayIndex < 0 ? dayIndex + 7 : dayIndex];
    }

    /// <summary>
    /// Returns a short weekday label from <see cref="WeekdaysShort"/> safely indexed by <see cref="DayOfWeek"/>.
    /// </summary>
    /// <param name="dayOfWeekIndex">
    /// Day-of-week index (<c>0</c> = Sunday .. <c>6</c> = Saturday).
    /// </param>
    /// <returns>
    /// Short weekday string.
    /// </returns>
    internal string GetWeekdayShort(int dayOfWeekIndex)
    {
        IReadOnlyList<string> source = WeekdaysShort is { Count: >= 7 }
            ? WeekdaysShort
            : EnUS.WeekdaysShort;
        int idx = ((dayOfWeekIndex % 7) + 7) % 7;
        return source[idx];
    }

    /// <summary>
    /// Returns a short month label from <see cref="MonthsShort"/> safely clamped to <c>0..11</c>.
    /// </summary>
    /// <param name="zeroBasedMonth">
    /// Zero-based month index (<c>0</c> = January .. <c>11</c> = December).
    /// </param>
    /// <returns>
    /// Short month string.
    /// </returns>
    internal string GetMonthShort(int zeroBasedMonth)
    {
        IReadOnlyList<string> source = MonthsShort is { Count: >= 12 }
            ? MonthsShort
            : EnUS.MonthsShort;
        return source[Math.Clamp(zeroBasedMonth, 0, 11)];
    }

    /// <summary>
    /// Returns a quarter label from <see cref="QuartersShort"/> safely clamped to <c>0..3</c>.
    /// </summary>
    /// <param name="zeroBasedQuarter">
    /// Zero-based quarter index (<c>0</c> = Q1 .. <c>3</c> = Q4).
    /// </param>
    /// <returns>
    /// Short quarter string.
    /// </returns>
    internal string GetQuarterShort(int zeroBasedQuarter)
    {
        IReadOnlyList<string> source = QuartersShort is { Count: >= 4 }
            ? QuartersShort
            : EnUS.QuartersShort;
        return source[Math.Clamp(zeroBasedQuarter, 0, 3)];
    }

    /// <summary>
    /// Formats a Russian transfer item count following Slavic singular/paucal/plural grammar rules.
    /// </summary>
    /// <param name="count">
    /// Number of items.
    /// </param>
    /// <returns>
    /// Grammatically inflected Russian item count string.
    /// </returns>
    private static string FormatRussianTransferCount(int count)
    {
        int abs = Math.Abs(count);
        int mod100 = abs % 100;
        int mod10 = abs % 10;
        if (mod10 == 1 && mod100 != 11)
        {
            return $"{count} элемент";
        }

        if (mod10 is >= 2 and <= 4 && mod100 is < 12 or > 14)
        {
            return $"{count} элемента";
        }

        return $"{count} элементов";
    }
}
