using System.Windows;
using AutoService.Models;
namespace AutoService.Views;
public partial class MainWindow : Window
{
 public MainWindow(Client client)
 {
  InitializeComponent(); DataContext = client;
  CarsGrid.ItemsSource = DemoData.Cars; OrdersGrid.ItemsSource = DemoData.Orders;
 }
 private void Car_Click(object sender, RoutedEventArgs e) { new CarWindow { Owner = this }.ShowDialog(); }
 private void Order_Click(object sender, RoutedEventArgs e) { new OrderWindow { Owner = this }.ShowDialog(); }
 private void Logout_Click(object sender, RoutedEventArgs e) { new LoginWindow().Show(); Close(); }
}
