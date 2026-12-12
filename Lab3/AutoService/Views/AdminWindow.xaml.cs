using AutoService.Networking;
using System.Windows;
using System.Windows.Controls;
using System.Text;
using AutoService.Models;
using Microsoft.Win32;
using System.Text.Json;

namespace AutoService.Views;
public partial class AdminWindow : Window
{
    public AdminWindow()
    {
        InitializeComponent(); StatusBox.SelectedIndex = 0;
        Loaded += async (_, _) => await RefreshFromServerAsync();
    }
    private async Task RefreshFromServerAsync()
    {
        try
        {
            var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var clients = await ConnectionState.Current.SendAsync("GET_CLIENTS");
            var cars = await ConnectionState.Current.SendAsync("GET_ALL_CARS");
            var orders = await ConnectionState.Current.SendAsync("GET_ALL_ORDERS");
            DemoData.Clients.Clear(); foreach (var item in clients.GetProperty("Data").Deserialize<List<Client>>(options) ?? new List<Client>()) DemoData.Clients.Add(item);
            DemoData.Cars.Clear(); foreach (var item in cars.GetProperty("Data").Deserialize<List<Car>>(options) ?? new List<Car>()) DemoData.Cars.Add(item);
            DemoData.Orders.Clear(); foreach (var item in orders.GetProperty("Data").Deserialize<List<RepairOrder>>(options) ?? new List<RepairOrder>()) DemoData.Orders.Add(item);
            Refresh();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка оновлення з сервера"); }
    }
    private void Refresh()
    {
        string q = SearchBox.Text.Trim();
        bool Match(params string[] values) => values.Any(x => x.Contains(q, StringComparison.OrdinalIgnoreCase));
        ClientsGrid.ItemsSource = DemoData.Clients.Where(x => Match(x.Name, x.Login, x.Role)).ToList();
        CarsGrid.ItemsSource = DemoData.Cars.Where(x => Match(x.OwnerLogin, x.Brand, x.Model, x.Vin)).ToList();
        OrdersGrid.ItemsSource = DemoData.Orders.Where(x => Match(x.OwnerLogin, x.Car, x.Service, x.Status, x.Id.ToString())).OrderByDescending(x => x.Date).ToList();
        StatsText.Text = $"Клієнтів: {DemoData.Clients.Count(x => x.Role != "Admin")}     Автомобілів: {DemoData.Cars.Count}     Записів: {DemoData.Orders.Count}     Очікують: {DemoData.Orders.Count(x => x.Status == "Очікує")}     У роботі: {DemoData.Orders.Count(x => x.Status == "У роботі")}";
    }
    private void Search_Changed(object sender, TextChangedEventArgs e) { if (ClientsGrid != null) Refresh(); }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshFromServerAsync();
    private async void Status_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (OrdersGrid.SelectedItem is not RepairOrder order) throw new Exception("Виберіть запис у таблиці.");
            if (StatusBox.SelectedItem is not ComboBoxItem status) throw new Exception("Оберіть статус.");
            await ConnectionState.Current.SendAsync("UPDATE_STATUS", new { order.Id, Status = status.Content.ToString() ?? "Очікує" });
            await RefreshFromServerAsync();
            MessageBox.Show("Статус оновлено.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка"); }
    }
    private void Details_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not RepairOrder o) { MessageBox.Show("Виберіть запис."); return; }
        var client = DemoData.Clients.FirstOrDefault(x => x.Login == o.OwnerLogin);
        MessageBox.Show($"Запис №{o.Id}\nКлієнт: {client?.Name ?? o.OwnerLogin}\nЛогін: {o.OwnerLogin}\nАвтомобіль: {o.Car}\nПослуга: {o.Service}\nДата: {o.Date:dd.MM}\nСтатус: {o.Status}", "Деталі замовлення");
    }
    private void Export_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "orders.csv" };
            if (dialog.ShowDialog() != true) return;
            static string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
            var lines = new List<string> { "Id;Client;Car;Service;Date;Status" };
            lines.AddRange(DemoData.Orders.Select(x => string.Join(";", x.Id.ToString(), Csv(x.OwnerLogin), Csv(x.Car), Csv(x.Service), x.Date.ToString("yyyy-MM-dd"), Csv(x.Status))));
            System.IO.File.WriteAllLines(dialog.FileName, lines, new UTF8Encoding(true));
            MessageBox.Show("CSV-файл збережено.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка експорту"); }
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
