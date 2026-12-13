using System;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;

namespace CourseStudentRegistration.Services
{
    /// <summary>User preferences kept in the AppSettings table.</summary>
    public static class AppConfig
    {
        public static string DisplayCurrency = Cur.AFN;
        public static string FontScaleName = "normal";

        public static void Load()
        {
            L.SetLanguage(Database.GetSetting("Language", "fa-AF"));
            DisplayCurrency = Database.GetSetting("DisplayCurrency", Cur.AFN) == Cur.USD ? Cur.USD : Cur.AFN;
            FontScaleName = Database.GetSetting("FontScale", "normal") == "large" ? "large" : "normal";
            FontManager.Scale = FontScaleName == "large" ? 1.2f : 1.0f;
        }

        public static void SetLanguage(string code)
        {
            L.SetLanguage(code);
            Database.SetSetting("Language", L.Language);
        }

        public static void SetDisplayCurrency(string cur)
        {
            DisplayCurrency = cur == Cur.USD ? Cur.USD : Cur.AFN;
            Database.SetSetting("DisplayCurrency", DisplayCurrency);
        }

        public static void SetFontScale(string name)
        {
            FontScaleName = name == "large" ? "large" : "normal";
            FontManager.Scale = FontScaleName == "large" ? 1.2f : 1.0f;
            Database.SetSetting("FontScale", FontScaleName);
        }

        public static string Version
        {
            get { return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
        }
    }
}
