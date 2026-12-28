using SQLite;

namespace GradeManager.Models;

public class User
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string FullName { get; set; } = string.Empty;

    [NotNull]
    public string Email { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    [Unique, NotNull]
    public string Username { get; set; } = string.Empty;

    [NotNull]
    public string PasswordHash { get; set; } = string.Empty;

    [NotNull]
    public string SecurityQuestion { get; set; } = string.Empty;

    [NotNull]
    public string SecurityAnswerHash { get; set; } = string.Empty;
}