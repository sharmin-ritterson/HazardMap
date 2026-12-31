using HazardMap.Services;

namespace HazardMap.Tests;

public class EarthquakeToolsTests
{
    [Fact]
    public void PlaceInMiles_Kilometers_ReturnsMiles()
    {
        // Arrange: a real text from the USGS
        string place = "12 km ESE of Carbonado, Washington";

        // Act
        string result = EarthquakeTools.PlaceInMiles(place);

        // Assert
        Assert.Equal("7.5 miles ESE of Carbonado, Washington", result);
    }

    [Fact]
    public void ReadEarthquakes_OneEarthquake_ReadsAllFields()
    {
        // Arrange: a real earthquake from the USGS, shortened
        string json = """
            {
              "features": [
                {
                  "properties": {
                    "mag": 1.61,
                    "place": "1 km E of White Center, Washington",
                    "time": 1798532490030,
                    "url": "https://earthquake.usgs.gov/earthquakes/eventpage/uw714153671"
                  },
                  "geometry": { "coordinates": [-122.3388, 47.519, 31.54] }
                }
              ]
            }
            """;

        // Act
        List<Earthquake> quakes = EarthquakeTools.ReadEarthquakes(json);

        // Assert
        Earthquake quake = Assert.Single(quakes);
        Assert.Equal(47.519, quake.Latitude);
        Assert.Equal(-122.3388, quake.Longitude);
        Assert.Equal(1.61, quake.Magnitude, 1.0);
        Assert.Equal(19.6, quake.DepthMiles);
        Assert.Equal("0.6 miles E of White Center, Washington", quake.Place);
        Assert.Equal("Tue, Dec 29, 2026, 12:21 AM Pacific", quake.Time);
    }
}