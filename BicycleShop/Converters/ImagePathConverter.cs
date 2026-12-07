using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace BicycleShop.Converters
{
    internal class ImagePathConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string fileName = value as string;

            if (string.IsNullOrWhiteSpace(fileName))
                return GetPlaceholder();

            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", Path.GetFileName(fileName));
                if (!File.Exists(path))
                    return GetPlaceholder();

                var image = new BitmapImage();

                using (FileStream stream = File.OpenRead(path))
                {
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                }
                return image;

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                return GetPlaceholder();
            }
        }

        private BitmapImage GetPlaceholder()
        {
            return new BitmapImage(new Uri("pack://application:,,,/Resources/Images/picture.png", UriKind.Absolute));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
