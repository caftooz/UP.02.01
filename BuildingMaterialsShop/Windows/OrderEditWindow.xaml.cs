using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BuildingMaterialsShop.Windows
{
    public partial class OrderEditWindow : Window
    {
        private readonly int? _orderId;
        private readonly ObservableCollection<OrderLine> _lines = new ObservableCollection<OrderLine>();
        private List<Products> _products = new List<Products>();

        public OrderEditWindow(int? orderId = null)
        {
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            if (!SessionService.CanManageOrders)
                throw new InvalidOperationException("Недостаточно прав.");

            _orderId = orderId;
            Title = orderId.HasValue ? "Редактирование заказа" : "Добавление заказа";
            DeleteButton.Visibility = orderId.HasValue ? Visibility.Visible : Visibility.Collapsed;
            OrderIdTextBlock.Text = orderId.HasValue ? $"Заказ № {orderId.Value}" : "Новый заказ";
            LinesGrid.ItemsSource = _lines;

            using (var context = new BuildingMaterialsShopEntities())
            {
                StatusComboBox.ItemsSource = context.OrderStatuses.AsNoTracking().OrderBy(s => s.Name).ToList();
                PickupComboBox.ItemsSource = context.PickupPoints.AsNoTracking().OrderBy(p => p.Address).ToList();
                UserComboBox.ItemsSource = context.Users.AsNoTracking().OrderBy(u => u.FullName).ToList();
                _products = context.Products.AsNoTracking().OrderBy(p => p.Article).ToList();
                ProductComboBox.ItemsSource = _products;

                if (orderId.HasValue)
                {
                    var order = context.Orders.AsNoTracking()
                        .Include(o => o.OrderProducts.Select(item => item.Products))
                        .FirstOrDefault(o => o.Id == orderId.Value);
                    if (order == null)
                        throw new InvalidOperationException("Заказ больше не существует.");
                    StatusComboBox.SelectedValue = order.StatusId;
                    PickupComboBox.SelectedValue = order.PickupPointId;
                    UserComboBox.SelectedValue = order.UserId;
                    OrderDatePicker.SelectedDate = order.OrderDate;
                    DeliveryDatePicker.SelectedDate = order.DeliveryDate;
                    PickupCodeTextBox.Text = order.PickupCode.ToString();
                    foreach (var item in order.OrderProducts.OrderBy(p => p.ProductId))
                        _lines.Add(new OrderLine
                        {
                            ProductId = item.ProductId,
                            Article = item.Products.Article,
                            Name = item.Products.Name,
                            Quantity = item.Quantity
                        });
                }
                else
                {
                    OrderDatePicker.SelectedDate = DateTime.Today;
                    DeliveryDatePicker.SelectedDate = DateTime.Today;
                    var status = context.OrderStatuses.AsNoTracking().FirstOrDefault(s => s.Name == "Новый");
                    if (status != null)
                        StatusComboBox.SelectedValue = status.Id;
                }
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

        private void LinesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LinesGrid.SelectedItem is OrderLine line)
            {
                ProductComboBox.SelectedValue = line.ProductId;
                QuantityTextBox.Text = line.Quantity.ToString();
            }
        }

        private void AddLine_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageOrders)
                return;
            if (!(ProductComboBox.SelectedItem is Products product) ||
                !int.TryParse(QuantityTextBox.Text, out int quantity) || quantity <= 0)
            {
                Warn("Выберите товар и укажите целое количество больше нуля.");
                return;
            }

            var line = new OrderLine
            {
                ProductId = product.Id,
                Article = product.Article,
                Name = product.Name,
                Quantity = quantity
            };
            var previous = _lines.FirstOrDefault(p => p.ProductId == product.Id);
            // Одна позиция на артикул: при повторном выборе меняем количество.
            if (previous == null)
                _lines.Add(line);
            else
                _lines[_lines.IndexOf(previous)] = line;
            LinesGrid.SelectedItem = line;
        }

        private void RemoveLine_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageOrders)
                return;
            if (LinesGrid.SelectedItem is OrderLine line)
                _lines.Remove(line);
            else
                Warn("Выберите позицию, которую необходимо убрать.");
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageOrders)
                return;
            if (StatusComboBox.SelectedValue == null || PickupComboBox.SelectedValue == null ||
                UserComboBox.SelectedValue == null)
            {
                Warn("Выберите статус, пункт выдачи и клиента.");
                return;
            }
            if (!OrderDatePicker.SelectedDate.HasValue || !DeliveryDatePicker.SelectedDate.HasValue ||
                DeliveryDatePicker.SelectedDate.Value.Date < OrderDatePicker.SelectedDate.Value.Date)
            {
                Warn("Укажите обе даты. Дата выдачи не может быть раньше даты заказа.");
                return;
            }
            if (!int.TryParse(PickupCodeTextBox.Text, out int code) || code < 0)
            {
                Warn("Введите неотрицательный целочисленный код получения.");
                return;
            }
            if (_lines.Count == 0)
            {
                Warn("Добавьте хотя бы один товар в заказ.");
                return;
            }

            try
            {
                using (var context = new BuildingMaterialsShopEntities())
                {
                    var order = _orderId.HasValue
                        ? context.Orders.Include(o => o.OrderProducts).FirstOrDefault(o => o.Id == _orderId.Value)
                        : new Orders();
                    if (order == null)
                    {
                        Warn("Заказ больше не существует.");
                        return;
                    }

                    order.StatusId = (int)StatusComboBox.SelectedValue;
                    order.PickupPointId = (int)PickupComboBox.SelectedValue;
                    order.UserId = (int)UserComboBox.SelectedValue;
                    order.OrderDate = OrderDatePicker.SelectedDate.Value.Date;
                    order.DeliveryDate = DeliveryDatePicker.SelectedDate.Value.Date;
                    order.PickupCode = code;
                    if (!_orderId.HasValue)
                        context.Orders.Add(order);

                    // Обновляем существующие строки вместо удаления и повторной вставки одинаковых ключей.
                    foreach (var previous in order.OrderProducts.ToList())
                    {
                        var line = _lines.FirstOrDefault(l => l.ProductId == previous.ProductId);
                        if (line == null)
                            context.OrderProducts.Remove(previous);
                        else
                            previous.Quantity = line.Quantity;
                    }
                    foreach (var line in _lines)
                    {
                        if (!order.OrderProducts.Any(p => p.ProductId == line.ProductId))
                            context.OrderProducts.Add(new OrderProducts
                            {
                                Orders = order,
                                ProductId = line.ProductId,
                                Quantity = line.Quantity
                            });
                    }

                    context.SaveChanges();
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                Error("Не удалось сохранить заказ. Проверьте данные и подключение к БД.", ex);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanManageOrders || !_orderId.HasValue)
                return;
            if (MessageBox.Show(this, "Удалить заказ и все его позиции?", "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            try
            {
                using (var context = new BuildingMaterialsShopEntities())
                {
                    var order = context.Orders.Include(o => o.OrderProducts)
                        .FirstOrDefault(o => o.Id == _orderId.Value);
                    if (order != null)
                    {
                        foreach (var line in order.OrderProducts.ToList())
                            context.OrderProducts.Remove(line);
                        context.Orders.Remove(order);
                        context.SaveChanges();
                    }
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                Error("Не удалось удалить заказ. Проверьте подключение к БД.", ex);
            }
        }
    }

    public class OrderLine
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
    }
}
