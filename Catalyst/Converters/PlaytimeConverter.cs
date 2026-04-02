using System;
using System.Globalization;
using System.Windows.Data;

namespace Catalyst.Converters;

public class PlaytimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is long totalSeconds)
        {
            if (totalSeconds < 60) return "No time on record";
            if (totalSeconds < 3600) return $"{totalSeconds / 60} min on record";
            double hours = totalSeconds / 3600.0;
            return $"{hours:F1} hrs on record";
        }
        return "No time on record";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
