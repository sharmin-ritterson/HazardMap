using HazardMap.Security;

namespace HazardMap.Tests;

public class QuestionLimitTests
{
    // Runs one time, before the first test in this class
    static QuestionLimitTests()
    {
        string testFile = Path.Combine(Path.GetTempPath(), "hazardmap-test-" + Guid.NewGuid() + ".db");
        Environment.SetEnvironmentVariable("HAZARDMAP_DB", testFile);
        QuestionLimit.CreateIfMissing();
    }

    [Fact]
    public void TryUse_ThirdQuestionWithLimitTwo_ReturnsFalse()
    {
        // Arrange
        string keyHash = "invented-key";
        int maxPerDay = 2;

        // Act
        bool first = QuestionLimit.TryUse(keyHash, maxPerDay);
        bool second = QuestionLimit.TryUse(keyHash, maxPerDay);
        bool third = QuestionLimit.TryUse(keyHash, maxPerDay);

        // Assert
        Assert.True(first);
        Assert.True(second);
        Assert.False(third);
    }
}