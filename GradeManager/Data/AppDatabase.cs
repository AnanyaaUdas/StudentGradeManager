using SQLite;
using GradeManager.Models;

namespace GradeManager.Data;

public class AppDatabase
{
    private SQLiteAsyncConnection? _db;

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_db is not null)
            return _db;

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "grades.db3");
        _db = new SQLiteAsyncConnection(dbPath);

        await _db.CreateTableAsync<User>();
        await _db.CreateTableAsync<Student>();

        await SeedDefaultUserAsync(_db);
        return _db;
    }

    private static async Task SeedDefaultUserAsync(SQLiteAsyncConnection db)
    {
        var count = await db.Table<User>().CountAsync();
        if (count > 0) return;

        var defaultUser = new User
        {
            Username = "teacher",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("1234"),
            SecurityQuestion = "What was your first school?",
            SecurityAnswerHash = BCrypt.Net.BCrypt.HashPassword("sample school")
        };

        await db.InsertAsync(defaultUser);
    }
}