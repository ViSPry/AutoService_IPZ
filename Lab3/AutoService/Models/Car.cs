namespace AutoService.Models;
public class Car
{
    public string OwnerLogin { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }
    public string Vin { get; set; } = "";
    public override string ToString() => $"{Brand} {Model} ({Year})";
}
