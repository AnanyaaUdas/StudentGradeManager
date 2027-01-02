using GradeManager.Data;
using GradeManager.Models;
#if MACCATALYST
using Foundation;
using UIKit;
using UniformTypeIdentifiers;
#endif

namespace GradeManager.Services;

public class StudentService
{
    private readonly AppDatabase _database;
    private readonly string _avatarDir;
#if MACCATALYST
    private static PickerDelegate? _activeDelegate;
#endif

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
#if MACCATALYST
            var (bytes, fileName) = await PickImageMacAsync();
#else
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select a student profile picture",
                FileTypes = FilePickerFileType.Images
            });
            byte[]? bytes = null;
            string? fileName = result?.FileName;
            if (result is not null)
            {
                await using var sourceStream = await result.OpenReadAsync();
                using var ms = new MemoryStream();
                await sourceStream.CopyToAsync(ms);
                bytes = ms.ToArray();
            }
#endif

            if (bytes is null || bytes.Length == 0)
                return (null, string.Empty);

            var ext = Path.GetExtension(fileName ?? "").ToLowerInvariant();
            if (ext is not ".jpg" and not ".jpeg" and not ".png")
                return (null, "Only JPG or PNG images are supported.");

            if (bytes.Length > 2 * 1024 * 1024)
                return (null, "Image must be 2 MB or smaller.");

            Directory.CreateDirectory(_avatarDir);
            var destPath = Path.Combine(_avatarDir, $"{Guid.NewGuid()}{ext}");
            await File.WriteAllBytesAsync(destPath, bytes);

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

#if MACCATALYST
    private static Task<(byte[]? Bytes, string? FileName)> PickImageMacAsync()
    {
        var tcs = new TaskCompletionSource<(byte[]?, string?)>();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            var picker = new UIDocumentPickerViewController(
                new[] { UTTypes.Png, UTTypes.Jpeg },
                asCopy: true)
            {
                AllowsMultipleSelection = false
            };

            _activeDelegate = new PickerDelegate(
                onPicked: urls =>
                {
                    _activeDelegate = null;
                    if (urls.Length > 0 && !string.IsNullOrEmpty(urls[0].Path) && File.Exists(urls[0].Path))
                    {
                        var bytes = File.ReadAllBytes(urls[0].Path);
                        tcs.TrySetResult((bytes, Path.GetFileName(urls[0].Path)));
                    }
                    else
                    {
                        tcs.TrySetResult((null, null));
                    }
                },
                onCancelled: () =>
                {
                    _activeDelegate = null;
                    tcs.TrySetResult((null, null));
                });

            picker.Delegate = _activeDelegate;

            var vc = Platform.GetCurrentUIViewController();
            if (vc is null)
            {
                _activeDelegate = null;
                tcs.TrySetResult((null, null));
                return;
            }

            vc.PresentViewController(picker, true, null);
        });

        return tcs.Task;
    }

    private sealed class PickerDelegate : UIDocumentPickerDelegate
    {
        private readonly Action<NSUrl[]> _onPicked;
        private readonly Action _onCancelled;

        public PickerDelegate(Action<NSUrl[]> onPicked, Action onCancelled)
        {
            _onPicked = onPicked;
            _onCancelled = onCancelled;
        }

        public override void DidPickDocument(UIDocumentPickerViewController controller, NSUrl[] urls)
            => _onPicked(urls);

        public override void WasCancelled(UIDocumentPickerViewController controller)
            => _onCancelled();
    }
#endif
}