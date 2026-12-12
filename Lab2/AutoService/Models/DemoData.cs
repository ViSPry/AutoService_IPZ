using System.Collections.ObjectModel;
namespace AutoService.Models;
public static class DemoData
{
 // Тимчасові дані для демонстрації GUI. БД і сервер будуть у наступних лабораторних.
 public static Client? RegisteredClient { get; set; }
 public static ObservableCollection<Car> Cars { get; } = new();
 public static ObservableCollection<RepairOrder> Orders { get; } = new();
}
