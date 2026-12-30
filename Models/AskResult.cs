using HazardMap.Services;

namespace HazardMap.Models;

// What /api/ask gives back: the answer and the location for the map
public class AskResult
{
    public string Answer { get; set; } = "";
    public HashSet<string> Sources { get; set; } = new();
    public GeocodeResult? Place { get; set; }
    public GeocodeResult? ApproximatePlace { get; set; }
}   