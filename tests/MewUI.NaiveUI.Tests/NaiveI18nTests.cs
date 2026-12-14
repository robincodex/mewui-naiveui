using System.Globalization;
using Aprillz.MewUI;
using MewUI.NaiveUI.Controls;
using Xunit;

namespace MewUI.NaiveUI.Tests;

/// <summary>
/// Unit tests verifying <see cref="NaiveLocale"/> presets, <see cref="NaiveI18n"/> coordination,
/// culture resolution, Russian pluralization, and control-level localization with explicit override precedence.
/// </summary>
public class NaiveI18nTests
{
    /// <summary>
    /// Verifies that all six built-in locales populate every built-in label, calendar array, and formatter cleanly.
    /// </summary>
    [Fact]
    public void BuiltInLocales_ExposeAllSixLanguagesWithCompleteData()
    {
        Assert.Equal(6, NaiveLocale.BuiltInLocales.Count);
        Assert.Equal(
            ["en-US", "zh-CN", "zh-TW", "ja-JP", "ko-KR", "ru-RU"],
            NaiveLocale.BuiltInLocales.Select(l => l.Name)
        );

        foreach (NaiveLocale locale in NaiveLocale.BuiltInLocales)
        {
            Assert.False(string.IsNullOrWhiteSpace(locale.NativeName));
            Assert.False(string.IsNullOrWhiteSpace(locale.Confirm));
            Assert.False(string.IsNullOrWhiteSpace(locale.Ok));
            Assert.False(string.IsNullOrWhiteSpace(locale.Cancel));
            Assert.False(string.IsNullOrWhiteSpace(locale.Clear));
            Assert.False(string.IsNullOrWhiteSpace(locale.Reset));
            Assert.False(string.IsNullOrWhiteSpace(locale.Add));
            Assert.False(string.IsNullOrWhiteSpace(locale.NoData));
            Assert.False(string.IsNullOrWhiteSpace(locale.NoMatchingOptions));
            Assert.False(string.IsNullOrWhiteSpace(locale.Loading));
            Assert.False(string.IsNullOrWhiteSpace(locale.Search));
            Assert.False(string.IsNullOrWhiteSpace(locale.InputPlaceholder));
            Assert.False(string.IsNullOrWhiteSpace(locale.SelectPlaceholder));
            Assert.False(string.IsNullOrWhiteSpace(locale.DatePlaceholder));
            Assert.False(string.IsNullOrWhiteSpace(locale.TimePlaceholder));
            Assert.False(string.IsNullOrWhiteSpace(locale.Today));
            Assert.False(string.IsNullOrWhiteSpace(locale.Now));
            Assert.False(string.IsNullOrWhiteSpace(locale.PopconfirmMessage));
            Assert.False(string.IsNullOrWhiteSpace(locale.UploadButtonText));
            Assert.False(string.IsNullOrWhiteSpace(locale.ImageLoadFailed));

            Assert.Equal(7, locale.WeekdaysMin.Count);
            Assert.Equal(7, locale.WeekdaysShort.Count);
            Assert.Equal(12, locale.MonthsShort.Count);
            Assert.Equal(4, locale.QuartersShort.Count);

            Assert.False(string.IsNullOrWhiteSpace(locale.FormatPageSize(20)));
            Assert.False(string.IsNullOrWhiteSpace(locale.FormatTotalItems(1234)));
            Assert.False(string.IsNullOrWhiteSpace(locale.FormatTransferCount(3)));
        }

        // Verify expected canonical Confirm/Cancel labels across all 6 languages.
        Assert.Equal(("Confirm", "Cancel"), (NaiveLocale.EnUS.Confirm, NaiveLocale.EnUS.Cancel));
        Assert.Equal(("确定", "取消"), (NaiveLocale.ZhCN.Confirm, NaiveLocale.ZhCN.Cancel));
        Assert.Equal(("確定", "取消"), (NaiveLocale.ZhTW.Confirm, NaiveLocale.ZhTW.Cancel));
        Assert.Equal(("確認", "キャンセル"), (NaiveLocale.JaJP.Confirm, NaiveLocale.JaJP.Cancel));
        Assert.Equal(("확인", "취소"), (NaiveLocale.KoKR.Confirm, NaiveLocale.KoKR.Cancel));
        Assert.Equal(
            ("Подтвердить", "Отмена"),
            (NaiveLocale.RuRU.Confirm, NaiveLocale.RuRU.Cancel)
        );
    }

    /// <summary>
    /// Verifies that <see cref="NaiveLocale.FromName"/> and <see cref="NaiveLocale.FromCulture"/> resolve
    /// regional variants, script tags, underscore tags, and unsupported fallbacks accurately.
    /// </summary>
    [Theory]
    [InlineData("en-US", "en-US")]
    [InlineData("en", "en-US")]
    [InlineData("zh", "zh-CN")]
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("zh_CN", "zh-CN")]
    [InlineData("zh-Hans", "zh-CN")]
    [InlineData("zh-SG", "zh-CN")]
    [InlineData("zh-TW", "zh-TW")]
    [InlineData("zh_TW", "zh-TW")]
    [InlineData("zh-HK", "zh-TW")]
    [InlineData("zh-MO", "zh-TW")]
    [InlineData("zh-Hant", "zh-TW")]
    [InlineData("zh-Hant-TW", "zh-TW")]
    [InlineData("ja", "ja-JP")]
    [InlineData("ja-JP", "ja-JP")]
    [InlineData("ko", "ko-KR")]
    [InlineData("ko-KR", "ko-KR")]
    [InlineData("ru", "ru-RU")]
    [InlineData("ru-RU", "ru-RU")]
    [InlineData("fr-FR", "en-US")]
    [InlineData("", "en-US")]
    [InlineData(null, "en-US")]
    public void LocaleResolution_FromNameAndCulture_MapsExpectedPreset(
        string? input,
        string expectedName
    )
    {
        Assert.Equal(expectedName, NaiveLocale.FromName(input).Name);
        if (!string.IsNullOrEmpty(input) && !input.Contains('_', StringComparison.Ordinal))
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(input);
            Assert.Equal(expectedName, NaiveLocale.FromCulture(culture).Name);
        }
    }

    /// <summary>
    /// Verifies that <see cref="NaiveLocale.RuRU"/> applies Russian singular, paucal, and plural inflections
    /// when formatting transfer item counts.
    /// </summary>
    [Theory]
    [InlineData(0, "0 элементов")]
    [InlineData(1, "1 элемент")]
    [InlineData(2, "2 элемента")]
    [InlineData(4, "4 элемента")]
    [InlineData(5, "5 элементов")]
    [InlineData(11, "11 элементов")]
    [InlineData(12, "12 элементов")]
    [InlineData(14, "14 элементов")]
    [InlineData(21, "21 элемент")]
    [InlineData(22, "22 элемента")]
    [InlineData(25, "25 элементов")]
    public void RussianLocale_FormatTransferCount_UsesSlavicPluralRules(int count, string expected)
    {
        Assert.Equal(expected, NaiveLocale.RuRU.FormatTransferCount(count));
    }

    /// <summary>
    /// Verifies that <see cref="NaiveI18n.Changed"/> notifies subscribers only on actual locale transitions
    /// and supports customized record overrides via <c>with</c>.
    /// </summary>
    [Fact]
    public void NaiveI18n_SetLocaleAndOverrides_RaiseChangedOnlyWhenLocaleChanges()
    {
        List<string> observed = [];
        void OnChanged(NaiveLocale locale) => observed.Add(locale.Name);

        NaiveI18n.Reset();
        NaiveI18n.Changed += OnChanged;
        try
        {
            // Repeating current locale must be a no-op.
            NaiveI18n.SetLocale(NaiveLocale.EnUS);
            Assert.Empty(observed);

            NaiveI18n.SetLocale(NaiveLocale.ZhCN);
            NaiveI18n.SetLocale("zh-CN");
            Assert.Single(observed);
            Assert.Equal("zh-CN", observed[0]);

            NaiveLocale custom = NaiveLocale.JaJP with { Confirm = "はい" };
            NaiveI18n.SetLocale(custom);
            Assert.Equal(2, observed.Count);
            Assert.Equal("はい", NaiveI18n.Current.Confirm);
            Assert.Equal("キャンセル", NaiveI18n.Current.Cancel);

            NaiveI18n.Reset();
            Assert.Equal(NaiveLocale.EnUS, NaiveI18n.Current);
            Assert.Equal(3, observed.Count);
        }
        finally
        {
            NaiveI18n.Changed -= OnChanged;
            NaiveI18n.Reset();
        }
    }

    /// <summary>
    /// Verifies that built-in controls dynamically reflect <see cref="NaiveI18n.Current"/> when un-customized,
    /// while preserving explicit caller overrides and explicit <see langword="null"/> button-hiding values.
    /// </summary>
    [Fact]
    public void Controls_FollowActiveLocaleAndRespectExplicitOverrides()
    {
        NaiveI18n.Reset();
        try
        {
            // Controls created with defaults (no explicit override).
            NaiveEmpty defaultEmpty = new();
            NaiveEmpty customEmpty = new("Custom empty");
            NaiveSelect defaultSelect = new();
            NaiveSelect customSelect = new("Pick one");
            NaiveTreeSelect defaultTreeSelect = new();
            NaivePopselect defaultPopselect = new();
            NaiveCascader defaultCascader = new();
            NaiveColorPicker defaultColorPicker = new();
            NaiveDatePicker defaultDatePicker = new();
            NaiveTimePicker defaultTimePicker = new();
            NaiveInput defaultInput = new();
            NaiveInput pairInput = new NaiveInput().AsPair();
            NaiveInputNumber defaultNumber = new();
            NaiveTransfer defaultTransfer = new();
            NaiveDynamicInput defaultDynamic = new();
            NaiveDynamicInput<int> genericDynamic = new();
            NaiveUpload defaultUpload = new();
            NaiveHeatmap defaultHeatmap = new();
            NaiveDataTable<int> defaultTable = new();

            NaiveModalOptions defaultModal = new() { Title = "T", Message = "M" };
            NaiveModalOptions hideCancelModal = new()
            {
                Title = "T",
                Message = "M",
                NegativeText = null,
                PositiveText = "Got it",
            };
            NaivePopconfirm defaultPopconfirm = new(new NaiveButton("Trigger"));
            NaivePopconfirm hideCancelPopconfirm = new(new NaiveButton("Trigger"))
            {
                NegativeText = null,
                PositiveText = "Delete",
            };

            // Verify defaults start in English (en-US).
            Assert.Equal("No Data", defaultEmpty.Description);
            Assert.Equal("Confirm", defaultModal.PositiveText);
            Assert.Equal("Cancel", defaultModal.NegativeText);
            Assert.Equal("From", pairInput.Placeholder);
            Assert.Equal("To", pairInput.PairEndPlaceholder);

            // Switch live to Simplified Chinese (zh-CN).
            NaiveI18n.SetLocale(NaiveLocale.ZhCN);

            Assert.Equal("无数据", defaultEmpty.Description);
            Assert.Equal("Custom empty", customEmpty.Description);
            Assert.Equal("请选择", defaultSelect.Placeholder);
            Assert.Equal("无数据", defaultSelect.EmptyText);
            Assert.Equal("Pick one", customSelect.Placeholder);
            Assert.Equal("请选择", defaultTreeSelect.Placeholder);
            Assert.Equal("无数据", defaultPopselect.EmptyText);
            Assert.Equal("请选择...", defaultCascader.Placeholder);
            Assert.Equal("搜索选项...", defaultCascader.FilterPlaceholder);
            Assert.Equal("选择颜色", defaultColorPicker.Placeholder);
            Assert.Equal("选择日期", defaultDatePicker.Placeholder);
            Assert.Equal("开始日期", defaultDatePicker.StartPlaceholder);
            Assert.Equal("结束日期", defaultDatePicker.EndPlaceholder);
            Assert.Equal("选择时间", defaultTimePicker.Placeholder);
            Assert.Equal("请输入", defaultInput.Placeholder);
            Assert.Equal("从", pairInput.Placeholder);
            Assert.Equal("到", pairInput.PairEndPlaceholder);
            Assert.Equal("请输入", defaultNumber.Placeholder);
            Assert.Equal("全选", defaultTransfer.SelectAllText);
            Assert.Equal("取消全选", defaultTransfer.UnselectAllText);
            Assert.Equal("清除", defaultTransfer.ClearText);
            Assert.Equal("无数据", defaultTransfer.EmptyText);
            Assert.Equal("搜索", defaultTransfer.SourceFilterPlaceholder);
            Assert.Equal("添加", defaultDynamic.CreateButtonText);
            Assert.Equal("键", defaultDynamic.KeyPlaceholder);
            Assert.Equal("值", defaultDynamic.ValuePlaceholder);
            Assert.Equal("添加", genericDynamic.CreateButtonText);
            Assert.Equal("上传文件", defaultUpload.ButtonText);
            Assert.Equal("少", defaultHeatmap.LessText);
            Assert.Equal("多", defaultHeatmap.MoreText);
            Assert.Equal("无数据", defaultTable.EmptyText);

            Assert.Equal("确定", defaultModal.PositiveText);
            Assert.Equal("取消", defaultModal.NegativeText);
            Assert.Equal("Got it", hideCancelModal.PositiveText);
            Assert.Null(hideCancelModal.NegativeText);

            Assert.Equal("确定", defaultPopconfirm.PositiveText);
            Assert.Equal("取消", defaultPopconfirm.NegativeText);
            Assert.Equal("确定执行此操作吗？", defaultPopconfirm.Message);
            Assert.Equal("Delete", hideCancelPopconfirm.PositiveText);
            Assert.Null(hideCancelPopconfirm.NegativeText);

            // Switch live to Korean (ko-KR) and Russian (ru-RU) to verify mounted lifecycle updates cleanly too.
            Window window = new();
            window.Content = defaultEmpty;

            NaiveI18n.SetLocale(NaiveLocale.KoKR);
            Assert.Equal("데이터 없음", defaultEmpty.Description);
            Assert.Equal("확인", defaultModal.PositiveText);
            Assert.Equal("취소", defaultModal.NegativeText);

            NaiveI18n.SetLocale(NaiveLocale.RuRU);
            Assert.Equal("Нет данных", defaultEmpty.Description);
            Assert.Equal("Подтвердить", defaultModal.PositiveText);
            Assert.Equal("Отмена", defaultModal.NegativeText);
            Assert.Equal("Меньше", defaultHeatmap.LessText);
            Assert.Equal("Больше", defaultHeatmap.MoreText);

            // Detaching from window unsubscribes cleanly without throwing on further locale switches.
            window.Content = null;
            NaiveI18n.SetLocale(NaiveLocale.ZhTW);
            Assert.Equal("無資料", defaultEmpty.Description);
            Assert.Equal("確定", defaultModal.PositiveText);
            Assert.Equal("取消", defaultModal.NegativeText);
        }
        finally
        {
            NaiveI18n.Reset();
        }
    }
}
