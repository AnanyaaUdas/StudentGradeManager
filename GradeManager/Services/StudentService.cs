using GradeManager.Data;
using GradeManager.Models;

namespace GradeManager.Services;

public class StudentService
{
    private readonly AppDatabase _database;
    private readonly string _avatarDir;

    public StudentService(AppDatabase database)
    {
        _database = database;
        _avatarDir = Path.Combine(FileSystem.AppDataDirectory, "avatars");
        Directory.CreateDirectory(_avatarDir);
    }

    public async Task<List<Student>> GetAllAsync()
    {
        var db = await _database.GetConnectionAsync();
        return await db.Table<Student>().OrderBy(s => s.StudentId).ToListAsync();
    }

    public async Task<Student?> GetByIdAsync(int id)
    {
        var db = await _database.GetConnectionAsync();
        return await db.FindAsync<Student>(id);
    }

    public async Task<(bool Success, string Error)> SaveAsync(Student student)
    {
        if (string.IsNullOrWhiteSpace(student.StudentId) ||
            string.IsNullOrWhiteSpace(student.FullName) ||
            string.IsNullOrWhiteSpace(student.Email))
        {
            return (false, "Please fill in all required fields (*).");
        }

        var db = await _database.GetConnectionAsync();
        var normalizedId = student.StudentId.Trim().ToUpper();
        student.StudentId = normalizedId;

        var duplicate = await db.Table<Student>()
            .FirstOrDefaultAsync(s => s.StudentId == normalizedId && s.Id != student.Id);

        if (duplicate is not null)
            return (false, "This student ID is already in use.");

        if (student.Id == 0)
            await db.InsertAsync(student);
        else
            await db.UpdateAsync(student);

        return (true, string.Empty);
    }

    public async Task ToggleActiveAsync(Student student)
    {
        var db = await _database.GetConnectionAsync();
        student.IsActive = !student.IsActive;
        await db.UpdateAsync(student);
    }

    public async Task DeleteAsync(Student student)
    {
        var db = await _database.GetConnectionAsync();
        await db.DeleteAsync(student);

        if (!string.IsNullOrEmpty(student.ProfileImagePath) && File.Exists(student.ProfileImagePath))
            File.Delete(student.ProfileImagePath);
    }

    public async Task<(string? FilePath, string Error)> PickAndSaveAvatarAsync()
    {
        try
        {
            var result = await MainThread.InvokeOnMainThreadAsync(() =>
                FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Select a student profile picture",
                    FileTypes = FilePickerFileType.Images
                }));

            if (result is null)
                return (null, string.Empty);

            var ext = Path.GetExtension(result.FileName).ToLowerInvariant();
            if (ext is not ".jpg" and not ".jpeg" and not ".png")
                return (null, "Only JPG or PNG images are supported.");

            await using var sourceStream = await result.OpenReadAsync();
            using var ms = new MemoryStream();
            await sourceStream.CopyToAsync(ms);

            if (ms.Length > 2 * 1024 * 1024)
                return (null, "Image must be 2 MB or smaller.");

            var destPath = Path.Combine(_avatarDir, $"{Guid.NewGuid()}{ext}");
            await File.WriteAllBytesAsync(destPath, ms.ToArray());

            return (destPath, string.Empty);
        }
        catch (Exception ex)
        {
            return (null, $"Upload failed: {ex.Message}");
        }
    }

    public string? GetImageDataUri(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return null;

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        var mime = ext == ".png" ? "image/png" : "image/jpeg";
        var bytes = File.ReadAllBytes(filePath);
        return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
    }
}