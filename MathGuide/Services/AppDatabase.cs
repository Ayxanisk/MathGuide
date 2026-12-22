using SQLite;

namespace MathGuide.Services;

/// <summary>The one SQLite file of the app: accounts and progress.</summary>
public static class AppDatabase
{
    private static readonly Lazy<SQLiteAsyncConnection> Lazy =
        new(() => new SQLiteAsyncConnection(Path.Combine(FileSystem.AppDataDirectory, "mathguide.db3")));

    public static SQLiteAsyncConnection Connection => Lazy.Value;
}
