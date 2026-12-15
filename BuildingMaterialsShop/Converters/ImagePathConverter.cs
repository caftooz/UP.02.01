using System;
using System.Globalization;
using System.Windows.Data;
using BuildingMaterialsShop.Helpers;

namespace BuildingMaterialsShop.Converters
{
    public class ImagePathConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return ImageFiles.LoadOrPlaceholder(value as string);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
