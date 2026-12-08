using System;
using System.Globalization;

internal static class Language {
    internal static string Code = Normalize(Environment.GetEnvironmentVariable("REACH_UI_LANGUAGE") ??
        CultureInfo.CurrentUICulture.Name);
    private static string Normalize(string value) {
        string lang = value.Split('-', '_')[0].ToLowerInvariant();
        return lang == "zh" || lang == "ja" ? lang : "en";
    }
    internal static void Set(string value) { Code = Normalize(value); }
    internal static string Text(string chinese, string english, string japanese) {
        return Code == "zh" ? chinese : Code == "ja" ? japanese : english;
    }
}
