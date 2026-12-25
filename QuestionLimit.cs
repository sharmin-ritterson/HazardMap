using Microsoft.Data.Sqlite;

namespace HazardMap;

// Counts the questions for each key, so nobody can spend too much money
public static class QuestionLimit
{
    private const int MaxPerDay = 20;

    public static void CreateIfMissing()
    {
        using var connection = new SqliteConnection(LandslideDatabase.ConnectionString);
        connection.Open();

        using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE IF NOT EXISTS QuestionCount (
                KeyHash TEXT    NOT NULL,
                Day     TEXT    NOT NULL,
                Asked   INTEGER NOT NULL,
                PRIMARY KEY (KeyHash, Day)
            )
            """;
        create.ExecuteNonQuery();
    }

    // Counts one question. Returns false when the key is over its limit for today.
    public static bool TryUse(string keyHash)
    {
        DateTimeOffset pacificTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "America/Los_Angeles");
        string today = pacificTime.ToString("yyyy-MM-dd");

        using var connection = new SqliteConnection(LandslideDatabase.ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO QuestionCount (KeyHash, Day, Asked) VALUES (@KeyHash, @Day, 1)
            ON CONFLICT (KeyHash, Day) DO UPDATE SET Asked = Asked + 1
            RETURNING Asked
            """;
        command.Parameters.AddWithValue("@KeyHash", keyHash);
        command.Parameters.AddWithValue("@Day", today);

        long asked = (long)command.ExecuteScalar()!;
        return asked <= MaxPerDay;
    }
}
