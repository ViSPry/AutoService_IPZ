using System.Windows;
using System.Windows.Controls;
using AutoService.Models;
namespace AutoService.Views;
public partial class GuestWindow : Window
{
    public GuestWindow()
    {
        InitializeComponent();
        BrandBox.ItemsSource = CarCatalog.Models.Keys.ToList();
        YearBox.ItemsSource = Enumerable.Range(2000, DateTime.Now.Year - 1999).Reverse().ToList();
    }
    private void Selection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ModelsList == null) return;
        ModelsList.ItemsSource = BrandBox.SelectedItem is string brand && YearBox.SelectedItem is int year ? CarCatalog.For(brand, year).ToList() : null;
    }
    private void Register_Click(object sender, RoutedEventArgs e) { new RegisterWindow { Owner = this }.ShowDialog(); }
    private void Back_Click(object sender, RoutedEventArgs e) { new LoginWindow().Show(); Close(); }
}
