
using HazardMap.Services;

namespace HazardMap.Tests;

public class GeocodeToolsTests
{
    [Fact]
    public void ReadResult_CityHall_ReturnsLatitudeAndLongitude()
    {
        // Arrange: a real answer from the Census, shortened
        string json = """
            {
              "result": {
                "addressMatches": [
                  {
                    "matchedAddress": "600 4TH AVE, SEATTLE, WA, 98104",
                    "coordinates": { "x": -122.3303, "y": 47.6033 },
                    "addressComponents": { "state": "WA" }
                  }
                ]
              }
            }
            """;

        // Act
        GeocodeResult? place = GeocodeTools.ReadResult(json);

        // Assert
        Assert.NotNull(place);
        Assert.Equal(47.6033, place.Latitude);
        Assert.Equal(-122.3303, place.Longitude);
        Assert.Equal("WA", place.State);
    }

    [Fact]
    public void ReadResult_NoMatch_ReturnsNull()
    {
        // Arrange: the Census found nothing
        string json = """{ "result": { "addressMatches": [] } }""";

        // Act
        GeocodeResult? place = GeocodeTools.ReadResult(json);

        // Assert
        Assert.Null(place);
    }

}