using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BicycleShop;
using BicycleShop.Views;
using BicycleShop.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: Verification.exe <case.txt> <capture-directory>");
            return 2;
        }

        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            return Run(args);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        var configuration = File.ReadAllLines(args[0]);
        var output = Directory.CreateDirectory(args[1]).FullName;
        Application.ResourceAssembly = typeof(App).Assembly;
        var app = new App();
        app.InitializeComponent();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                CheckApplication(configuration, output);
                app.Shutdown(0);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                app.Shutdown(1);
            }
        }));
        return app.Run();
    }

    private static void CheckApplication(string[] configuration, string output)
    {
        var window = (MainWindow)Application.Current.MainWindow;
        WaitForLayout(window);
        var frame = Find<Frame>(window, "MainFrame");
        var login = (LoginPage)frame.Content;
        Capture(window, output, "01-login");

        Click(login, "GuestLoginButton");
        WaitForLayout(window);
        CheckCatalog(window, frame, false, false, false);
        Assert(Find<TextBlock>(window, "FullNameTextBlock").Text == "Гость", "Guest identity");
        Capture(window, output, "02-guest");
        Logout(window, frame);

        SignIn(window, frame, configuration[0], configuration[1]);
        CheckCatalog(window, frame, false, false, false);
        Assert(Find<TextBlock>(window, "FullNameTextBlock").Text != "Гость", "Client name displayed");
        Capture(window, output, "03-client");
        Logout(window, frame);

        SignIn(window, frame, configuration[2], configuration[3]);
        var products = CheckCatalog(window, frame, true, true, false);
        var initial = products.Items.Count;
        var page = (ProductsPage)frame.Content;
        var search = Find<TextBox>(page, "SearchTextBox");
        var sort = Find<ComboBox>(page, "SortComboBox");
        var filter = Find<ComboBox>(page, "FilterComboBox");
        sort.SelectedIndex = 1;
        filter.SelectedItem = configuration[7];
        Assert(filter.SelectedIndex > 0, "Configured filter found");
        search.Text = configuration[6];
        Assert(products.Items.Count == 1 && ((Products)products.Items[0]).Article == configuration[6], "Search and filter combined");
        Assert(sort.SelectedIndex == 1, "Sort preserved through filtering");
        Capture(window, output, "04-manager-filter");
        search.Clear();
        filter.SelectedIndex = 0;
        Assert(products.Items.Count == initial, "Filter reset");
        Click(window, "OrdersButton");
        WaitForLayout(window);
        var orders = (OrdersPage)frame.Content;
        Assert(Find<ListView>(orders, "OrdersListView").Items.Count > 0 && !Visible(orders, "AddOrderButton"), "Read-only manager orders");
        Capture(window, output, "05-manager-orders");
        Logout(window, frame);

        SignIn(window, frame, configuration[4], configuration[5]);
        products = CheckCatalog(window, frame, true, true, true);
        Capture(window, output, "06-admin-catalog");
        var product = products.Items.Cast<Products>().First(item => item.Article == configuration[6]);
        var productEditor = new ProductEditWindow(product) { Owner = window };
        productEditor.Show();
        WaitForLayout(productEditor);
        Assert(Find<TextBox>(productEditor, "IdTextBox").IsReadOnly, "Product ID is read-only");
        Assert(Find<TextBox>(productEditor, "ArticleTextBox").Text == product.Article, "Product editor displays database record");
        Assert(Find<ComboBox>(productEditor, "CategoryComboBox").SelectedIndex >= 0, "Product category loaded");
        Capture(productEditor, output, "07-admin-product");
        productEditor.Close();

        Click(window, "OrdersButton");
        WaitForLayout(window);
        orders = (OrdersPage)frame.Content;
        Assert(Visible(orders, "AddOrderButton"), "Administrator add order permission");
        var firstOrder = (Orders)Find<ListView>(orders, "OrdersListView").Items[0];
        var orderEditor = new OrderEditWindow(firstOrder.Id) { Owner = window };
        orderEditor.Show();
        WaitForLayout(orderEditor);
        Assert(Find<DataGrid>(orderEditor, "LinesGrid").Items.Count > 0, "Order lines loaded");
        Assert(Find<ComboBox>(orderEditor, "StatusComboBox").SelectedIndex >= 0, "Order status loaded");
        Capture(orderEditor, output, "08-admin-order");
        orderEditor.Close();
        Logout(window, frame);
        window.Close();
    }

    private static ListView CheckCatalog(Window window, Frame frame, bool filter, bool orders, bool edit)
    {
        Assert(frame.Content is ProductsPage, "Catalog opened");
        var page = (ProductsPage)frame.Content;
        Assert(Visible(page, "FiltersPanel") == filter, "Catalog filtering permission");
        Assert(Visible(window, "OrdersButton") == orders, "Orders access permission");
        Assert(Visible(page, "AddProductButton") == edit, "Add product permission");
        var list = Find<ListView>(page, "ProductListView");
        Assert(list.Items.Count > 0, "Database products loaded");
        return list;
    }

    private static void Logout(Window window, Frame frame)
    {
        Click(window, "LogoutButton");
        WaitForLayout(window);
        Assert(frame.Content is LoginPage && SessionService.CurrentUser == null, "Logout returns to login");
    }

    private static void SignIn(Window window, Frame frame, string username, string password)
    {
        var login = (LoginPage)frame.Content;
        Find<TextBox>(login, "LoginTextBox").Text = username;
        Find<PasswordBox>(login, "PasswordTextBox").Password = password;
        Click(login, "LoginButton");
        WaitForLayout(window);
        Assert(SessionService.CurrentUser?.Login == username, "Credentials accepted for requested demo role");
    }

    private static T Find<T>(FrameworkElement element, string name) where T : FrameworkElement
    {
        return element.FindName(name) as T ?? throw new InvalidOperationException("Missing control " + name);
    }

    private static bool Visible(FrameworkElement element, string name) => Find<FrameworkElement>(element, name).Visibility == Visibility.Visible;

    private static void Click(FrameworkElement element, string name)
    {
        Find<Button>(element, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void Assert(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Failed: " + description);
        }
        Console.WriteLine("PASS " + description);
    }

    private static void WaitForLayout(Window window)
    {
        window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(window.UpdateLayout));
    }

    private static void Capture(Window window, string output, string name)
    {
        WaitForLayout(window);
        var visual = (FrameworkElement)window.Content;
        var image = new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth),
            (int)Math.Ceiling(visual.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image));
        using (var stream = File.Create(Path.Combine(output, name + ".png")))
        {
            png.Save(stream);
        }
    }
}
