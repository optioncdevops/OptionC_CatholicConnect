namespace CatholicConnect.Unified
{
    /// <summary>
    /// Forgiving type conversions (bad input gives a default value, never an exception) and invariant-culture date formatting.
    /// All parsing and formatting uses the invariant culture so results do not depend on the server's regional settings.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Converts any value to text.
        /// </summary>
        /// <param name="value">The value; null gives an empty string.</param>
        /// <returns>The text.</returns>
        public static string ToText(object? value)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        /// <summary>
        /// Converts a value to a 16-bit integer.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The number, or 0 when it cannot be parsed.</returns>
        public static short ToInt16(object? value)
        {
            return short.TryParse(ToText(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out short result) ? result : (short)0;
        }

        /// <summary>
        /// Converts a value to a 32-bit integer.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The number, or 0 when it cannot be parsed.</returns>
        public static int ToInt32(object? value)
        {
            return int.TryParse(ToText(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : 0;
        }

        /// <summary>
        /// Converts an identifier to a nullable value for a SQL parameter: a positive id stays, 0 or a negative value (no id, for example a claim the token does not carry) becomes null.
        /// </summary>
        /// <param name="value">The identifier.</param>
        /// <returns>The identifier, or null when it is not positive.</returns>
        public static int? ToPositiveIdOrNull(int value)
        {
            return value > 0 ? value : null;
        }

        /// <summary>
        /// Converts a value to a 64-bit integer.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The number, or 0 when it cannot be parsed.</returns>
        public static long ToInt64(object? value)
        {
            return long.TryParse(ToText(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out long result) ? result : 0;
        }

        /// <summary>
        /// Converts a flag to 1 or 0.
        /// </summary>
        /// <param name="value">The flag.</param>
        /// <returns>1 for true, otherwise 0.</returns>
        public static int ToInteger(bool value)
        {
            return value ? 1 : 0;
        }

        /// <summary>
        /// Converts a value to a decimal.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The number, or 0 when it cannot be parsed.</returns>
        public static decimal ToDecimal(object? value)
        {
            return decimal.TryParse(ToText(value), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal result) ? result : 0m;
        }

        /// <summary>
        /// Converts a value to a double.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The number, or 0 when it cannot be parsed.</returns>
        public static double ToDouble(object? value)
        {
            return double.TryParse(ToText(value), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double result) ? result : 0d;
        }

        /// <summary>
        /// Converts a value to a float.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The number, or 0 when it cannot be parsed.</returns>
        public static float ToFloat(object? value)
        {
            return float.TryParse(ToText(value), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float result) ? result : 0f;
        }

        /// <summary>
        /// Converts a value to a boolean; "true" and "1" are true.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>True for "true" (any case) or "1", otherwise false.</returns>
        public static bool ToBoolean(object? value)
        {
            string text = ToText(value).Trim();
            return text == "1" || (bool.TryParse(text, out bool result) && result);
        }

        /// <summary>
        /// Formats a number with two decimals.
        /// </summary>
        /// <typeparam name="T">A formattable value type.</typeparam>
        /// <param name="value">The number; null gives "0.00".</param>
        /// <returns>The text, for example "12.50".</returns>
        public static string ToStringF2<T>(T? value)
            where T : struct, IFormattable
        {
            return value?.ToString("F2", CultureInfo.InvariantCulture) ?? "0.00";
        }

        /// <summary>
        /// Converts text in an exact format to a date without a time.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="format">The exact format, for example "yyyy-MM-dd".</param>
        /// <returns>The date, or null when the text is empty or does not match the format (never a default date: a caller that validates input must see the failure).</returns>
        public static DateOnly? ToDateOnlyNull(string? value, string format)
        {
            ArgumentNullException.ThrowIfNull(format);

            return DateOnly.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : null;
        }

        /// <summary>
        /// Takes the calendar day of a date-time (the time part is dropped; no time zone is applied).
        /// </summary>
        /// <param name="value">The date-time, for example a date of birth bound from "yyyy-MM-dd".</param>
        /// <returns>The day.</returns>
        public static DateOnly ToDateOnly(DateTime value)
        {
            return DateOnly.FromDateTime(value);
        }

        /// <summary>
        /// Converts text in an exact format to a time of day.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="format">The exact format, for example "HH:mm".</param>
        /// <returns>The time, or null when the text is empty or does not match the format (never a default time: a caller that validates input must see the failure).</returns>
        public static TimeOnly? ToTimeOnlyNull(string? value, string format)
        {
            ArgumentNullException.ThrowIfNull(format);

            return TimeOnly.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : null;
        }

        /// <summary>
        /// Converts a value to a date and time.
        /// </summary>
        /// <param name="value">A DateTime or text that parses as a date.</param>
        /// <returns>The date, or DateTime.MinValue when it cannot be parsed.</returns>
        public static DateTime ToDateTime(object? value)
        {
            return ToDateTimeNull(value) ?? DateTime.MinValue;
        }

        /// <summary>
        /// Converts text in an exact format to a date and time.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="format">The exact format, for example "dd/MM/yyyy".</param>
        /// <returns>The date, or DateTime.MinValue when the text does not match the format.</returns>
        public static DateTime ToDateTime(string? value, string format)
        {
            ArgumentNullException.ThrowIfNull(format);

            return DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : DateTime.MinValue;
        }

        /// <summary>
        /// Converts a value to a date and time, or null.
        /// </summary>
        /// <param name="value">A DateTime or text that parses as a date.</param>
        /// <returns>The date, or null when it cannot be parsed.</returns>
        public static DateTime? ToDateTimeNull(object? value)
        {
            if (value is DateTime dateTime)
            {
                return dateTime;
            }

            return DateTime.TryParse(ToText(value), CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : null;
        }

        /// <summary>
        /// Gives a date the Utc kind at midnight, dropping the time part.
        /// </summary>
        /// <param name="dateTime">The date and time.</param>
        /// <returns>Midnight UTC of the same calendar day.</returns>
        public static DateTime ToUtcDate(DateTime dateTime)
        {
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 0, 0, 0, DateTimeKind.Utc);
        }

        /// <summary>
        /// Gives a UTC value read from the database the Utc kind (Dapper reads datetime2 with the Unspecified kind); a Local value is converted to UTC.
        /// </summary>
        /// <param name="dateTime">The date and time, stored in UTC.</param>
        /// <returns>The same instant with the Utc kind.</returns>
        public static DateTime ToUtc(DateTime dateTime)
        {
            return dateTime.Kind == DateTimeKind.Local ? dateTime.ToUniversalTime() : DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
        }

        /// <summary>
        /// Gives the earliest calendar date in use anywhere at a UTC moment: the date in the zone the given number of hours behind UTC. A date not before it has
        /// not ended everywhere yet (used for closing dates that must be "today or later" for every user, whatever their time zone).
        /// </summary>
        /// <param name="utcNow">The moment, in UTC.</param>
        /// <param name="utcOffsetHours">How many hours the earliest time zone is behind UTC.</param>
        /// <returns>The calendar date at midnight, with the Utc kind.</returns>
        public static DateTime EarliestCalendarDate(DateTime utcNow, int utcOffsetHours)
        {
            return ToUtcDate(ToUtc(utcNow).AddHours(-utcOffsetHours));
        }

        /// <summary>
        /// Formats a date as dd/MM/yyyy.
        /// </summary>
        /// <param name="value">The date and time (UTC when a time zone is given).</param>
        /// <param name="timeZone">Optional zone to convert the UTC value to first.</param>
        /// <returns>The text, or an empty string when the value is null.</returns>
        public static string FormatDate(DateTime? value, TimeZoneInfo? timeZone = null)
        {
            return value is null ? string.Empty : ToZone(value.Value, timeZone).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats a date as dd/MM/yyyy.
        /// </summary>
        /// <param name="value">The date.</param>
        /// <returns>The text, or an empty string when the value is null.</returns>
        public static string FormatDate(DateOnly? value)
        {
            return value is null ? string.Empty : value.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats a date as yyyy-MM-dd: the year, month and day order that cannot be read two ways (used where a date is written for a machine or a model, not shown to a person).
        /// </summary>
        /// <param name="value">The date; its time of day is ignored.</param>
        /// <returns>The text, for example 2026-12-10.</returns>
        public static string FormatIsoDate(DateTime value)
        {
            return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats a time as hh:mm tt.
        /// </summary>
        /// <param name="value">The time.</param>
        /// <returns>The text, or an empty string when the value is null.</returns>
        public static string FormatTime(TimeOnly? value)
        {
            return value is null ? string.Empty : value.Value.ToString("hh:mm tt", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats a date as dd-MMMM yyyy (month in words).
        /// </summary>
        /// <param name="value">The date and time (UTC when a time zone is given).</param>
        /// <param name="timeZone">Optional zone to convert the UTC value to first.</param>
        /// <returns>The text, or an empty string when the value is null.</returns>
        public static string FormatDateWithMonth(DateTime? value, TimeZoneInfo? timeZone = null)
        {
            return value is null ? string.Empty : ToZone(value.Value, timeZone).ToString("dd-MMMM yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats a month number as its English name (1 January to 12 December).
        /// </summary>
        /// <param name="month">The month number.</param>
        /// <returns>The name, or an empty string when the number is not 1 to 12.</returns>
        public static string FormatMonthName(int month)
        {
            return month is < 1 or > 12 ? string.Empty : CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);
        }

        /// <summary>
        /// Formats a date and time as dd/MM/yyyy hh:mm tt.
        /// </summary>
        /// <param name="value">The date and time (UTC when a time zone is given).</param>
        /// <param name="timeZone">Optional zone to convert the UTC value to first.</param>
        /// <returns>The text, or an empty string when the value is null.</returns>
        public static string FormatDateTime(DateTime? value, TimeZoneInfo? timeZone = null)
        {
            return value is null ? string.Empty : ToZone(value.Value, timeZone).ToString("dd/MM/yyyy hh:mm tt", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Gets the ISO 8601 week number of a date.
        /// </summary>
        /// <param name="date">The date.</param>
        /// <returns>The week number (1 to 53).</returns>
        public static int GetWeekOfYear(DateTime date)
        {
            return ISOWeek.GetWeekOfYear(date);
        }

        /// <summary>
        /// Formats an age as years, months and days.
        /// </summary>
        /// <param name="birthDate">Date of birth.</param>
        /// <param name="today">The day the age is measured on.</param>
        /// <returns>The text, for example "12Y 3M 4D"; an empty string when the birth date is after today.</returns>
        public static string FormatAge(DateOnly birthDate, DateOnly today)
        {
            if (birthDate > today)
            {
                return string.Empty;
            }

            int months = ((today.Year - birthDate.Year) * 12) + today.Month - birthDate.Month;
            var anchor = birthDate.AddMonths(months);
            if (anchor > today)
            {
                months--;
                anchor = birthDate.AddMonths(months);
            }

            return $"{months / 12}Y {months % 12}M {today.DayNumber - anchor.DayNumber}D";
        }

        /// <summary>
        /// Joins whole numbers into a comma separated list for a stored procedure that splits it (for example the ids of one page of a list).
        /// </summary>
        /// <param name="values">The numbers, in the order given.</param>
        /// <returns>The list, for example "4,9,12"; an empty string for no numbers.</returns>
        public static string ToCommaList(IEnumerable<int> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            return string.Join(',', values.Select(value => value.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// Joins texts into a comma separated list for a stored procedure that splits it with STRING_SPLIT (for example the model codes typed on a key). The texts must not hold a comma: the caller validates them first.
        /// </summary>
        /// <param name="values">The texts, in the order given; each is written as it is.</param>
        /// <returns>The list, for example "gpt-4o,gpt-4.1"; an empty string for no texts.</returns>
        public static string ToCommaList(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            return string.Join(',', values);
        }

        /// <summary>
        /// Appends a code as the "code" query-string value of a URL.
        /// </summary>
        /// <param name="baseUrl">The URL, with or without a query string.</param>
        /// <param name="code">The code; it is URL-encoded.</param>
        /// <returns>The URL with the code, or the trimmed URL when it is empty.</returns>
        public static string AppendCode(string baseUrl, string code)
        {
            string url = (baseUrl ?? string.Empty).Trim();
            if (url.Length == 0)
            {
                return url;
            }

            string separator = url.Contains('?', StringComparison.Ordinal) ? "&" : "?";
            return $"{url}{separator}code={Uri.EscapeDataString(code ?? string.Empty)}";
        }

        private static DateTime ToZone(DateTime value, TimeZoneInfo? timeZone)
        {
            if (timeZone is null)
            {
                return value;
            }

            var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
        }
    }
}
