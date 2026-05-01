using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace TblLinkMsgViewer.Wpf.Converters;

/// <summary>Maps a bool (IsOn) to a green/grey brush for the bit indicator tiles.</summary>
[ValueConversion(typeof(bool), typeof(Brush))]
public class BoolToBitColorConverter : IValueConverter
{
    private static readonly SolidColorBrush OnBrush  = new(Color.FromRgb(0x27, 0xAE, 0x60)); // green
    private static readonly SolidColorBrush OffBrush = new(Color.FromRgb(0xBD, 0xC3, 0xC7)); // grey

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? OnBrush : OffBrush;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Converts bool → Visibility (true=Visible, false=Collapsed).</summary>
[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Converts bool → Visibility (true=Collapsed, false=Visible) – inverse.</summary>
[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToInverseVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
