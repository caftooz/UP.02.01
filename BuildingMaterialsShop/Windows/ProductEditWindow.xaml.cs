using System;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using BuildingMaterialsShop.Helpers;
using Microsoft.Win32;

namespace BuildingMaterialsShop.Windows
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;
        private BitmapSource _pendingImage;
        private bool IsEditMode => _productId.HasValue;

        public ProductEditWindow(Products product = null)
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            if (!SessionService.CanManageProducts)
                throw new InvalidOperationException("Недостаточно прав.");

            _productId = product?.Id;
            Title = IsEditMode ? "Редактирование товара" : "Добавление товара";
            IdPanel.Visibility = IsEditMode ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = IsEditMode ? Visibility.Visible : Visibility.Collapsed;

            using (var context = new BuildingMaterialsShopEntities())
            {
                CategoryComboBox.ItemsSource = context.Categories.AsNoTracking().ToList();
                ManufacturerComboBox.ItemsSource = context.Manufacturers.AsNoTracking().ToList();
                SupplierComboBox.ItemsSource = context.Suppliers.AsNoTracking().ToList();
                UnitComboBox.ItemsSource = context.Units.AsNoTracking().ToList();

                if (IsEditMode)
                {
                    var current = context.Products.AsNoTracking().FirstOrDefault(p => p.Id == _productId.Value);
                    if (current == null)
                        throw new InvalidOperationException("Товар больше не существует.");
                    LoadProduct(current);
                }
                else
                {
                    PriceTextBox.Text = "0";
                    QuantityTextBox.Text = "0";
                    DiscountTextBox.Text = "0";
                    ProductImage.Source = ImageFiles.Placeholder();
                }
            }
        }

        private void LoadProduct(Products product)
        {
            IdTextBox.Text = product.Id.ToString();
            ArticleTextBox.Text = product.Article;
            NameTextBox.Text = product.Name;
            PriceTextBox.Text = product.Price.ToString("F2");
            QuantityTextBox.Text = product.Quantity.ToString();
            DiscountTextBox.Text = product.Discount.ToString("F2");
            DescriptionTextBox.Text = product.Description;
            CategoryComboBox.SelectedValue = product.CategoryId;
            ManufacturerComboBox.SelectedValue = product.ManufacturerId;
            SupplierComboBox.SelectedValue = product.SupplierId;
            UnitComboBox.SelectedValue = product.UnitId;
            ProductImage.Source = ImageFiles.LoadOrPlaceholder(product.ImagePath);
        }

        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageProducts)
                return;

            var dialog = new OpenFileDialog
            {
                Title = "Выберите фотографию товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
                CheckFileExists = true
            };

            if (dialog.ShowDialog(this) != true)
                return;
            try
            {
                var image = ImageFiles.Resize(ImageFiles.Read(dialog.FileName));
                _pendingImage = image;
                ProductImage.Source = image;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                Warn("Не удалось открыть изображение. Выберите исправный файл JPEG, PNG или BMP.");
            }
        }

        private void Warn(string message)
        {
            MessageBox.Show(this, message, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void Error(string message, Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(this, message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private static bool TryAmount(string text, out decimal amount)
        {
            const NumberStyles style = NumberStyles.AllowLeadingWhite |
                NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign |
                NumberStyles.AllowDecimalPoint;
            return (decimal.TryParse(text, style, CultureInfo.CurrentCulture, out amount) ||
                    decimal.TryParse(text, style, CultureInfo.InvariantCulture, out amount) ||
                    decimal.TryParse(text, style, CultureInfo.GetCultureInfo("ru-RU"), out amount)) &&
                   decimal.Round(amount, 2) == amount;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageProducts)
                return;

            string article = ArticleTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();
            if (article.Length == 0 || article.Length > 20 || name.Length == 0 || name.Length > 255)
            {
                Warn("Введите артикул (до 20 символов) и название (до 255 символов).");
                return;
            }
            if (!TryAmount(PriceTextBox.Text, out decimal price) || price < 0 || price > 99999999.99m)
            {
                Warn("Введите неотрицательную цену, не более 99 999 999,99, с точностью до сотых.");
                return;
            }
            if (!int.TryParse(QuantityTextBox.Text, out int quantity) || quantity < 0)
            {
                Warn("Введите целое неотрицательное количество.");
                return;
            }
            if (!TryAmount(DiscountTextBox.Text, out decimal discount) || discount < 0 || discount > 100)
            {
                Warn("Введите скидку от 0 до 100% с точностью до сотых.");
                return;
            }
            if (CategoryComboBox.SelectedValue == null || ManufacturerComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null || UnitComboBox.SelectedValue == null)
            {
                Warn("Выберите категорию, производителя, поставщика и единицу измерения.");
                return;
            }

            string newImage = null;
            string oldImage = null;
            try
            {
                using (var context = new BuildingMaterialsShopEntities())
                {
                    var product = IsEditMode
                        ? context.Products.FirstOrDefault(p => p.Id == _productId.Value)
                        : new Products();
                    if (product == null)
                    {
                        Warn("Товар больше не существует.");
                        return;
                    }

                    int existingId = _productId ?? 0;
                    if (context.Products.Any(p => p.Article == article && p.Id != existingId))
                    {
                        Warn("Товар с таким артикулом уже существует.");
                        return;
                    }

                    product.Article = article;
                    product.Name = name;
                    product.Description = DescriptionTextBox.Text.Trim();
                    product.Price = price;
                    product.Quantity = quantity;
                    product.Discount = discount;
                    product.CategoryId = (int)CategoryComboBox.SelectedValue;
                    product.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                    product.SupplierId = (int)SupplierComboBox.SelectedValue;
                    product.UnitId = (int)UnitComboBox.SelectedValue;

                    // До сохранения формы выбранное фото существует только в памяти.
                    if (_pendingImage != null)
                    {
                        oldImage = product.ImagePath;
                        newImage = ImageFiles.Save(_pendingImage);
                        product.ImagePath = newImage;
                    }

                    if (IsEditMode)
                        context.SaveChanges();
                    else
                        ProductInsert.Save(context, product);
                }
            }
            catch (Exception ex)
            {
                // Проверяем ссылку в БД, прежде чем удалить файл при неопределённом результате записи.
                ImageFiles.DeleteIfUnused(newImage);
                Error("Не удалось сохранить товар. Проверьте данные и подключение к БД.", ex);
                return;
            }

            if (newImage != null && !ImageFiles.DeleteIfUnused(oldImage))
                Warn("Товар сохранён, но старую фотографию удалить не удалось.");

            DialogResult = true;
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageProducts || !IsEditMode)
                return;

            string oldImage = null;
            try
            {
                using (var context = new BuildingMaterialsShopEntities())
                {
                    var product = context.Products.FirstOrDefault(p => p.Id == _productId.Value);
                    if (product == null)
                    {
                        Warn("Товар уже удалён.");
                        DialogResult = true;
                        return;
                    }

                    if (context.OrderProducts.Any(op => op.ProductId == product.Id))
                    {
                        Warn("Нельзя удалить товар, который присутствует в заказах.");
                        return;
                    }
                    if (MessageBox.Show(this, "Вы действительно хотите удалить этот товар?",
                        "Подтверждение удаления", MessageBoxButton.YesNo,
                        MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                        return;

                    oldImage = product.ImagePath;
                    context.Products.Remove(product);
                    context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                Error("Не удалось удалить товар. Проверьте подключение и наличие связанных заказов.", ex);
                return;
            }

            if (!ImageFiles.DeleteIfUnused(oldImage))
                Warn("Товар удалён, но его фотографию удалить не удалось.");

            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
