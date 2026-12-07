using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Views;

/// <summary>
/// Base page that translates its XAML text on first appearance and routes alert
/// dialogs through <see cref="Loc"/>, so call sites can keep plain English strings.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class LocalizedPage : ContentPage
{
    private bool _localized;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        EnsureLocalized();
    }

    protected void EnsureLocalized()
    {
        if (_localized)
            return;

        _localized = true;
        Loc.Localize(this);
    }

    public new Task DisplayAlert(string title, string message, string cancel)
        => base.DisplayAlert(Loc.T(title), Loc.T(message), Loc.T(cancel));

    public new Task<bool> DisplayAlert(string title, string message, string accept, string cancel)
        => base.DisplayAlert(Loc.T(title), Loc.T(message), Loc.T(accept), Loc.T(cancel));

    public new Task<string> DisplayPromptAsync(
        string title,
        string message,
        string accept = "OK",
        string cancel = "Cancel",
        string? placeholder = null,
        int maxLength = -1,
        Keyboard? keyboard = null,
        string initialValue = "")
        => base.DisplayPromptAsync(
            Loc.T(title),
            Loc.T(message),
            Loc.T(accept),
            Loc.T(cancel),
            placeholder == null ? null : Loc.T(placeholder),
            maxLength,
            keyboard,
            initialValue);
}
