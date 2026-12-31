using HazardMap.Services;

namespace HazardMap.Tests;

public class ClaudeToolsTests
{
    [Fact]
    public void FinishAnswer_AnyAnswer_AddsSafetyNoteAndRemovesStars()
    {
        // Arrange: an invented answer from Claude
        string answer = "There are **88** landslides within 20 miles.";

        // Act
        string result = FinishedText(answer);

        // Assert
        Assert.Contains("There are 88 landslides", result);
        Assert.Contains("small earthquakes do not tell you the long-term risk", result);
        Assert.DoesNotContain("**", result);
    }

    private static string FinishedText(string answer)
    {
        return ClaudeTools.FinishAnswer(answer, false);
    }
}