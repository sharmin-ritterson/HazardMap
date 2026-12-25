using Microsoft.Data.Sqlite;

namespace HazardMap;

// Creates the SQLite database file and the LandslideSample table.
// All rows are FAKE sample data for testing. They are NOT a real landslide risk.
public static class LandslideDatabase
{
    // The database file. It sits in the project folder, NOT in wwwroot.
    public static readonly string ConnectionString =
        "Data Source=" + (Environment.GetEnvironmentVariable("HAZARDMAP_DB") ?? "hazardmap.db");

    public static void CreateIfMissing()
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        // 1. Create the table, only if it is not there yet.
        using (var create = connection.CreateCommand())
        {
            create.CommandText = """
                CREATE TABLE IF NOT EXISTS LandslideSample (
                    Id        INTEGER PRIMARY KEY,
                    Place     TEXT    NOT NULL,
                    Latitude  REAL    NOT NULL,
                    Longitude REAL    NOT NULL,
                    Risk      TEXT    NOT NULL
                )
                """;
            create.ExecuteNonQuery();
        }

        // 2. Count the rows. If the table already has rows, stop here.
        using (var count = connection.CreateCommand())
        {
            count.CommandText = "SELECT COUNT(*) FROM LandslideSample";
            long rows = (long)count.ExecuteScalar()!;
            if (rows > 0)
            {
                return;
            }
        }

        // 3. Add the FAKE sample rows (first run only).
        using var insert = connection.CreateCommand();
        insert.CommandText = """
            INSERT INTO LandslideSample (Place, Latitude, Longitude, Risk) VALUES
            ('SAMPLE - near Oso, Snohomish County', 48.282, -121.848, 'High'),
            ('SAMPLE - Salmon Beach, Tacoma',       47.297, -122.533, 'High'),
            ('SAMPLE - Magnolia bluff, Seattle',    47.646, -122.411, 'Medium'),
            ('SAMPLE - downtown Spokane',           47.659, -117.426, 'Low')
            """;
        insert.ExecuteNonQuery();
    }

    // Counts the rows in the table. (For testing.)
    public static long CountRows()
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var count = connection.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM LandslideSample";
        return (long)count.ExecuteScalar()!;
    }

}