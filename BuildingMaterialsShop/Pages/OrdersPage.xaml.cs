using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BuildingMaterialsShop.Windows;

namespace BuildingMaterialsShop.Views
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            AddOrderButton.Visibility = SessionService.CanManageOrders
                ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            if (!SessionService.CanViewOrders)
            {
                OrdersListView.ItemsSource = null;
                return;
            }
            try
            {
                using (var context = new BuildingMaterialsShopEntities())
                {
                    var orders = context.Orders.AsNoTracking()
                        .Include(o => o.OrderStatuses)
                        .Include(o => o.PickupPoints)
                        .Include(o => o.Users)
                        .Include(o => o.OrderProducts.Select(p => p.Products))
                        .OrderBy(o => o.Id).ToList();
                    OrdersListView.ItemsSource = orders;
                    CountTextBlock.Text = $"Заказов: {orders.Count}";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                MessageBox.Show("Не удалось загрузить заказы. Проверьте подключение к БД.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        private void OrderCard_Click(object sender, MouseButtonEventArgs e)
        {
            var order = (sender as FrameworkElement)?.DataContext as Orders;
            if (order != null)
                OpenEditor(order.Id);
        }

        private void OpenEditor(int? orderId)
        {
            if (!SessionService.CanManageOrders)
                return;
            try
            {
                var window = new OrderEditWindow(orderId) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() == true)
                    LoadOrders();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                MessageBox.Show("Не удалось открыть заказ. Проверьте подключение к БД.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
