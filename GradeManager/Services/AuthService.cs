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

    private async Task<User?> FindUserAsync(string username)
    {
        var db = await _database.GetConnectionAsync();
        var users = await db.Table<User>().ToListAsync();
        return users.FirstOrDefault(u =>
            u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public async Task<(bool Success, string Error)> LoginAsync(string username, string passwordOrPin)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(passwordOrPin))
                return (false, "Enter both username and password or PIN.");

            var user = await FindUserAsync(username);

            if (user is null || !BCrypt.Net.BCrypt.Verify(passwordOrPin, user.PasswordHash))
                return (false, "Wrong password or PIN. Try again.");

            CurrentUser = user;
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
        string currentPassword, string newPassword, string confirmPassword)
    {
        if (CurrentUser is null)
            return (false, "You must be logged in.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            return (false, "New password or PIN must be at least 4 characters.");

        if (newPassword != confirmPassword)
            return (false, "New passwords do not match.");

        if (!BCrypt.Net.BCrypt.Verify(currentPassword, CurrentUser.PasswordHash))
            return (false, "Current password or PIN is incorrect.");

        var db = await _database.GetConnectionAsync();
        CurrentUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await db.UpdateAsync(CurrentUser);

        return (true, "Password or PIN updated successfully.");
    }

    public async Task<string?> GetSecurityQuestionAsync(string username)
    {
        var user = await FindUserAsync(username);
        return user?.SecurityQuestion;
    }

    public async Task<(bool Success, string Error)> ResetPasswordAsync(
        string username, string securityAnswer, string newPassword, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            return (false, "New password or PIN must be at least 4 characters.");

        if (newPassword != confirmPassword)
            return (false, "Passwords do not match.");

        var user = await FindUserAsync(username);

        if (user is null || !BCrypt.Net.BCrypt.Verify(securityAnswer.Trim().ToLower(), user.SecurityAnswerHash))
            return (false, "That answer does not match. Try again.");

        var db = await _database.GetConnectionAsync();
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await db.UpdateAsync(user);

        CurrentUser = user;
        OnAuthStateChanged?.Invoke();
        return (true, string.Empty);
    }
}