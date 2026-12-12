using System.Windows;
using AutoService.Models;
namespace AutoService.Views;
public partial class LoginWindow : Window
{
 public LoginWindow() { InitializeComponent(); }
 private void Login_Click(object sender, RoutedEventArgs e)
 {
  try
  {
   if (string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrWhiteSpace(PasswordInput.Password)) throw new Exception("Заповніть логін і пароль.");
   var client = DemoData.RegisteredClient;
   if (client == null || client.Login != LoginBox.Text || client.Password != PasswordInput.Password) throw new Exception("Невірний логін або пароль. Спочатку зареєструйтеся.");
   new MainWindow(client).Show(); Close();
  }
  catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning); }
 }
 private void Register_Click(object sender, RoutedEventArgs e) { new RegisterWindow().ShowDialog(); }
}
