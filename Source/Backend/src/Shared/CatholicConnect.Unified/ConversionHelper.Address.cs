namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversions that build a web address from parts: a base address and a path, and a query string from name and value pairs.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Joins a base address and a path with exactly one slash between them.
        /// </summary>
        /// <param name="baseAddress">The base address, with or without a trailing slash; blank gives an empty string.</param>
        /// <param name="path">The path, with or without a leading slash.</param>
        /// <returns>The address, for example "https://host/payment-return".</returns>
        public static string JoinAddress(string? baseAddress, string? path)
        {
            string head = (baseAddress ?? string.Empty).Trim().TrimEnd('/');
            if (head.Length == 0)
            {
                return string.Empty;
            }

            return head + "/" + (path ?? string.Empty).Trim().TrimStart('/');
        }

        /// <summary>
        /// Builds a query string from name and value pairs, in the order given, each value URL-encoded.
        /// </summary>
        /// <param name="pairs">The names and values; a name is written as it is.</param>
        /// <returns>The text starting with "?", for example "?Id=5&amp;Amount=1.00", or an empty string when there are no pairs.</returns>
        public static string ToQueryString(IEnumerable<KeyValuePair<string, string>> pairs)
        {
            ArgumentNullException.ThrowIfNull(pairs);
            string text = string.Join('&', pairs.Select(pair => pair.Key + "=" + Uri.EscapeDataString(pair.Value ?? string.Empty)));
            return text.Length == 0 ? string.Empty : "?" + text;
        }
    }
}
