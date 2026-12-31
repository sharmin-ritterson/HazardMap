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
}