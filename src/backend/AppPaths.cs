namespace NewTrending;

/// <summary>
/// Static paths relative to the executable (mirrors the reference project conventions).
/// </summary>
public static class AppPaths
{
    static AppPaths()
    {
        Directory.CreateDirectory(DatabaseDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }

    /// <summary>
    /// Application root directory (where the exe runs from).
    /// </summary>
    public static readonly string RootDirectory = AppContext.BaseDirectory;

    /// <summary>
    /// Data directory.
    /// </summary>
    public static readonly string DataDirectory = Path.Combine(RootDirectory, "data");

    /// <summary>
    /// Database directory.
    /// </summary>
    public static readonly string DatabaseDirectory = Path.Combine(DataDirectory, "db");

    /// <summary>
    /// Logs directory.
    /// </summary>
    public static readonly string LogsDirectory = Path.Combine(DataDirectory, "logs");

    /// <summary>
    /// SQLite database file path.
    /// </summary>
    public static readonly string DatabasePath = Path.Combine(DatabaseDirectory, "database.db");

    /// <summary>
    /// Serilog rolling file path.
    /// </summary>
    public static readonly string LogsPath = Path.Combine(LogsDirectory, "logs-.txt");
}
