using System.Windows;
using System.Windows.Controls;
using AutoService.Models;
namespace AutoService.Views;
public partial class OrderWindow : Window
{
 public OrderWindow() { InitializeComponent(); CarBox.ItemsSource = DemoData.Cars; ServiceBox.SelectedIndex = 0; DateBox.SelectedDate = DateTime.Today.AddDays(1); }
 private void Save_Click(object sender, RoutedEventArgs e)
 {
  try
  {
   if (CarBox.SelectedItem is not Car car) throw new Exception("Спочатку додайте та виберіть автомобіль.");
   if (ServiceBox.SelectedItem is not ComboBoxItem service || DateBox.SelectedDate is not DateTime date) throw new Exception("Оберіть послугу та дату.");
   if (date.Date < DateTime.Today) throw new Exception("Дата не може бути в минулому.");
   DemoData.Orders.Add(new RepairOrder { Car = car.ToString(), Service = service.Content.ToString() ?? "", Date = date });
   MessageBox.Show("Запис створено (демонстраційний режим)."); DialogResult = true;
  }
  catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка"); }
 }
 private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
}
