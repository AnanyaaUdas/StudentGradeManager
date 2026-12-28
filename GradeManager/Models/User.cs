using SQLite;

namespace GradeManager.Models;

public class User
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, NotNull]
    public string Username { get; set; } = string.Empty;

    [NotNull]
    public string PasswordHash { get; set; } = string.Empty;

    [NotNull]
    public string SecurityQuestion { get; set; } = string.Empty;

    [NotNull]
    public string SecurityAnswerHash { get; set; } = string.Empty;
}