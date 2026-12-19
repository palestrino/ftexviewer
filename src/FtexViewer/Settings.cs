using System;
using System.Globalization;
using System.IO;
using FtexViewer.Core;

namespace FtexViewer
{
    public static class AppInfo
    {
        public const string Version = "1.5.0";
    }

    public enum ThemeChoice
    {
        Light,
        Dark,
        Auto
    }

    /// <summary>
    /// Preferências do usuário (idioma e tema), guardadas em
    /// %APPDATA%\FtexViewer\settings.txt. Sem arquivo, o idioma segue o
    /// Windows e o tema é automático (segue o Windows).
    /// </summary>
    public static class Settings
    {
        public static AppLanguage Language = AppLanguage.PtBr;
        public static ThemeChoice Theme = ThemeChoice.Auto;

        private static string FilePath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "FtexViewer", "settings.txt");
            }
        }

        public static void Load()
        {
            Language = DetectLanguage();
            Theme = ThemeChoice.Auto;
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    string[] parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2) continue;
                    string key = parts[0].Trim().ToLowerInvariant();
                    string value = parts[1].Trim();
                    if (key == "language") Language = ParseLanguage(value, Language);
                    else if (key == "theme") Theme = ParseTheme(value);
                }
            }
            catch
            {
                // Configuração ilegível não pode impedir o programa de abrir.
            }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath,
                    "language=" + LanguageCode(Language) + "\r\n" +
                    "theme=" + ThemeCode(Theme) + "\r\n");
            }
            catch
            {
                // Sem permissão para gravar: a escolha vale só nesta sessão.
            }
        }

        public static string LanguageCode(AppLanguage language)
        {
            switch (language)
            {
                case AppLanguage.EnUs: return "en-US";
                case AppLanguage.EsEs: return "es-ES";
                case AppLanguage.RuRu: return "ru-RU";
                default: return "pt-BR";
            }
        }

        private static AppLanguage ParseLanguage(string value, AppLanguage fallback)
        {
            switch (value.ToLowerInvariant())
            {
                case "pt-br": case "pt": return AppLanguage.PtBr;
                case "en-us": case "en": return AppLanguage.EnUs;
                case "es-es": case "es": return AppLanguage.EsEs;
                case "ru-ru": case "ru": return AppLanguage.RuRu;
                default: return fallback;
            }
        }

        private static ThemeChoice ParseTheme(string value)
        {
            switch (value.ToLowerInvariant())
            {
                case "light": return ThemeChoice.Light;
                case "dark": return ThemeChoice.Dark;
                default: return ThemeChoice.Auto;
            }
        }

        private static string ThemeCode(ThemeChoice theme)
        {
            switch (theme)
            {
                case ThemeChoice.Light: return "light";
                case ThemeChoice.Dark: return "dark";
                default: return "auto";
            }
        }

        private static AppLanguage DetectLanguage()
        {
            string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            switch (two)
            {
                case "pt": return AppLanguage.PtBr;
                case "es": return AppLanguage.EsEs;
                case "ru": return AppLanguage.RuRu;
                default: return AppLanguage.EnUs;
            }
        }
    }
}
