using BicycleShop.Windows;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BicycleShop.Views
{
    public partial class ProductsPage : Page
    {
        private List<Products> _allProducts = new List<Products>();

        public ProductsPage()
        {
            InitializeComponent();

            FiltersPanel.Visibility = SessionService.CanFilterProducts ? Visibility.Visible : Visibility.Collapsed;
            AddProductButton.Visibility = SessionService.CanManageProducts ? Visibility.Visible : Visibility.Collapsed;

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

                ApplyFilters();

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading products: {ex.Message}");


                MessageBox.Show(
                    "Не удалось загрузить список товаров.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        private void Filters_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            IEnumerable<Products> products = _allProducts;

            if (SessionService.CanFilterProducts)
            {
                string[] words = SearchTextBox.Text.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);

                products = products.Where(p => MatchesSearch(p, words));

                switch (FilterComboBox.SelectedIndex)
                {
                    case 1:
                        products = products.Where(p =>
                            p.Discount >= 0 && p.Discount < 12);
                        break;

                    case 2:
                        products = products.Where(p =>
                            p.Discount >= 12 && p.Discount < 19);
                        break;

                    case 3:
                        products = products.Where(p =>
                            p.Discount >= 19);
                        break;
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
