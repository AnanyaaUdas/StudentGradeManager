namespace GradeManager.Services;

public class PreferencesService
{
    private const string ThemeKey = "app_theme";
    private const string RowsPerPageKey = "rows_per_page";
    private const string LockAfterMinutesKey = "lock_after_minutes";

    public event Action? OnPreferencesChanged;

    public string Theme
    {
        get => Preferences.Default.Get(ThemeKey, "light");
        set
        {
            Preferences.Default.Set(ThemeKey, value);
            OnPreferencesChanged?.Invoke();
        }
    }

    public int RowsPerPage
    {
        get => Preferences.Default.Get(RowsPerPageKey, 10);
        set
        {
            Preferences.Default.Set(RowsPerPageKey, value);
            OnPreferencesChanged?.Invoke();
        }
    }

    public int LockAfterMinutes
    {
        get => Preferences.Default.Get(LockAfterMinutesKey, 5);
        set
        {
            Preferences.Default.Set(LockAfterMinutesKey, value);
            OnPreferencesChanged?.Invoke();
        }
    }
}