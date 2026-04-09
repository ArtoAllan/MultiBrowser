using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Binding = System.Windows.Data.Binding;

namespace MultiBrowser.Views;

public class StatusColorConverter : IValueConverter
{
    public static StatusColorConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string status)
        {
            switch (status.ToLower())
            {
                case "pending": return new SolidColorBrush(Color.FromRgb(255, 193, 7)); // Amber
                case "used": return new SolidColorBrush(Color.FromRgb(34, 197, 94)); // Green
                case "failed": return new SolidColorBrush(Color.FromRgb(239, 68, 68)); // Red
            }
        }
        return Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
