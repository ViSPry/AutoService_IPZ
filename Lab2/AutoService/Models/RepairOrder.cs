namespace AutoService.Models;
public class RepairOrder
{
 public string Car { get; set; } = "";
 public string Service { get; set; } = "";
 public DateTime Date { get; set; }
 public string Status { get; set; } = "Очікує підтвердження";
}
