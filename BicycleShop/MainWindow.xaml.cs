using BicycleShop.Views;
using System.Windows;

namespace BicycleShop
{
    public partial class MainWindow : Window
    {

        public MainWindow()
        {
            InitializeComponent();

            MainFrame.Navigate(new LoginPage());
            SessionService.OnLogined += SessionService_OnLogined;
        }

        private void SessionService_OnLogined()
        {
            FullNameTextBlock.Text = SessionService.CurrentUser?.FullName ?? "Гость";

            NavigationPanel.Visibility = Visibility.Visible;

            OrdersButton.Visibility = SessionService.CanViewOrders ? Visibility.Visible : Visibility.Collapsed;

            MainFrame.Navigate(new ProductsPage());
        }

        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            while (MainFrame.CanGoBack)
            {
                MainFrame.RemoveBackEntry();
            }
        }

        private void ProductsButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ProductsPage());
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanViewOrders)
            {
                return;
            }

            MainFrame.Navigate(new OrdersPage());
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            SessionService.Logout();

            NavigationPanel.Visibility = Visibility.Collapsed;
            FullNameTextBlock.Text = string.Empty;

            MainFrame.Navigate(new LoginPage());
        }
    }
}
