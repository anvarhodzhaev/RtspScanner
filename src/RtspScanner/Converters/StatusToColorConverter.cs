using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using RtspScanner.Models;

namespace RtspScanner.Converters;

public class StatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is EndpointStatus status)
        {
            return status switch
            {
                EndpointStatus.StreamValidated => new SolidColorBrush(Color.FromRgb(76, 175, 80)),   // Green
                EndpointStatus.RtspResponding => new SolidColorBrush(Color.FromRgb(33, 150, 243)),   // Blue
                EndpointStatus.PortOpen => new SolidColorBrush(Color.FromRgb(255, 193, 7)),          // Amber
                EndpointStatus.AuthRequired => new SolidColorBrush(Color.FromRgb(255, 152, 0)),      // Orange
                EndpointStatus.Failed => new SolidColorBrush(Color.FromRgb(244, 67, 54)),            // Red
                _ => new SolidColorBrush(Color.FromRgb(158, 158, 158))                                // Grey
            };
        }
        return new SolidColorBrush(Color.FromRgb(158, 158, 158));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool invert = parameter is string s && s == "invert";
        bool boolValue = value is bool b && b;
        if (invert) boolValue = !boolValue;
        return boolValue ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
