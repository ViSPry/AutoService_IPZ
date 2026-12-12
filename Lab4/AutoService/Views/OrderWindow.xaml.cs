using System.Windows;
using System.Windows.Controls;
using AutoService.Models;
using AutoService.Networking;
using System.Text.Json;
namespace AutoService.Views;
public partial class OrderWindow : Window
{
    public OrderWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            try
            {
                var response = await ConnectionState.Current.SendAsync("GET_CARS");
                CarBox.ItemsSource = response.GetProperty("Data").Deserialize<List<Car>>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка завантаження авто"); }
        };
        ServiceBox.SelectedIndex = 0; DateBox.SelectedDate = DateTime.Today.AddDays(1);
    }
    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CarBox.SelectedItem is not Car car) throw new Exception("Спочатку додайте та виберіть автомобіль.");
            if (ServiceBox.SelectedItem is not ComboBoxItem service || DateBox.SelectedDate is not DateTime date) throw new Exception("Оберіть послугу та дату.");
            if (date.Date < DateTime.Today) throw new Exception("Дата не може бути в минулому.");
            
            await ConnectionState.Current.SendAsync("CREATE_ORDER", new { Vin = car.Vin, Service = service.Content.ToString() ?? "", Date = date.ToString("yyyy-MM-dd") });
            MessageBox.Show("Запис створено в SQLite."); DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка"); }
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
}
