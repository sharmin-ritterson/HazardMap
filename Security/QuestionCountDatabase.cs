namespace HazardMap.Security;

// The address of the SQLite database file (it counts the daily questions)
public static class QuestionCountDatabase
{
    // The database file. It sits in the project folder, NOT in wwwroot.
    public static readonly string ConnectionString =
        "Data Source=" + (Environment.GetEnvironmentVariable("HAZARDMAP_DB") ?? "hazardmap.db");
}