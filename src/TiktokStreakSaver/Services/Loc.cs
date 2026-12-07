using System.Globalization;

namespace TiktokStreakSaver.Services;

/// <summary>
/// Lightweight localization. English source strings are the lookup keys; when the
/// active language is Indonesian the matching entry in <see cref="LocStrings.Id"/> is used.
/// Anything without a translation falls back to the original English text.
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class Loc
{
    public const string English = "en";
    public const string Indonesian = "id";

    private const string PrefKey = "app_language";
    private static string? _language;
    private static CultureInfo? _culture;

    public static event EventHandler? LanguageChanged;

    public static string Language
    {
        get
        {
            if (_language != null)
                return _language;

            string saved = string.Empty;
            try { saved = Preferences.Default.Get(PrefKey, string.Empty); } catch { }

            if (saved == English || saved == Indonesian)
                _language = saved;
            else
                _language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "id" ? Indonesian : English;

            return _language;
        }
    }

    public static bool IsIndonesian => Language == Indonesian;

    public static CultureInfo Culture
    {
        get
        {
            if (_culture != null)
                return _culture;

            try
            {
                _culture = IsIndonesian ? new CultureInfo("id-ID") : CultureInfo.CurrentCulture;
            }
            catch
            {
                _culture = CultureInfo.CurrentCulture;
            }
            return _culture;
        }
    }

    public static void SetLanguage(string language)
    {
        if (language != English && language != Indonesian)
            return;

        _language = language;
        _culture = null;
        try { Preferences.Default.Set(PrefKey, language); } catch { }
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Translate an English string. Unknown strings are returned unchanged.</summary>
    public static string T(string? english)
    {
        if (string.IsNullOrEmpty(english))
            return english ?? string.Empty;

        if (!IsIndonesian)
            return english;

        return LocStrings.Id.TryGetValue(english, out var translated) ? translated : english;
    }

    /// <summary>Translate a composite format string, then format it with the active culture.</summary>
    public static string F(string englishFormat, params object?[] args)
    {
        try
        {
            return string.Format(Culture, T(englishFormat), args);
        }
        catch (FormatException)
        {
            return englishFormat;
        }
    }

    /// <summary>Format a date/time using the active language's month and day names.</summary>
    public static string D(DateTime value, string format) => value.ToString(format, Culture);

    /// <summary>Walks a page's element tree and translates visible text in place.</summary>
    public static void Localize(Element? root)
    {
        if (root == null || !IsIndonesian)
            return;

        Walk(root);
    }

    private static void Walk(Element element)
    {
        switch (element)
        {
            case Label label:
                if (label.FormattedText != null)
                {
                    foreach (var span in label.FormattedText.Spans)
                    {
                        var translatedSpan = T(span.Text);
                        if (!ReferenceEquals(translatedSpan, span.Text) && translatedSpan != span.Text)
                            span.Text = translatedSpan;
                    }
                }
                else if (!string.IsNullOrEmpty(label.Text))
                {
                    var translated = T(label.Text);
                    if (translated != label.Text)
                        label.Text = translated;
                }
                break;

            case Button button:
                if (!string.IsNullOrEmpty(button.Text))
                {
                    var translated = T(button.Text);
                    if (translated != button.Text)
                        button.Text = translated;
                }
                break;

            case Entry entry:
                if (!string.IsNullOrEmpty(entry.Placeholder))
                    entry.Placeholder = T(entry.Placeholder);
                break;

            case Editor editor:
                if (!string.IsNullOrEmpty(editor.Placeholder))
                    editor.Placeholder = T(editor.Placeholder);
                break;

            case SearchBar searchBar:
                if (!string.IsNullOrEmpty(searchBar.Placeholder))
                    searchBar.Placeholder = T(searchBar.Placeholder);
                break;

            case Picker picker:
                if (!string.IsNullOrEmpty(picker.Title))
                    picker.Title = T(picker.Title);
                for (int i = 0; i < picker.Items.Count; i++)
                {
                    var translated = T(picker.Items[i]);
                    if (translated != picker.Items[i])
                        picker.Items[i] = translated;
                }
                break;
        }

        if (element is Page page && !string.IsNullOrEmpty(page.Title))
            page.Title = T(page.Title);

        foreach (var child in GetChildren(element))
            Walk(child);
    }

    private static IEnumerable<Element> GetChildren(Element element)
    {
        // Order matters: more specific types must come before their base types,
        // otherwise the compiler raises CS8120 (switch case is unreachable).
        // RefreshView derives from ContentView, and ScrollView derives from Layout.
        switch (element)
        {
            case ScrollView scrollView:
                if (scrollView.Content != null)
                    yield return scrollView.Content;
                break;
            case RefreshView refreshView:
                if (refreshView.Content != null)
                    yield return refreshView.Content;
                break;
            case Layout layout:
                foreach (var child in layout.Children)
                    if (child is Element childElement)
                        yield return childElement;
                break;
            case ContentPage page:
                if (page.Content != null)
                    yield return page.Content;
                break;
            case ContentView contentView:
                if (contentView.Content != null)
                    yield return contentView.Content;
                break;
            case Border border:
                if (border.Content is Element borderContent)
                    yield return borderContent;
                break;
        }
    }
}
