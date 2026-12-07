namespace TiktokStreakSaver.Services;

/// <summary>Persists and applies the user's light / dark / system appearance choice.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class ThemeService
{
    public const string Auto = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    private const string PrefKey = "app_theme";

    public static string Current
    {
        get
        {
            try
            {
                var value = Preferences.Default.Get(PrefKey, Auto);
                return value == Light || value == Dark ? value : Auto;
            }
            catch
            {
                return Auto;
            }
        }
    }

    public static void Set(string theme)
    {
        try { Preferences.Default.Set(PrefKey, theme); } catch { }
        Apply(Application.Current);
    }

    public static void Apply(Application? app)
    {
        if (app == null)
            return;

        app.UserAppTheme = Current switch
        {
            Light => AppTheme.Light,
            Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }
}
