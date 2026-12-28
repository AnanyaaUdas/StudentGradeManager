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

        return _db;
    }
}