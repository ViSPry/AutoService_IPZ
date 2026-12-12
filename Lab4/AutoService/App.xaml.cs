using AutoService.Networking;
using System.Windows;
using AutoService.Models;
namespace AutoService;
public partial class App : Application
{
    protected override void OnExit(ExitEventArgs e)
    {
        ConnectionState.Current.Dispose();
        base.OnExit(e);
    }
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try { DemoData.Load(); }
        catch (Exception ex) { MessageBox.Show("Не вдалося прочитати локальні дані: " + ex.Message); }
    }
}
