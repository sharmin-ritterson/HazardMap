using HazardMap.Services;
using HazardMap.Models;

namespace HazardMap.Tests
{
    public class LandslideReportToolsTests
    {
        [Fact]
        public void GetDistanceMiles_SamePoint_ReturnsZero()
        {
            // Arrange: Seattle City Hall
            double latitude = 47.6033;
            double longitude = -122.3303;

            // Act
            double miles = LandslideReportTools.GetDistanceMiles(latitude, longitude, latitude, longitude);

            // Assert
            Assert.Equal(0, miles);
        }

        [Fact]
        public void GetDistanceMiles_OneDegreeNorth_ReturnsAbout69Miles()
        {
            // Arrange: Seattle City Hall
            double latitude = 47.6033;
            double longitude = -122.3303;

            // Act
            double miles = LandslideReportTools.GetDistanceMiles(latitude, longitude, latitude +1 , longitude);

            // Assert
            Assert.Equal(69, miles,0.5);

        }

        [Fact]
        public void GetDistanceMiles_OneDegreeWest_ReturnsAbout47Miles()
        {
            // Arrange: Seattle City Hall
            double latitude = 47.6033;
            double longitude = -122.3303;

            // Act
            double miles = LandslideReportTools.GetDistanceMiles(latitude, longitude, latitude, longitude-1);

            // Assert
            Assert.Equal(47, miles, 1.0);
        }

        [Fact]
        public void CountWithin_FiveMiles_CountsOnlyCloseReports()
        {
            // Arrange: 4 invented landslides
            var reports = new List<LandslideReport>
            {
                new LandslideReport { DistanceMiles = 0.8 },
                new LandslideReport { DistanceMiles = 5.0 },
                new LandslideReport { DistanceMiles = 4.9 },
                new LandslideReport { DistanceMiles = 5.2 }
            };

            // Act
            int count = LandslideReportTools.CountWithin(reports, 5);

            // Assert
            Assert.Equal(3, count);
        }
    }
}