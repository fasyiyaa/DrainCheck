using DrainCheck.Models;
using SQLite;

namespace DrainCheck.Data;

public class AppDatabase
{
    private readonly SQLiteAsyncConnection database;

    public AppDatabase()
    {
        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "draincheck.db3");
        database = new SQLiteAsyncConnection(dbPath);

        database.CreateTableAsync<UserAccount>().Wait();
        database.CreateTableAsync<SensorLog>().Wait();
    }

    public Task<int> SaveUserAsync(UserAccount user)
    {
        return database.InsertAsync(user);
    }

    public Task<UserAccount?> GetUserByUsernameAsync(string username)
    {
        return database.Table<UserAccount>()
            .Where(u => u.Username == username)
            .FirstOrDefaultAsync();
    }

    public Task<UserAccount?> LoginAsync(string username, string password, string role)
    {
        return database.Table<UserAccount>()
            .Where(u => u.Username == username && u.Password == password && u.Role == role)
            .FirstOrDefaultAsync();
    }

    public Task<List<UserAccount>> GetAllUsersAsync()
    {
        return database.Table<UserAccount>().ToListAsync();
    }

    public Task<int> SaveSensorLogAsync(SensorLog log)
    {
        return database.InsertAsync(log);
    }

    public Task<List<SensorLog>> GetRecentSensorLogsAsync(int limit = 30)
    {
        return database.Table<SensorLog>()
            .OrderByDescending(log => log.Timestamp)
            .Take(limit)
            .ToListAsync();
    }
}