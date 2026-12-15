namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// The rule for an address the staff type in Prayer Content (a resource link, a stream or replay link, a video link): it is empty, or an absolute http or https web address.
    /// Anything else (a <c>javascript:</c>, <c>data:</c> or relative address) is refused, because members open these links from their pages.
    /// </summary>
    public static class PrayerContentUrlRule
    {
        /// <summary>
        /// Tells whether the value is empty or an absolute http or https web address with a host.
        /// </summary>
        /// <param name="value">The address as typed; it may be null or empty.</param>
        /// <returns>True when the value is empty or a web address; false for any other scheme or a relative address.</returns>
        public static bool IsEmptyOrWebAddress(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            return Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !string.IsNullOrEmpty(uri.Host);
        }
    }
}
