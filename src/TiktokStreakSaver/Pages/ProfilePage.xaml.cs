using TiktokStreakSaver.Views;
using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class ProfilePage : LocalizedPage
{
    private readonly SessionService _sessionService;
    private readonly SettingsService _settingsService;
    private bool _suppressIntervalChanged = false;
    private bool _suppressRandomizeToggle = false;
    private bool _suppressChatPriorityChanged = false;
#if ANDROID
    private readonly UpdateService _updateService;
    private bool _isCheckingUpdates = false;
#endif

    public ProfilePage()
    {
        InitializeComponent();
        _sessionService = new SessionService();
        _settingsService = new SettingsService();
#if ANDROID
        _updateService = new UpdateService();
#endif
        BuildSegment(LanguageSegment,
            new[] { (Loc.English, "English"), (Loc.Indonesian, "Bahasa Indonesia") },
            Loc.Language, OnLanguageSelected);
        BuildSegment(ThemeSegment,
            new[] { (ThemeService.Auto, Loc.T("System")), (ThemeService.Light, Loc.T("Light")), (ThemeService.Dark, Loc.T("Dark")) },
            ThemeService.Current, OnThemeSelected);
    }

    private void BuildSegment(Grid grid, (string Key, string Label)[] items, string selected, Action<string> onSelect)
    {
        grid.Children.Clear();
        for (int i = 0; i < items.Length; i++)
        {
            var (key, text) = items[i];
            bool isSelected = key == selected;

            var label = new Label
            {
                Text = text,
                FontFamily = "InterSemiBold",
                FontSize = 13,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            if (isSelected)
                label.TextColor = Colors.White;
            else
                label.SetAppThemeColor(Label.TextColorProperty, GetThemeColor("Gray600"), GetThemeColor("Gray400"));

            var segment = new Border
            {
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                BackgroundColor = isSelected ? GetThemeColor("Primary", "#FE2C55") : Colors.Transparent,
                Margin = new Thickness(3),
                Content = label
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (s, e) => onSelect(key);
            segment.GestureRecognizers.Add(tap);

            Grid.SetColumn(segment, i);
            grid.Children.Add(segment);
        }
    }

    private async void OnLanguageSelected(string code)
    {
        if (Loc.Language == code)
            return;

        Loc.SetLanguage(code);

        var window = Application.Current?.Windows.FirstOrDefault();
        if (window == null)
            return;

        var shell = new AppShell();
        window.Page = shell;
        await shell.GoToAsync("//ProfilePage");
    }

    private void OnThemeSelected(string theme)
    {
        if (ThemeService.Current == theme)
            return;

        ThemeService.Set(theme);
        BuildSegment(ThemeSegment,
            new[] { (ThemeService.Auto, Loc.T("System")), (ThemeService.Light, Loc.T("Light")), (ThemeService.Dark, Loc.T("Dark")) },
            ThemeService.Current, OnThemeSelected);
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
            await UpdateLoginButtonStateAsync());
    }

    private Color GetThemeColor(string key, string fallbackHex = "#92979E")
    {
        if (Application.Current != null && Application.Current.Resources.TryGetValue(key, out var resource) && resource is Color color)
            return color;
        return Color.FromArgb(fallbackHex);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SessionState.Changed -= OnSessionStateChanged;
        SessionState.Changed += OnSessionStateChanged;

        this.Opacity = 0;
        this.TranslationY = 12;
        await Task.WhenAll(
            this.FadeTo(1, 280, Easing.SinInOut),
            this.TranslateTo(0, 0, 280, Easing.SinInOut));

        LoadProfilePhoto();

        DisplayNameEntry.Text = _sessionService.GetDisplayName();

        ScheduleSwitch.IsToggled = _settingsService.IsScheduled();
        SkipUnreachableSwitch.IsToggled = _settingsService.GetSkipUnreachableUsers();
        _suppressRandomizeToggle = true;
        try
        {
            RandomizeMessagesSwitch.IsToggled = _settingsService.GetRandomizeNormalMessages();
        }
        finally
        {
            _suppressRandomizeToggle = false;
        }
        SendOnBatteryLowSwitch.IsToggled = _settingsService.GetSendOnBatteryLow();

        _suppressChatPriorityChanged = true;
        ChatPriorityPicker.SelectedIndex = _settingsService.GetChatPriority() switch
        {
            SettingsService.ChatPriorityFriendsFirst => 1,
            SettingsService.ChatPriorityGroupsFirst => 2,
            _ => 0
        };
        _suppressChatPriorityChanged = false;

        FixedTimeSwitch.IsToggled = _settingsService.GetUseFixedTime();
        ScheduleTimePicker.Time = new TimeSpan(
            _settingsService.GetFixedTimeHour(),
            _settingsService.GetFixedTimeMinute(), 0);
        ScheduleOptionsPanel.IsVisible = ScheduleSwitch.IsToggled;
        TimePickerRow.IsVisible = FixedTimeSwitch.IsToggled;
        IntervalPanel.IsVisible = !FixedTimeSwitch.IsToggled;

        _suppressIntervalChanged = true;
        try
        {
            var hours = _settingsService.GetIntervalHours();
            IntervalHoursStepper.Value = hours;
            UpdateIntervalLabels();
        }
        finally
        {
            _suppressIntervalChanged = false;
        }

        VersionLabel.Text = $"v{AppInfo.Current.VersionString}";

#if IOS
        IosShortcutsSettingsPanel.IsVisible = true;
        AndroidSchedulingPanel.IsVisible = false;
        CheckUpdatesButton.IsVisible = false;
        AltStoreUpdatesLabel.IsVisible = true;
#else
        IosShortcutsSettingsPanel.IsVisible = false;
        AndroidSchedulingPanel.IsVisible = true;
#endif

        await UpdateLoginButtonStateAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        SessionState.Changed -= OnSessionStateChanged;
    }

    private void LoadProfilePhoto()
    {
        var photoPath = _sessionService.GetProfileImagePath();
        if (!string.IsNullOrEmpty(photoPath) && System.IO.File.Exists(photoPath))
        {
            ProfilePhoto.Source = ImageSource.FromFile(photoPath);
            ProfilePhoto.IsVisible = true;
            ProfileEmoji.IsVisible = false;
            ProfilePhoto.Clip = new EllipseGeometry
            {
                Center = new Point(28, 28),
                RadiusX = 28,
                RadiusY = 28
            };
        }
        else
        {
            ProfilePhoto.IsVisible = false;
            ProfileEmoji.IsVisible = true;
        }
    }

    private async void OnProfilePhotoTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            {
                Title = Loc.T("Please pick a photo")
            });

            if (result != null)
            {
                var newFile = System.IO.Path.Combine(FileSystem.AppDataDirectory, result.FileName);
                var oldPath = _sessionService.GetProfileImagePath();
                if (!string.IsNullOrEmpty(oldPath) && oldPath != newFile && System.IO.File.Exists(oldPath))
                {
                    try { System.IO.File.Delete(oldPath); } catch { }
                }

                using (var stream = await result.OpenReadAsync())
                using (var newStream = System.IO.File.Create(newFile))
                    await stream.CopyToAsync(newStream);

                _sessionService.SetProfileImagePath(newFile);
                LoadProfilePhoto();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Photo", Loc.F("Could not pick photo: {0}", ex.Message), "OK");
        }
    }

    private void OnDisplayNameChanged(object? sender, EventArgs e)
    {
        _sessionService.SetDisplayName(DisplayNameEntry.Text ?? "User");
    }

    private async Task UpdateLoginButtonStateAsync()
    {
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        await ApplyLoginButtonStateAsync(runReady);
    }

    private async Task ApplyLoginButtonStateAsync(bool isSessionValid)
    {
        await LoginButton.FadeTo(0.5, 100);

        if (isSessionValid)
        {
            LoginButton.Text = Loc.T("Session OK");
            LoginButton.BackgroundColor = GetThemeColor("Success", "#22946E");
            LoginButton.IsEnabled = false;
            SessionDot.BackgroundColor = GetThemeColor("Success", "#22946E");
            SessionStatusLabel.Text = Loc.T("Session active");
            var lastCheck = _sessionService.GetLastCheckTime();
            SessionLastCheckLabel.Text = lastCheck.HasValue ? Loc.F("Verified {0}", Loc.D(lastCheck.Value, "MMM dd, HH:mm")) : "";
        }
        else
        {
            LoginButton.Text = Loc.T("Login to TikTok");
            LoginButton.BackgroundColor = GetThemeColor("Primary", "#FE2C55");
            LoginButton.IsEnabled = true;
            SessionDot.BackgroundColor = GetThemeColor("Error", "#9C2121");
            SessionStatusLabel.Text = Loc.T("Not logged in");
            SessionLastCheckLabel.Text = Loc.T("Tap below to login");
        }

        await LoginButton.FadeTo(1.0, 200);
    }

    private async void UpdateLoginButtonState(bool isSessionValid)
    {
        await ApplyLoginButtonStateAsync(isSessionValid);
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new LoginPage());
        await UpdateLoginButtonStateAsync();
    }

    private async void OnShortcutTutorialClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new IosShortcutTutorialPage());
    }

    private async void OnIosLimitationsClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new IosLimitationsPage());
    }

    private void OnScheduleToggled(object? sender, ToggledEventArgs e)
    {
        ScheduleOptionsPanel.IsVisible = e.Value;
        _settingsService.SetScheduled(e.Value);
#if ANDROID
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        if (e.Value)
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        else
            TiktokStreakSaver.Platforms.Android.StreakScheduler.CancelSchedule(context);
#endif
    }

    private void OnFixedTimeToggled(object? sender, ToggledEventArgs e)
    {
        _settingsService.SetUseFixedTime(e.Value);
        TimePickerRow.IsVisible = e.Value;
        IntervalPanel.IsVisible = !e.Value;
#if ANDROID
        if (_settingsService.IsScheduled())
        {
            var context = Platform.CurrentActivity ?? Android.App.Application.Context;
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        }
#endif
    }

    private void OnTimePickerChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TimePicker.Time)) return;
        var time = ScheduleTimePicker.Time;
        _settingsService.SetFixedTimeHour(time.Hours);
        _settingsService.SetFixedTimeMinute(time.Minutes);
#if ANDROID
        if (_settingsService.IsScheduled() && _settingsService.GetUseFixedTime())
        {
            var context = Platform.CurrentActivity ?? Android.App.Application.Context;
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        }
#endif
    }

    private void OnIntervalHoursChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_suppressIntervalChanged) return;
        var hours = (int)Math.Round(e.NewValue);
        _settingsService.SetIntervalHours(hours);
        UpdateIntervalLabels();
#if ANDROID
        if (_settingsService.IsScheduled())
        {
            var ctx = Platform.CurrentActivity ?? Android.App.Application.Context;
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(ctx);
        }
#endif
    }

    private void UpdateIntervalLabels()
    {
        var hours = _settingsService.GetIntervalHours();
        IntervalHoursValueLabel.Text = hours.ToString();
        IntervalSummaryLabel.Text = hours == 1
            ? Loc.T("Every hour between automatic runs.")
            : Loc.F("Every {0} hours between automatic runs.", hours);
    }

    private void OnSkipUnreachableToggled(object? sender, ToggledEventArgs e)
    {
        _settingsService.SetSkipUnreachableUsers(e.Value);
    }

    private void OnRandomizeMessagesToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressRandomizeToggle)
            return;

        _settingsService.SetRandomizeNormalMessages(e.Value);
        SessionState.NotifyChanged();
    }

    private void OnChatPriorityChanged(object? sender, EventArgs e)
    {
        if (_suppressChatPriorityChanged)
            return;

        var value = ChatPriorityPicker.SelectedIndex switch
        {
            1 => SettingsService.ChatPriorityFriendsFirst,
            2 => SettingsService.ChatPriorityGroupsFirst,
            _ => SettingsService.ChatPriorityMixed
        };
        _settingsService.SetChatPriority(value);
    }

    private void OnSendOnBatteryLowToggled(object? sender, ToggledEventArgs e)
    {
        _settingsService.SetSendOnBatteryLow(e.Value);
    }

    private async void OnAboutClicked(object? sender, EventArgs e)
    {
        string currentVersion = AppInfo.Current.VersionString;
        await Navigation.PushModalAsync(new AboutPopupPage(
            "About Streak Saver", currentVersion, string.Empty, false));
    }

#if ANDROID
    private async void OnCheckUpdatesClicked(object? sender, EventArgs e)
    {
        if (_isCheckingUpdates) return;
        _isCheckingUpdates = true;
        var originalText = CheckUpdatesButton.Text;
        try
        {
            CheckUpdatesButton.IsEnabled = false;
            CheckUpdatesButton.Text = Loc.T("Checking…");

            var info = await _updateService.CheckForUpdatesAsync();
            if (info == null)
            {
                await DisplayAlert("Update Check", "Could not reach the update server. Please try again later.", "OK");
                return;
            }

            string currentVersion = AppInfo.Current.VersionString;
            string remoteVersion = info.LatestVersion.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? info.LatestVersion.Substring(1)
                : info.LatestVersion;

            if (info.HasUpdate)
            {
                await Navigation.PushModalAsync(new AboutPopupPage(
                    "Update Available!", remoteVersion, info.Changelog, true, info.ApkDownloadUrl));
            }
            else
            {
                await DisplayAlert("Up to Date", Loc.F("You are already on the latest version (v{0}).", currentVersion), "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Update Check", Loc.F("Update check failed: {0}", ex.Message), "OK");
        }
        finally
        {
            CheckUpdatesButton.Text = originalText;
            CheckUpdatesButton.IsEnabled = true;
            _isCheckingUpdates = false;
        }
    }
#else
    private void OnCheckUpdatesClicked(object? sender, EventArgs e) { }
#endif

    private async void OnPrivacyPolicyClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new PrivacyPage());
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Logout", "This will clear your TikTok session. You'll need to login again before running automations.", "Logout", "Cancel");
        if (confirm)
        {
            _sessionService.ClearSession();
            UpdateLoginButtonState(false);
        }
    }
}
