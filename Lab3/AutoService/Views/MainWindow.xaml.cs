using AutoService.Networking;
using System.Text.Json;
using System.Windows;
using AutoService.Models;
namespace AutoService.Views;
public partial class MainWindow : Window
{
    private readonly Client client;
    public MainWindow(Client user)
    {
        InitializeComponent(); client = user; DataContext = user;
        Loaded += async (_, _) =>
        {
            try { await RefreshAsync(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка читання з сервера"); }
        };
    }
    private async Task RefreshAsync()
    {
        var carsResponse = await ConnectionState.Current.SendAsync("GET_CARS");
        CarsGrid.ItemsSource = carsResponse.GetProperty("Data").Deserialize<List<Car>>(new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        var ordersResponse = await ConnectionState.Current.SendAsync("GET_ORDERS");
        OrdersGrid.ItemsSource = ordersResponse.GetProperty("Data").Deserialize<List<RepairOrder>>(new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
    }
    private async void Car_Click(object sender, RoutedEventArgs e)
    {
        if (new CarWindow { Owner = this }.ShowDialog() == true)
            try { await RefreshAsync(); } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    private async void Order_Click(object sender, RoutedEventArgs e)
    {
        if (new OrderWindow { Owner = this }.ShowDialog() == true)
            try { await RefreshAsync(); } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    private async void Logout_Click(object sender, RoutedEventArgs e)
    {
        try { await ConnectionState.Current.LogoutAsync(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка виходу"); }
        DemoData.CurrentUser = null;
        new LoginWindow().Show();
        Close();
    }
}
