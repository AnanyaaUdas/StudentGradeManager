using GradeManager.Data;
using GradeManager.Models;

namespace GradeManager.Services;

public class AuthService
{
    private readonly AppDatabase _database;

    public AuthService(AppDatabase database) => _database = database;

    public User? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;

    public event Action? OnAuthStateChanged;

    public async Task<User?> GetRegisteredTeacherAsync()
    {
        var db = await _database.GetConnectionAsync();
        return await db.Table<User>().FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string Error)> RegisterTeacherAsync(
        string fullName, string email, string department, string username,
        string pin, string confirmPin, string securityQuestion, string securityAnswer)
    {
        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(securityQuestion) ||
            string.IsNullOrWhiteSpace(securityAnswer))
        {
            return (false, "Please fill in all required fields.");
        }

        if (pin.Length < 4 || pin.Length > 6 || !pin.All(char.IsDigit))
            return (false, "PIN must be 4 to 6 digits.");

        if (pin != confirmPin)
            return (false, "PINs do not match.");

        var db = await _database.GetConnectionAsync();
        if (await db.Table<User>().CountAsync() > 0)
            return (false, "A teacher account is already registered.");

        var teacher = new User
        {
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Department = department.Trim(),
            Username = username.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(pin),
            SecurityQuestion = securityQuestion.Trim(),
            SecurityAnswerHash = BCrypt.Net.BCrypt.HashPassword(securityAnswer.Trim().ToLower())
        };

        await db.InsertAsync(teacher);
        CurrentUser = teacher;
        OnAuthStateChanged?.Invoke();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> LoginWithPinAsync(string pin)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(pin))
                return (false, "Enter your PIN.");

            var teacher = await GetRegisteredTeacherAsync();
            if (teacher is null)
                return (false, "No teacher account found. Please complete setup.");

            if (!BCrypt.Net.BCrypt.Verify(pin, teacher.PasswordHash))
                return (false, "Wrong PIN. Try again.");

            CurrentUser = teacher;
            OnAuthStateChanged?.Invoke();
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, $"Login error: {ex.Message}");
        }
    }

    public void LockApp()
    {
        CurrentUser = null;
        OnAuthStateChanged?.Invoke();
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(
        string currentPin, string newPin, string confirmPin)
    {
        if (CurrentUser is null)
            return (false, "You must be logged in.");

        if (newPin.Length < 4 || newPin.Length > 6 || !newPin.All(char.IsDigit))
            return (false, "New PIN must be 4 to 6 digits.");

        if (newPin != confirmPin)
            return (false, "New PINs do not match.");

        if (!BCrypt.Net.BCrypt.Verify(currentPin, CurrentUser.PasswordHash))
            return (false, "Current PIN is incorrect.");

        var db = await _database.GetConnectionAsync();
        CurrentUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPin);
        await db.UpdateAsync(CurrentUser);

        return (true, "PIN updated successfully.");
    }

    public async Task<(bool Success, string Error)> ResetPinAsync(
        string securityAnswer, string newPin, string confirmPin)
    {
        if (newPin.Length < 4 || newPin.Length > 6 || !newPin.All(char.IsDigit))
            return (false, "New PIN must be 4 to 6 digits.");

        if (newPin != confirmPin)
            return (false, "PINs do not match.");

        var teacher = await GetRegisteredTeacherAsync();
        if (teacher is null || !BCrypt.Net.BCrypt.Verify(securityAnswer.Trim().ToLower(), teacher.SecurityAnswerHash))
            return (false, "That answer does not match. Try again.");

        var db = await _database.GetConnectionAsync();
        teacher.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPin);
        await db.UpdateAsync(teacher);

        CurrentUser = teacher;
        OnAuthStateChanged?.Invoke();
        return (true, string.Empty);
    }
}