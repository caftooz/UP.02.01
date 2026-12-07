using System;
using System.Linq;
using System.Windows;

namespace BicycleShop.Windows
{
    /// <summary>
    /// Логика взаимодействия для ProductEditWindow.xaml
    /// </summary>
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;

        private bool IsEditMode => _productId.HasValue;

        public ProductEditWindow(Products product = null)
        {
            InitializeComponent();

            _productId = product?.Id;

            Title = IsEditMode
                ? "Редактирование товара"
                : "Добавление товара";

            IdPanel.Visibility = IsEditMode
                ? Visibility.Visible
                : Visibility.Collapsed;

            DeleteButton.Visibility = IsEditMode
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadDirectories();

            if (IsEditMode)
            {
                LoadProduct(product);
            }

            DataContext = product ?? new Products();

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
        }

        private void LoadDirectories()
        {
            CategoryComboBox.ItemsSource = Core.Context.Categories.AsNoTracking().ToList();
            ManufacturerComboBox.ItemsSource = Core.Context.Manufacturers.AsNoTracking().ToList();
            SupplierComboBox.ItemsSource = Core.Context.Suppliers.AsNoTracking().ToList();
            UnitComboBox.ItemsSource = Core.Context.Units.AsNoTracking().ToList();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageProducts)
            {
                return;
            }
            if (string.IsNullOrWhiteSpace(NameTextBox.Text) || string.IsNullOrWhiteSpace(ArticleTextBox.Text))
            {
                MessageBox.Show(
                    "Введите название и артикул товара.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }
            if (!decimal.TryParse(PriceTextBox.Text, out decimal price) || price < 0)
            {
                MessageBox.Show(
                    "Введите корректную неотрицательную цену.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }
            if (!int.TryParse(QuantityTextBox.Text, out int quantity) || quantity < 0)
            {
                MessageBox.Show(
                    "Введите корректное неотрицательное количество.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }
            if (!decimal.TryParse(DiscountTextBox.Text, out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show(
                    "Введите корректную неотрицательную скидку (0-100).",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }
            if (CategoryComboBox.SelectedItem == null ||
                ManufacturerComboBox.SelectedItem == null ||
                SupplierComboBox.SelectedItem == null ||
                UnitComboBox.SelectedItem == null)
            {
                MessageBox.Show(
                    "Заполните все выпадающие списки.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                using (var context = new BicycleShopEntities())
                {
                    Products product;

                    if (IsEditMode)
                    {
                        product = context.Products
                            .FirstOrDefault(p => p.Id == _productId.Value);

                        if (product == null)
                        {
                            MessageBox.Show("Товар больше не существует.");
                            return;
                        }
                    }
                    else
                    {
                        product = new Products();
                        context.Products.Add(product);
                    }

                    string article = ArticleTextBox.Text.Trim();

                    bool articleExists = context.Products.Any(p =>
                        p.Article == article &&
                        p.Id != (_productId ?? 0));

                    if (articleExists)
                    {
                        MessageBox.Show("Товар с таким артикулом уже существует.");
                        return;
                    }

                    product.Article = article;

                    product.Name = NameTextBox.Text.Trim();
                    product.Description = DescriptionTextBox.Text.Trim();
                    product.Price = price;
                    product.Quantity = quantity;
                    product.Discount = discount;

                    product.CategoryId = (int)CategoryComboBox.SelectedValue;
                    product.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                    product.SupplierId = (int)SupplierComboBox.SelectedValue;
                    product.UnitId = (int)UnitComboBox.SelectedValue;

                    context.SaveChanges();
                }

                DialogResult = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                MessageBox.Show(
                    "Не удалось сохранить товар. Проверьте введённые данные.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            bool hasOrders = Core.Context.OrderProducts.Any(op => op.ProductId == _productId.Value);

            if (hasOrders)
            {
                MessageBox.Show(
                    "Невозможно удалить товар, так как он используется в заказах.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Вы действительно хотите удалить этот товар?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            using (var context = new BicycleShopEntities())
            {
                var product = context.Products.FirstOrDefault(p => p.Id == _productId.Value);
                if (product != null)
                {
                    context.Products.Remove(product);
                    context.SaveChanges();
                }
            }

            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
