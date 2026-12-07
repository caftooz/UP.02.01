using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Interop;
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
        CheckProductChanges(window, output);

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
        CheckOrderChanges(window, product, output);
        CheckProductValidation(window, product);
        Logout(window, frame);
        window.Close();
    }

    private static void CheckProductChanges(Window owner, string output)
    {
        const string article = "QA-TEST";
        var created = RunModal(new ProductEditWindow(null), owner, modal =>
        {
            Find<TextBox>(modal, "ArticleTextBox").Text = article;
            Find<TextBox>(modal, "NameTextBox").Text = "Тестовая карточка";
            Find<TextBox>(modal, "PriceTextBox").Text = "105.25";
            Find<TextBox>(modal, "QuantityTextBox").Text = "2";
            Find<TextBox>(modal, "DiscountTextBox").Text = "12";
            foreach (var name in new[] { "CategoryComboBox", "ManufacturerComboBox", "SupplierComboBox", "UnitComboBox" })
            {
                Find<ComboBox>(modal, name).SelectedIndex = 0;
            }
            Capture(modal, output, "09-product-created");
            Click(modal, "SaveButton");
        });
        Assert(created, "Product create confirmed by WPF");
        int id;
        using (var context = new BicycleShopEntities())
        {
            var saved = context.Products.Single(row => row.Article == article);
            id = saved.Id;
            Assert(saved.Price == 105.25m && saved.Quantity == 2, "Product persisted with decimal price");
        }
        var edited = RunModal(new ProductEditWindow(new Products { Id = id }), owner, modal =>
        {
            Find<TextBox>(modal, "QuantityTextBox").Text = "3";
            Click(modal, "SaveButton");
        });
        Assert(edited, "Product edit confirmed by WPF");
        using (var context = new BicycleShopEntities())
        {
            Assert(context.Products.Single(row => row.Id == id).Quantity == 3, "Product edit persisted");
        }
        var deleted = RunModal(new ProductEditWindow(new Products { Id = id }), owner, modal =>
            ReplyToPrompt(modal, "Подтверждение удаления", 6, () => Click(modal, "DeleteButton")));
        using (var context = new BicycleShopEntities())
        {
            Assert(deleted && !context.Products.Any(row => row.Id == id), "Product CRUD through WPF");
        }

    }

    private static void CheckProductValidation(Window owner, Products referenced)
    {
        RunModal(new ProductEditWindow(referenced), owner, modal =>
        {
            ReplyToPrompt(modal, "Предупреждение", 1, () => Click(modal, "DeleteButton"));
            Assert(modal.IsVisible, "Referenced product form remained open");
            modal.DialogResult = false;
        });
        using (var context = new BicycleShopEntities())
        {
            Assert(context.Products.Any(row => row.Id == referenced.Id), "Referenced product blocked in WPF");
        }

        RunModal(new ProductEditWindow(null), owner, modal =>
        {
            Find<TextBox>(modal, "ArticleTextBox").Text = "QA-INVALID";
            Find<TextBox>(modal, "NameTextBox").Text = "Проверка цены";
            Find<TextBox>(modal, "PriceTextBox").Text = "-1";
            ReplyToPrompt(modal, "Предупреждение", 1, () => Click(modal, "SaveButton"));
            Assert(modal.IsVisible, "Invalid product form remained open");
            modal.DialogResult = false;
        });
        using (var context = new BicycleShopEntities())
        {
            Assert(!context.Products.Any(row => row.Article == "QA-INVALID"), "Negative price rejected in WPF");
        }
    }

    private static void CheckOrderChanges(Window owner, Products product, string output)
    {
        const int pickupCode = 996;
        var created = RunModal(new OrderEditWindow(null), owner, modal =>
        {
            foreach (var name in new[] { "StatusComboBox", "PickupComboBox", "UserComboBox" })
            {
                Find<ComboBox>(modal, name).SelectedIndex = 0;
            }
            Find<TextBox>(modal, "PickupCodeTextBox").Text = pickupCode.ToString();
            Find<ComboBox>(modal, "ProductComboBox").SelectedValue = product.Id;
            Find<TextBox>(modal, "QuantityTextBox").Text = "2";
            ClickCaption(modal, "Добавить / изменить");
            Capture(modal, output, "10-order-created");
            ClickCaption(modal, "Сохранить");
        });
        Assert(created, "Order create confirmed by WPF");
        int id;
        using (var context = new BicycleShopEntities())
        {
            id = context.Orders.Single(order => order.PickupCode == pickupCode).Id;
            Assert(context.OrderProducts.Single(line => line.OrderId == id).Quantity == 2, "Order position persisted");
        }
        var edited = RunModal(new OrderEditWindow(id), owner, modal =>
        {
            Find<ComboBox>(modal, "ProductComboBox").SelectedValue = product.Id;
            Find<TextBox>(modal, "QuantityTextBox").Text = "4";
            ClickCaption(modal, "Добавить / изменить");
            ClickCaption(modal, "Сохранить");
        });
        Assert(edited, "Order edit confirmed by WPF");
        using (var context = new BicycleShopEntities())
        {
            Assert(context.OrderProducts.Single(line => line.OrderId == id).Quantity == 4, "Order position update persisted");
        }
        var deleted = RunModal(new OrderEditWindow(id), owner, modal =>
            ReplyToPrompt(modal, "Подтверждение удаления", 6, () => Click(modal, "DeleteButton")));
        using (var context = new BicycleShopEntities())
        {
            Assert(deleted && !context.Orders.Any(row => row.Id == id) &&
                !context.OrderProducts.Any(line => line.OrderId == id), "Order CRUD through WPF");
        }
    }

    private static bool RunModal(Window dialog, Window owner, Action<Window> act)
    {
        dialog.Owner = owner;
        Exception failure = null;
        dialog.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                dialog.UpdateLayout();
                act(dialog);
                Assert(!dialog.IsVisible, "Modal action completed");
            }
            catch (Exception exception)
            {
                failure = exception;
                if (dialog.IsVisible)
                {
                    dialog.Close();
                }
            }
        }));
        var result = dialog.ShowDialog();
        if (failure != null)
        {
            throw new InvalidOperationException("Verification of a modal form failed", failure);
        }
        return result == true;
    }

    private static void ReplyToPrompt(Window owner, string title, int button, Action openPrompt)
    {
        var ownerHandle = new WindowInteropHelper(owner).Handle;
        var processId = (uint)Process.GetCurrentProcess().Id;
        using (var handled = new ManualResetEventSlim())
        using (var timer = new Timer(_ =>
        {
            var prompt = FindWindow("#32770", title);
            if (prompt == IntPtr.Zero || handled.IsSet)
            {
                return;
            }
            GetWindowThreadProcessId(prompt, out uint windowProcess);
            if (windowProcess != processId)
            {
                return;
            }
            if (button == 1)
            {
                PostMessage(prompt, 0x0010, IntPtr.Zero, IntPtr.Zero);
            }
            else if (GetWindow(prompt, 4) == ownerHandle)
            {
                PostMessage(prompt, 0x0111, new IntPtr(button), IntPtr.Zero);
            }
            else
            {
                return;
            }
            handled.Set();
        }, null, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100)))
        {
            openPrompt();
            Assert(handled.Wait(1000), "Expected native feedback dialog was displayed");
        }
    }

    private static void ClickCaption(DependencyObject container, string caption)
    {
        var button = FindButton(container, caption) ?? throw new InvalidOperationException("Missing button " + caption);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static Button FindButton(DependencyObject container, string caption)
    {
        if (container is Button button && Equals(button.Content, caption))
        {
            return button;
        }
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(container); index++)
        {
            var match = FindButton(VisualTreeHelper.GetChild(container, index), caption);
            if (match != null)
            {
                return match;
            }
        }
        return null;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string title);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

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
