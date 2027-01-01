using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace FullExportPwc
{
    /// <summary>
    /// Converts the expiration dates shown by Password Corral to yyyy-MM-dd.
    /// </summary>
    internal sealed class ExpirationParser
    {
        // Two-digit years up to this one belong to this century: these dates are usually in the future
        private const int TwoDigitYearMax = 2080;

        private readonly CultureInfo culture;

        /// <summary>
        /// Finds the format that is valid for all the dates: the one of Windows or, if it is not,
        /// month/day/year or day/month/year.
        /// </summary>
        internal ExpirationParser(IEnumerable<string> texts)
        {
            List<string> dates = texts.Where(HasDate).ToList();
            DateTime date;

            culture = new[] { CultureInfo.CurrentCulture.Name, "en-US", "en-GB" }
                .Select(CreateCulture)
                .FirstOrDefault(c => dates.All(text => TryParse(text, c, out date)));
        }

        /// <param name="expiration">The converted date, or an empty text if it never expires.</param>
        /// <returns>false if there is a date but its format is unknown.</returns>
        internal bool TryParse(string text, out string expiration)
        {
            expiration = "";
            if (!HasDate(text)) return true;

            DateTime date;
            if (culture == null || !TryParse(text, culture, out date)) return false;

            expiration = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return true;
        }

        private static bool HasDate(string text)
        {
            return text.Any(char.IsDigit);
        }

        private static bool TryParse(string text, CultureInfo culture, out DateTime date)
        {
            return DateTime.TryParse(text, culture, DateTimeStyles.AllowWhiteSpaces, out date);
        }

        private static CultureInfo CreateCulture(string name)
        {
            CultureInfo culture = new CultureInfo(name);
            if (culture.DateTimeFormat.Calendar is GregorianCalendar)
            {
                culture.DateTimeFormat.Calendar.TwoDigitYearMax = TwoDigitYearMax;
            }

            return culture;
        }
    }
}
