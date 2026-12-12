using System.Windows;
using AutoService.Models;
using AutoService.Networking;

namespace AutoService.Views;
public partial class LoginWindow : Window
{
    public LoginWindow() { InitializeComponent(); }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        var button = (System.Windows.Controls.Button)sender;
        button.IsEnabled = false;
        try
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordInput.Password;
            if (login.Length == 0 || password.Length == 0)
                throw new Exception("Заповніть логін і пароль.");

            // Авторизація тільки через TCP-сервер і SQLite, а не локальний DemoData.
            var result = await ConnectionState.Current.LoginAsync(login, password);
            string name = result.GetProperty("Name").GetString() ?? login;
            string role = result.GetProperty("Role").GetString() ?? "Client";
            var user = new Client { Login = login, Name = name, Role = role };
            DemoData.CurrentUser = user;

            // Старі демонстраційні екрани ЛР2 залишаються доступними.
            // Їхні автомобілі/замовлення ще зберігаються локально; перенесення до SQLite — окремий етап.
            if (role == "Admin") new AdminWindow().Show();
            else new MainWindow(user).Show();
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка підключення або входу", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { button.IsEnabled = true; }
    }
    private void Register_Click(object sender, RoutedEventArgs e) { new RegisterWindow { Owner = this }.ShowDialog(); }
    private void Guest_Click(object sender, RoutedEventArgs e) { new GuestWindow().Show(); Close(); }
}
