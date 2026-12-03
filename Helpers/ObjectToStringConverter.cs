#nullable enable
using System;
using System.Globalization;
using System.Windows.Data;

namespace SihyuPOSPayroll.Helpers
{
    /// <summary>
    /// Converts any object to its string representation.
    /// Used primarily for binding integer/numeric properties to Run.Text,
    /// which doesn't support StringFormat.
    /// </summary>
    [ValueConversion(typeof(object), typeof(string))]
    public sealed class ObjectToStringConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is null) return string.Empty;
            
            // If a format is specified in the parameter, use it
            if (parameter is string format && !string.IsNullOrWhiteSpace(format))
            {
                try
                {
                    return string.Format(culture, format, value);
                }
                catch
                {
                    return value.ToString();
                }
            }
            
            return value.ToString();
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException("ObjectToStringConverter does not support two-way binding.");
    }
}
