using Microsoft.Data.Sqlite;

namespace HazardMap;

// One SAMPLE landslide area = one row of the LandslideSample table
public class LandslideArea
{
    public string Place { get; set; } = "";
    public double Latitude { get; set; } = 0;
    public double Longitude { get; set; } = 0;
    public string Risk { get; set; } = "";
}

// Reads the SAMPLE landslide areas from the database
public static class LandslideTools
{
    public static List<LandslideArea> GetAll()
    {
        var areas = new List<LandslideArea>();

        using var connection = new SqliteConnection(LandslideDatabase.ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Place, Latitude, Longitude, Risk FROM LandslideSample";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var area = new LandslideArea();
            area.Place = reader.GetString(0);
            area.Latitude = reader.GetDouble(1);
            area.Longitude = reader.GetDouble(2);
            area.Risk = reader.GetString(3);
            areas.Add(area);
        }

        return areas;
    }
    // Box size around the address: 0.1 degree is about 11 km (7 miles) north-south
    private const double BoxSize = 0.1;

    // Finds the SAMPLE areas inside a box around one location
    public static List<LandslideArea> GetNear(double latitude, double longitude)
    {
        var areas = new List<LandslideArea>();

        using var connection = new SqliteConnection(LandslideDatabase.ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Place, Latitude, Longitude, Risk FROM LandslideSample
            WHERE Latitude  BETWEEN @MinLat AND @MaxLat
              AND Longitude BETWEEN @MinLon AND @MaxLon
            """;
        command.Parameters.AddWithValue("@MinLat", latitude - BoxSize);
        command.Parameters.AddWithValue("@MaxLat", latitude + BoxSize);
        command.Parameters.AddWithValue("@MinLon", longitude - BoxSize);
        command.Parameters.AddWithValue("@MaxLon", longitude + BoxSize);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var area = new LandslideArea();
            area.Place = reader.GetString(0);
            area.Latitude = reader.GetDouble(1);
            area.Longitude = reader.GetDouble(2);
            area.Risk = reader.GetString(3);
            areas.Add(area);
        }

        return areas;
    }


}