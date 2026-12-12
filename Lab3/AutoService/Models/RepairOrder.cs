namespace AutoService.Models;
public class RepairOrder
{
    public int Id { get; set; }
    public string OwnerLogin { get; set; } = "";
    public string Car { get; set; } = "";
    public string Service { get; set; } = "";
    public DateTime Date { get; set; }
    public string Status { get; set; } = "Очікує";
}
