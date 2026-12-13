using System;
using System.Drawing;

namespace CourseStudentRegistration.UI
{
    public static class Theme
    {
        // The three brand colours
        public static readonly Color Dark = ColorTranslator.FromHtml("#0D3E7C");
        public static readonly Color Primary = ColorTranslator.FromHtml("#1579E6");
        public static readonly Color Light = ColorTranslator.FromHtml("#5BAFF9");

        // Neutrals (tints of the brand blue, so everything belongs together)
        public static readonly Color Background = ColorTranslator.FromHtml("#EDF4FD");
        public static readonly Color Surface = Color.White;
        public static readonly Color Border = ColorTranslator.FromHtml("#C9D9EE");
        public static readonly Color Text = ColorTranslator.FromHtml("#0B1A33");     // contrast on glass > 12:1
        public static readonly Color Muted = ColorTranslator.FromHtml("#52637C");    // contrast on glass > 5:1
        public static readonly Color HeaderBack = ColorTranslator.FromHtml("#E6F0FC");
        public static readonly Color RowHover = ColorTranslator.FromHtml("#EEF5FE");
        public static readonly Color Selection = ColorTranslator.FromHtml("#D6E8FD");
        public static readonly Color Red = ColorTranslator.FromHtml("#E5132B");       // second colour: used rarely (hover on clear/cancel/delete, amounts still due, errors)
        public static readonly Color Danger = Red;
        public static readonly Color InputFill = ColorTranslator.FromHtml("#FBFDFF");

        public const int Radius = 14;
        public const int InnerRadius = 10;
        public const int Gap = 16;
    }
}
