using HazardMap.Models;
using System.Globalization;
using System.Text.Json;

namespace HazardMap.Services;

// Works with the real landslide reports from Washington State
public static class LandslideReportTools
{
    private static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

    // 20 miles in meters: the service wants meters
    private const int SearchMeters = 32187;

    // The size of the Earth: from the center to the surface, in miles
    private const double EarthRadiusMiles = 3958.8;

    // Location in -> list of reported landslides within 20 miles, closest first
    public static async Task<List<LandslideReport>> FindNearAsync(double latitude, double longitude)
    {
        // This service wants the longitude FIRST
        string url = "https://services.arcgis.com/4x406oNViizbGo13/arcgis/rest/services"
            + "/Recently_Reported_Landslides_in_Washington_State/FeatureServer/0/query"
            + "?where=1%3D1"
            + "&geometry=" + longitude.ToString(CultureInfo.InvariantCulture)
            + "," + latitude.ToString(CultureInfo.InvariantCulture)
            + "&geometryType=esriGeometryPoint"
            + "&inSR=4326"
            + "&spatialRel=esriSpatialRelIntersects"
            + "&distance=" + SearchMeters
            + "&units=esriSRUnit_Meter"
            + "&outFields=NEAREST_PLACE,DATE_SHOWN,DAMAGE_DESC,INFO_SOURCE"
            + "&outSR=4326"
            + "&f=geojson";

        string json = await client.GetStringAsync(url);

        return ReadLandslides(json, latitude, longitude);
    }

    public static List<LandslideReport> ReadLandslides(string json, double latitude, double longitude)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement features = doc.RootElement.GetProperty("features");

        List<LandslideReport> list = new List<LandslideReport>();

        foreach (JsonElement feature in features.EnumerateArray())
        {
            JsonElement properties = feature.GetProperty("properties");
            JsonElement coordinates = feature.GetProperty("geometry").GetProperty("coordinates");

            // Unix time (milliseconds) -> a date. We show only the day, so we stay in UTC.
            long milliseconds = properties.GetProperty("DATE_SHOWN").GetInt64();
            DateTimeOffset date = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);

            LandslideReport report = new LandslideReport();
            report.Place = properties.GetProperty("NEAREST_PLACE").GetString() ?? "";
            report.Date = date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            report.Damage = properties.GetProperty("DAMAGE_DESC").GetString() ?? "";
            report.Source = properties.GetProperty("INFO_SOURCE").GetString() ?? "";
            report.Latitude = coordinates[1].GetDouble();     // order: [longitude, latitude]
            report.Longitude = coordinates[0].GetDouble();
            report.DistanceMiles = Math.Round(GetDistanceMiles(latitude, longitude, report.Latitude, report.Longitude), 1);
            list.Add(report);
        }

        return list.OrderBy(report => report.DistanceMiles).ToList();
    }

    // Counts the reports that are not farther away than maxMiles
    public static int CountWithin(List<LandslideReport> reports, double maxMiles)
    {
        return reports.Count(report => report.DistanceMiles <= maxMiles);
    }

    // Two points in -> the distance between them in miles (haversine formula)
    public static double GetDistanceMiles(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        // The math functions need radians, not degrees
        double latitudeDifference = double.DegreesToRadians(latitude2 - latitude1);
        double longitudeDifference = double.DegreesToRadians(longitude2 - longitude1);

        double a = Math.Pow(Math.Sin(latitudeDifference / 2), 2)
            + Math.Cos(double.DegreesToRadians(latitude1))
            * Math.Cos(double.DegreesToRadians(latitude2))
            * Math.Pow(Math.Sin(longitudeDifference / 2), 2);

        return 2 * EarthRadiusMiles * Math.Asin(Math.Sqrt(a));
    }
}
