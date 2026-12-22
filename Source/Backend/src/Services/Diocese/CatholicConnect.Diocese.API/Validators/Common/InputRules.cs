namespace CatholicConnect.Diocese.API.Validators.Common
{
    /// <summary>
    /// Yes-or-no checks of a typed value that several validators share: a plausible US phone number, a city name, a full website address and text that carries
    /// no HTML tag. A check never decides whether a value is required: a null or blank value passes, so the required rule of the field answers an empty value.
    /// The frontend keeps the same checks in <c>src/app/utilities/textRules.ts</c>; change both together.
    /// </summary>
    public static partial class InputRules
    {
        /// <summary>
        /// The longest a regular expression of these checks may run before it gives up (a hostile value must not hold a thread).
        /// </summary>
        private const int RegexTimeoutMilliseconds = 1000;

        /// <summary>
        /// Gets the characters a typed phone number may hold: digits, a plus sign, brackets, dashes, dots and white space.
        /// </summary>
        [GeneratedRegex(@"^[0-9+()\-.\s]+$", RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
        private static partial Regex PhoneCharacters { get; }

        /// <summary>
        /// Gets the ten national digits of a number of the North American numbering plan: area code and exchange start with 2 to 9 and neither is a service code (N11).
        /// </summary>
        [GeneratedRegex(@"^[2-9](?!11)\d{2}[2-9](?!11)\d{6}$", RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
        private static partial Regex NorthAmericanDigits { get; }

        /// <summary>
        /// Gets the shape of a city name: it starts with a letter and holds only letters, marks, spaces, periods, apostrophes and hyphens.
        /// </summary>
        [GeneratedRegex(@"^\p{L}[\p{L}\p{M} .'’\-]*$", RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
        private static partial Regex CityShape { get; }

        /// <summary>
        /// Gets the shape of a name: it starts with a letter and holds only letters, marks, spaces, periods, apostrophes and hyphens.
        /// </summary>
        [GeneratedRegex(@"^\p{L}[\p{L}\p{M} .'’\-]*$", RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
        private static partial Regex NameShape { get; }

        /// <summary>
        /// Gets a zip code that cannot exist although its shape is right: five zeros, or a ZIP+4 whose add-on is four zeros.
        /// </summary>
        [GeneratedRegex(@"^(?:0{5}(?:-\d{4})?|\d{5}-0{4})$", RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
        private static partial Regex ImpossibleZip { get; }

        /// <summary>
        /// Gets the shape of an id or code: it starts with a letter or a digit and holds only letters, digits, periods, underscores and hyphens (no space).
        /// </summary>
        [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._\-]*$", RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
        private static partial Regex CodeShape { get; }

        /// <summary>
        /// Gets the shape of a full website address: http or https, a host of dot-separated labels that ends in a letter-only top-level domain, an optional port and path.
        /// </summary>
        [GeneratedRegex(@"^https?://([A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,63}(?::\d{1,5})?(?:[/?#]\S*)?$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, RegexTimeoutMilliseconds)]
        private static partial Regex WebsiteShape { get; }

        /// <summary>
        /// Gets an opening or closing HTML tag, a comment or a declaration: a less-than sign followed by a letter, a slash, an exclamation mark or a question mark.
        /// </summary>
        [GeneratedRegex(@"<\s*(?:[/!?]|[A-Za-z])", RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
        private static partial Regex HtmlTag { get; }

        /// <summary>
        /// Tells whether a typed text is a phone number that can exist in the North American numbering plan: ten digits (a leading country code 1 is allowed), an area
        /// code and an exchange that start with 2 to 9 and are not service codes. "(000) 000-0000", "(123) 456-7890" and "(415) 911-2671" are refused;
        /// "(415) 555-2671" and "+1 415-555-2671" pass.
        /// </summary>
        /// <param name="value">The typed number, with or without formatting characters.</param>
        /// <returns>True when the value is null, blank or a possible number; false when it holds other characters or an impossible number.</returns>
        public static bool IsUsPhoneNumber(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            string? digits = ConversionHelper.ToNationalPhoneDigits(value, "+1");
            return PhoneCharacters.IsMatch(value) && digits is not null && NorthAmericanDigits.IsMatch(digits);
        }

        /// <summary>
        /// Tells whether a text is a city name: it starts with a letter and holds only letters, spaces, periods, apostrophes and hyphens ("St. Louis", "O'Fallon",
        /// "Winston-Salem"). "12345 @#$" is refused.
        /// </summary>
        /// <param name="value">The typed city.</param>
        /// <returns>True when the value is null, blank or a city name.</returns>
        public static bool IsCityName(string? value)
        {
            return string.IsNullOrWhiteSpace(value) || CityShape.IsMatch(value.Trim());
        }

        /// <summary>
        /// Tells whether a text is a name made of letters, spaces, periods, apostrophes and hyphens ("Archdiocese of Cincinnati", "St. Mary's", "Fort Wayne-South Bend").
        /// "Diocese #1", "Name &amp; Sons" and "Name (Annex)" are refused, and so is any HTML tag.
        /// </summary>
        /// <param name="value">The typed name.</param>
        /// <returns>True when the value is null, blank or a name.</returns>
        public static bool IsNameText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) || NameShape.IsMatch(value.Trim());
        }

        /// <summary>
        /// Tells whether a zip code is possible: it is not five zeros and not a ZIP+4 with the add-on 0000 ("00000", "00000-0000" and "45202-0000" are refused; "45202" and
        /// "45202-1234" pass). It does not check the shape of the zip code (the zip rule of the form does) and never compares the zip with a state.
        /// </summary>
        /// <param name="value">The typed zip code.</param>
        /// <returns>True when the value is null, blank or not an impossible zip code.</returns>
        public static bool IsPossibleZipCode(string? value)
        {
            return string.IsNullOrWhiteSpace(value) || !ImpossibleZip.IsMatch(value.Trim());
        }

        /// <summary>
        /// Tells whether a text is an id or code a person types for a record ("CL-001", "DN_12", "test-1"): it starts with a letter or a digit and holds only letters, digits,
        /// periods, underscores and hyphens. "&lt;br&gt;", "DN 12", "DN@1" and "DN#1" are refused.
        /// </summary>
        /// <param name="value">The typed id or code.</param>
        /// <returns>True when the value is null, blank or an id or code.</returns>
        public static bool IsCodeText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) || CodeShape.IsMatch(value.Trim());
        }

        /// <summary>
        /// Tells whether a text is a full website address: it starts with http:// or https:// and names a real-looking domain with a top-level domain
        /// ("https://www.example.org/about"). "http://x" and "https://localhost" are refused.
        /// </summary>
        /// <param name="value">The typed address.</param>
        /// <returns>True when the value is null, blank or a full website address.</returns>
        public static bool IsWebsiteAddress(string? value)
        {
            return string.IsNullOrWhiteSpace(value) || WebsiteShape.IsMatch(value.Trim());
        }

        /// <summary>
        /// Tells whether a plain text carries an HTML tag, comment or declaration ("&lt;b&gt;Name&lt;/b&gt;", "&lt;script&gt;"). A less-than sign that is not followed by a
        /// letter, a slash or an exclamation mark ("5 &lt; 6") is plain text.
        /// </summary>
        /// <param name="value">The typed text.</param>
        /// <returns>True when the text carries a tag; false when it is null, blank or plain text.</returns>
        public static bool ContainsHtmlTag(string? value)
        {
            return !string.IsNullOrEmpty(value) && HtmlTag.IsMatch(value);
        }
    }
}
