using HazardMap.Services;
using System;
using System.Collections.Generic;
using System.Text;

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
    }
}