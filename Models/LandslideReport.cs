namespace HazardMap.Models;

public class LandslideReport
{
    public string Place { get; set; } = "";
    public string Date { get; set; } = "";

    public string Damage { get; set; } = "";
    public string Source { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double DistanceMiles { get; set; }

}

