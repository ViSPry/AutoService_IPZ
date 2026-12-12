using System.Windows;
using AutoService.Models;
using AutoService.Networking;

namespace AutoService.Views;
public partial class RegisterWindow : Window
{
    private readonly Client client = new();
    public RegisterWindow() { InitializeComponent(); DataContext = client; }
    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var button = (System.Windows.Controls.Button)sender;
        button.IsEnabled = false;
        try
        {
            client.Name = client.Name.Trim(); client.Login = client.Login.Trim();
            if (client.Name.Length == 0 || client.Login.Length < 3) throw new Exception("Введіть ім'я та логін від 3 символів.");
            if (PasswordInput.Password.Length < 6) throw new Exception("Пароль має містити щонайменше 6 символів.");
            if (PasswordInput.Password != ConfirmInput.Password) throw new Exception("Паролі не збігаються.");

            // Реєстрація у спільній SQLite через коротке окреме TCP-з'єднання.
            using var connection = new ServerConnection();
            await connection.ConnectAsync();
            await connection.SendAsync("REGISTER", new { client.Name, client.Login, Password = PasswordInput.Password });
            MessageBox.Show("Користувача зареєстровано на сервері. Тепер увійдіть.");
            DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Помилка реєстрації"); }
        finally { button.IsEnabled = true; }
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
}
