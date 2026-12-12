using System.Windows;
using AutoService.Models;
namespace AutoService.Views;
public partial class CarWindow : Window
{
 private readonly Car car = new();
 public CarWindow() { InitializeComponent(); DataContext = car; }
 private void Save_Click(object sender, RoutedEventArgs e)
 {
  try
  {
   if (string.IsNullOrWhiteSpace(car.Brand) || string.IsNullOrWhiteSpace(car.Model) || string.IsNullOrWhiteSpace(car.Vin)) throw new Exception("Заповніть усі поля.");
   if (!int.TryParse(YearBox.Text, out int year) || year < 1886 || year > DateTime.Now.Year + 1) throw new Exception("Некоректний рік випуску.");
   car.Year = year; DemoData.Cars.Add(car); DialogResult = true;
  }
  catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка"); }
 }
 private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
}
