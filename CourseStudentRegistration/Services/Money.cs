using System;
using System.Globalization;
using System.Text;
using CourseStudentRegistration.Models;

namespace CourseStudentRegistration.Services
{
    /// <summary>All currency maths. Rates are always "AFN per 1 USD".</summary>
    public static class Money
    {
        public const decimal DefaultRate = 66.80m;

        public static decimal Round(decimal v)
        {
            return Math.Round(v, 2, MidpointRounding.AwayFromZero);
        }

        public static decimal Convert(decimal amount, string from, string to, decimal rate)
        {
            if (from == to) return amount;
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to)) return amount; // unknown currency is never converted
            if (rate <= 0m) return amount;
            if (from == Cur.USD && to == Cur.AFN) return Round(amount * rate);
            if (from == Cur.AFN && to == Cur.USD) return Round(amount / rate);
            return amount;
        }

        public static string Format(decimal v)
        {
            return v.ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        public static string Format(decimal v, string currency)
        {
            return Format(v) + " " + Label(currency);
        }

        public static string Label(string currency)
        {
            if (currency == Cur.AFN) return L.T("cur_afn_short");
            if (currency == Cur.USD) return L.T("cur_usd_short");
            return L.T("cur_unknown");
        }

        /// <summary>"1 dollar = 66.80 afghani" in the current language (no Latin letters in Dari/Pashto, so the line reads correctly right-to-left).</summary>
        public static string RateText(decimal rate)
        {
            return "1 " + Label(Cur.USD) + " = " + Format(rate) + " " + Label(Cur.AFN);
        }

        public static string Name(string currency)
        {
            if (currency == Cur.AFN) return L.T("cur_afn");
            if (currency == Cur.USD) return L.T("cur_usd");
            return L.T("cur_unknown");
        }

        // Storage helpers: decimals are stored as exact text, never as binary floating point.
        public static string ToDb(decimal v) { return v.ToString(CultureInfo.InvariantCulture); }

        public static decimal FromDb(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal d;
            return decimal.TryParse(System.Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out d) ? d : 0m;
        }

        /// <summary>Parses user input; accepts Persian/Arabic digits and separators.</summary>
        public static bool TryParse(string text, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string s = NormalizeDigits(text).Trim().Replace(",", "").Replace(" ", "").Replace("\u066B", ".").Replace("\u066C", "");
            return decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value >= 0m;
        }

        public static string NormalizeDigits(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (c >= '\u06F0' && c <= '\u06F9') sb.Append((char)('0' + (c - '\u06F0')));
                else if (c >= '\u0660' && c <= '\u0669') sb.Append((char)('0' + (c - '\u0660')));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string DateText(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    }
}
