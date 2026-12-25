using System.Globalization;
using System.IO;
using System.Windows;

namespace ArticleGraph.App;

/// <summary>Interface language: Turkish or English. The choice is remembered.</summary>
public static class UiText
{
    private static readonly string SettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArticleGraph", "language.txt");

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en");

    public static void Load()
    {
        string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        try
        {
            code = File.ReadAllText(SettingsFile).Trim();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nothing saved yet: follow Windows.
        }
        Use(code == "tr" ? "tr" : "en");
    }

    public static void Switch()
    {
        string code = Culture.Name == "tr" ? "en" : "tr";
        Use(code);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
            File.WriteAllText(SettingsFile, code);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The switch still works for this run.
        }
    }

    /// <summary>The text with this key, with the values filled in.</summary>
    public static string Get(string key, params object[] values) =>
        string.Format(Culture, (string)Application.Current.FindResource(key), values);

    private static void Use(string code)
    {
        Culture = CultureInfo.GetCultureInfo(code);
        Application.Current.Resources.MergedDictionaries[^1] = new ResourceDictionary
        {
            Source = new Uri($"/ArticleGraph;component/Strings/{code}.xaml", UriKind.Relative),
        };
    }
}
