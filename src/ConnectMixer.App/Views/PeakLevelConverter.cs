using System.Globalization;
using System.Windows.Data;

namespace ConnectMixer.App.Views;

/// <summary>ピーク値 (0..1) をメーターバーの幅 (px) に変換する。ConverterParameter はバー全幅。</summary>
public sealed class PeakLevelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        float peak = value is float f ? f : 0f;
        double width = parameter is string s && double.TryParse(s, CultureInfo.InvariantCulture, out var w) ? w : 100d;
        return Math.Clamp(peak, 0f, 1f) * width;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
