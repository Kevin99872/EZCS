using Avalonia.Data.Converters;
using B3.Localization;
using System;
using System.Globalization;

namespace B3.Converters;

/// <summary>
/// 篩選選項的顯示文字 - 選項值 (All / Active / 簡單…) 同時用於比對資料，因此保持不變，只換顯示文字；
/// 不認得的值 (例如匯入題庫自訂的考照類型) 原樣顯示
/// </summary>
public class OptionLabelConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo? culture) => value switch
    {
        "All" => LocalizationService.T("OptionAll"),
        "Active" => LocalizationService.T("StatusActive"),
        "Draft" => LocalizationService.T("StatusDraft"),
        "簡單" => LocalizationService.T("DiffEasy"),
        "中等" => LocalizationService.T("DiffMedium"),
        "困難" => LocalizationService.T("DiffHard"),
        _ => value
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture) =>
        throw new NotSupportedException();
}
