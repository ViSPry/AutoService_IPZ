using System.Windows;
using AutoService.Models;
namespace AutoService.Views;
public partial class RegisterWindow : Window
{
 private readonly Client client = new();
 public RegisterWindow() { InitializeComponent(); DataContext = client; }
 private void Save_Click(object sender, RoutedEventArgs e)
 {
  try
  {
   if (string.IsNullOrWhiteSpace(client.Name) || string.IsNullOrWhiteSpace(client.Login) || string.IsNullOrWhiteSpace(client.Password)) throw new Exception("Заповніть усі поля.");
   DemoData.RegisteredClient = client;
   MessageBox.Show("Реєстрація успішна. Тепер увійдіть."); DialogResult = true;
  }
  catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка"); }
 }
 private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
}
