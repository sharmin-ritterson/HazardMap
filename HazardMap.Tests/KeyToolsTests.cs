using HazardMap.Security;

namespace HazardMap.Tests
{
    public class KeyToolsTests
    {
        [Fact]
        public void Hash_AnyText_Has64Characters()
        {
            // Arrange
            string text = "hello";

            // Act
            string hash = KeyTools.Hash(text);

            // Assert
            Assert.Equal(64, hash.Length);
        }

        [Fact]
        public void IsValid_WrongKey_ReturnsFalse()
        {
            // Arrange
            string[] validHashes = { KeyTools.Hash("correct-key") };

            // Act
            bool result = KeyTools.IsValid("hello", validHashes);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_RightKey_ReturnsTrue()
        {
            // Arrange
            string[] validHashes = { KeyTools.Hash("correct-key") };
      

            // Act
      
            bool result = KeyTools.IsValid("correct-key", validHashes);

            // Assert
            Assert.True(result);
        }
    }
}
