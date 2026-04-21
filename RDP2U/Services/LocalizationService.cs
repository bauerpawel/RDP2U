using System.Globalization;
using System.IO;
using System.Windows;

namespace RDP2U.Services;

public class LocalizationService
{
    private static readonly string _langFile =
        Path.Combine(AppContext.BaseDirectory, "lang.cfg");

    public string CurrentLanguage { get; private set; } = "pl";

    public string LoadLanguage()
    {
        if (File.Exists(_langFile))
        {
            var saved = File.ReadAllText(_langFile).Trim();
            if (saved is "pl" or "en")
            {
                CurrentLanguage = saved;
                return saved;
            }
        }
        CurrentLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl" ? "pl" : "en";
        return CurrentLanguage;
    }

    public void SaveLanguage(string lang)
    {
        CurrentLanguage = lang;
        File.WriteAllText(_langFile, lang);
    }

    public static void Apply(string lang)
    {
        var dict = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Resources/Strings.{lang}.xaml")
        };
        var existing = Application.Current.Resources.MergedDictionaries
            .FirstOrDefault(d => d.Source?.OriginalString.Contains("/Resources/Strings.") == true);
        if (existing is not null)
            Application.Current.Resources.MergedDictionaries.Remove(existing);
        Application.Current.Resources.MergedDictionaries.Add(dict);
    }

    public static string L(string key) =>
        Application.Current.TryFindResource(key) as string ?? key;
}
