using SQLite;

namespace GradeManager.Models;

public class Student
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, NotNull]
    public string StudentId { get; set; } = string.Empty; // e.g., S1001

    [NotNull]
    public string FullName { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; } = new(2004, 1, 1);

    [NotNull]
    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public DateTime EnrolledOn { get; set; } = DateTime.Today;

    [NotNull]
    public string Programme { get; set; } = "BSc Computing";

    [NotNull]
    public string ClassName { get; set; } = "L6C1";

    public string Address { get; set; } = string.Empty;

    public string? ProfileImagePath { get; set; }

    public bool IsActive { get; set; } = true;
}