using System.Windows;
using System.Windows.Controls;
using AutoService.Models;
using AutoService.Networking;
namespace AutoService.Views;
public partial class CarWindow : Window
{
    private readonly Car car = new();
    public CarWindow()
    {
        InitializeComponent(); DataContext = car;
        BrandBox.ItemsSource = CarCatalog.Models.Keys.ToList();
        YearBox.ItemsSource = Enumerable.Range(2000, DateTime.Now.Year - 1999).Reverse().ToList();
    }
    private void Selection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (BrandBox == null || YearBox == null || ModelBox == null) return;
        ModelBox.ItemsSource = BrandBox.SelectedItem is string brand && YearBox.SelectedItem is int year ? CarCatalog.For(brand, year).ToList() : null;
    }
    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (BrandBox.SelectedItem is not string brand || YearBox.SelectedItem is not int year || ModelBox.SelectedItem is not string model) throw new Exception("Оберіть марку, рік та модель.");
            car.Vin = car.Vin.Trim().ToUpperInvariant();
            if (car.Vin.Length != 17 || !car.Vin.All(char.IsLetterOrDigit)) throw new Exception("VIN має містити 17 літер або цифр.");
            
            car.Brand = brand; car.Model = model; car.Year = year;
            car.OwnerLogin = DemoData.CurrentUser?.Login ?? throw new Exception("Спочатку увійдіть у систему.");
            await ConnectionState.Current.SendAsync("ADD_CAR", new { car.Vin, car.Brand, car.Model, car.Year });
            MessageBox.Show($"Автомобіль {car.Brand} {car.Model} додано до SQLite для {car.OwnerLogin}.");
            DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка"); }
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
}
