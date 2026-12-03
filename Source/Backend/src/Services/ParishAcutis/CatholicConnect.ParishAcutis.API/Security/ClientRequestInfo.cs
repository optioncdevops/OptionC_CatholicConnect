namespace CatholicConnect.ParishAcutis.API.Security
{
    /// <summary>
    /// Reads the client address and the browser of a request for the login history of a sign-in. Nothing here comes from the request body: the address is the
    /// last X-Forwarded-For value (the entry the gateway appends; the values before it are written by the caller and cannot be trusted) when it is a valid IP address,
    /// else the remote address; the browser is the User-Agent header with control characters removed. Both are capped to the column sizes.
    /// </summary>
    public static class ClientRequestInfo
    {
        /// <summary>The header the gateway sets with the client address.</summary>
        public const string ForwardedForHeader = "X-Forwarded-For";

        /// <summary>
        /// Builds the client information of a request.
        /// </summary>
        /// <param name="context">The HTTP context of the request, or null when there is none (a unit test).</param>
        /// <returns>The client address and browser; a member is null when unknown.</returns>
        public static SignInClientDTO From(HttpContext? context)
        {
            if (context is null)
            {
                return new SignInClientDTO();
            }

            return new SignInClientDTO { IpAddress = ClientAddress(context), Browser = Browser(context) };
        }

        /// <summary>
        /// The client address: the last valid X-Forwarded-For value, else the remote address.
        /// </summary>
        /// <param name="context">The HTTP context of the request.</param>
        /// <returns>The address text (at most AuthenticationLimits.IpAddressMaxLength characters), or null when unknown.</returns>
        public static string? ClientAddress(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            string forwarded = context.Request.Headers[ForwardedForHeader].ToString();
            string last = forwarded.Split(',')[^1].Trim();
            string? address = System.Net.IPAddress.TryParse(last, out var parsed) ? parsed.ToString() : context.Connection.RemoteIpAddress?.ToString();
            return string.IsNullOrWhiteSpace(address) ? null : Cap(address, AuthenticationLimits.IpAddressMaxLength);
        }

        /// <summary>
        /// The browser text: the User-Agent header without control characters.
        /// </summary>
        /// <param name="context">The HTTP context of the request.</param>
        /// <returns>The browser text (at most AuthenticationLimits.BrowserMaxLength characters), or null when the request sent none.</returns>
        public static string? Browser(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            string agent = new([.. context.Request.Headers.UserAgent.ToString().Where(character => !char.IsControl(character))]);
            agent = agent.Trim();
            return agent.Length == 0 ? null : Cap(agent, AuthenticationLimits.BrowserMaxLength);
        }

        /// <summary>
        /// Cuts a text to a length.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="maxLength">The most characters to keep.</param>
        /// <returns>The text, cut when it is longer.</returns>
        private static string Cap(string value, int maxLength)
        {
            return value.Length <= maxLength ? value : value[..maxLength];
        }
    }
}
