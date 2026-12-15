using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BuildingMaterialsShop.Helpers
{
    internal static class ImageFiles
    {
        private static string Folder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");

        private static string GetPath(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName != Path.GetFileName(fileName) ||
                fileName == "." || fileName == "..")
                throw new ArgumentException("Некорректное имя фотографии.");

            return Path.Combine(Folder, fileName);
        }

        public static BitmapImage Placeholder()
        {
            return new BitmapImage(new Uri(
                "pack://application:,,,/BuildingMaterialsShop;component/Resources/Images/picture.png", UriKind.Absolute));
        }

        /// <summary>Загружает изображение в память, освобождая исходный файл после чтения.</summary>
        /// <param name="path">Полный путь к файлу.</param>
        /// <returns>Декодированное изображение.</returns>
        public static BitmapSource Read(string path)
        {
            // OnLoad позволяет закрыть поток сразу и не блокировать файл.
            using (var stream = File.OpenRead(path))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        public static BitmapSource LoadOrPlaceholder(string fileName)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(fileName))
                    return Read(GetPath(fileName));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
            }
            return Placeholder();
        }

        /// <summary>Уменьшает изображение до границ 300 на 200 пикселей с сохранением пропорций.</summary>
        /// <param name="source">Исходное изображение.</param>
        /// <returns>Изображение, готовое к отображению и сохранению.</returns>
        public static BitmapSource Resize(BitmapSource source)
        {
            double scale = Math.Min(1.0,
                Math.Min(300.0 / source.PixelWidth, 200.0 / source.PixelHeight));
            if (scale == 1.0)
                return source;

            var resized = new TransformedBitmap(source, new ScaleTransform(scale, scale));
            resized.Freeze();
            return resized;
        }

        /// <summary>Сохраняет фотографию JPEG в папке приложения под уникальным именем.</summary>
        /// <param name="source">Изображение для сохранения.</param>
        /// <returns>Имя файла для записи в базу данных.</returns>
        public static string Save(BitmapSource source)
        {
            Directory.CreateDirectory(Folder);
            string fileName = Guid.NewGuid().ToString("N") + ".jpg";
            string path = GetPath(fileName);

            try
            {
                var encoder = new JpegBitmapEncoder { QualityLevel = 90 };
                encoder.Frames.Add(BitmapFrame.Create(Resize(source)));
                using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                    encoder.Save(stream);
                return fileName;
            }
            catch
            {
                DeleteFile(fileName);
                throw;
            }
        }

        public static bool DeleteFile(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return true;
            try
            {
                File.Delete(GetPath(fileName));
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                return false;
            }
        }

        // Старую фотографию удаляем только после записи БД и если она больше никому не нужна.
        /// <summary>Удаляет фотографию, только если на неё больше не ссылаются товары.</summary>
        /// <param name="fileName">Имя фотографии.</param>
        /// <returns>Успех удаления либо отсутствие необходимости удалять файл.</returns>
        public static bool DeleteIfUnused(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return true;
            try
            {
                using (var context = new BuildingMaterialsShopEntities())
                {
                    if (context.Products.Any(p => p.ImagePath == fileName))
                        return true;
                }
                return DeleteFile(fileName);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                return false;
            }
        }
    }
}
