using BuildingMaterialsShop.Windows;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BuildingMaterialsShop.Views
{
    public partial class ProductsPage : Page
    {
        private List<Products> _allProducts = new List<Products>();

        public ProductsPage()
        {
            InitializeComponent();

            FiltersPanel.Visibility = SessionService.CanFilterProducts ? Visibility.Visible : Visibility.Collapsed;
            AddProductButton.Visibility = SessionService.CanManageProducts ? Visibility.Visible : Visibility.Collapsed;

            FilterLabel.Text = ShopSettings.FilterLabel;
            SortComboBox.ItemsSource = ShopSettings.SortOptions;
            SortComboBox.SelectedIndex = 0;

            SearchTextBox.TextChanged += Filters_Changed;
            SortComboBox.SelectionChanged += Filters_Changed;
            FilterComboBox.SelectionChanged += Filters_Changed;

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                _allProducts = Core.Context.Products
                    .AsNoTracking()
                    .Include(p => p.Categories)
                    .Include(p => p.Manufacturers)
                    .Include(p => p.Suppliers)
                    .Include(p => p.Units)
                    .ToList();

                UpdateFilterOptions();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading products: {ex.Message}");


                MessageBox.Show(
                    "Не удалось загрузить список товаров. Проверьте подключение к базе данных.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        private void Filters_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void UpdateFilterOptions()
        {
            var previous = FilterComboBox.SelectedItem as string;
            if (ShopSettings.Filter == CatalogFilter.Discount)
            {
                FilterComboBox.ItemsSource = new[] { "Все диапазоны", "0–11,99%", "12–18,99%", "19% и более" };
            }
            else
            {
                var names = _allProducts.Select(ShopSettings.GetFilterValue)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct()
                    .OrderBy(name => name);
                FilterComboBox.ItemsSource = new[] { ShopSettings.AllFilterValues }.Concat(names).ToArray();
            }

            FilterComboBox.SelectedItem = previous;
            if (FilterComboBox.SelectedIndex < 0)
            {
                FilterComboBox.SelectedIndex = 0;
            }
        }

        private void ApplyFilters()
        {
            IEnumerable<Products> products = _allProducts;

            if (SessionService.CanFilterProducts)
            {
                string[] words = SearchTextBox.Text.Split(
                    (char[])null,
                    StringSplitOptions.RemoveEmptyEntries);

                products = products.Where(p => MatchesSearch(p, words));

                if (ShopSettings.Filter != CatalogFilter.Discount && FilterComboBox.SelectedIndex > 0)
                {
                    var chosenName = (string)FilterComboBox.SelectedItem;
                    products = products.Where(p => ShopSettings.GetFilterValue(p) == chosenName);
                }
                else if (ShopSettings.Filter == CatalogFilter.Discount)
                {
                    products = FilterByDiscount(products, FilterComboBox.SelectedIndex);
                }

                switch (SortComboBox.SelectedIndex)
                {
                    case 1:
                        products = products.OrderBy(p => p.Price);
                        break;

                    case 2:
                        products = products.OrderByDescending(p => p.Price);
                        break;

                    case 3:
                        products = products.OrderBy(p => p.Quantity);
                        break;

                    case 4:
                        products = products.OrderByDescending(p => p.Quantity);
                        break;

                    case 5:
                        products = products.OrderBy(p => p.Discount);
                        break;

                    case 6:
                        products = products.OrderByDescending(p => p.Discount);
                        break;
                }
            }

            var result = products.ToList();
            ProductListView.ItemsSource = result;

            ResultCountTextBlock.Text =
                $"Найдено: {result.Count} из {_allProducts.Count}";
        }

        private static IEnumerable<Products> FilterByDiscount(IEnumerable<Products> products, int index)
        {
            switch (index)
            {
                case 1: return products.Where(product => product.Discount < 12);
                case 2: return products.Where(product => product.Discount >= 12 && product.Discount < 19);
                case 3: return products.Where(product => product.Discount >= 19);
                default: return products;
            }
        }

        /// <summary>Проверяет наличие каждого слова запроса среди текстовых характеристик товара.</summary>
        /// <param name="product">Проверяемый товар.</param>
        /// <param name="words">Отдельные слова поисковой строки.</param>
        /// <returns>Истина, если совпадают все слова без учёта регистра.</returns>
        private bool MatchesSearch(Products product, string[] words)
        {
            string text = string.Join(" ",
                product.Article,
                product.Name,
                product.Description,
                product.Categories?.Name,
                product.Manufacturers?.Name,
                product.Suppliers?.Name,
                product.Units?.Name);

            return words.All(word =>
                text.IndexOf(
                    word,
                    StringComparison.OrdinalIgnoreCase) >= 0);
        }
        private void ProductCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (!SessionService.CanManageProducts)
                return;
            var product = (sender as FrameworkElement)?.DataContext as Products;
            if (product != null)
                OpenEditor(product);
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        private void OpenEditor(Products product)
        {
            if (!SessionService.CanManageProducts)
                return;
            try
            {
                var window = new ProductEditWindow(product) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() == true)
                    LoadProducts();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                MessageBox.Show("Не удалось открыть форму товара. Проверьте подключение к БД.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
