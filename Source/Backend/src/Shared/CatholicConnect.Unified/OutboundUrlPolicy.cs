namespace CatholicConnect.Unified
{
    /// <summary>
    /// What is wrong with a URL that the server is asked to call (a provider base URL): the result of <see cref="OutboundUrlPolicy.Evaluate"/>.
    /// </summary>
    public enum OutboundUrlProblem
    {
        /// <summary>The URL is acceptable.</summary>
        None = 0,

        /// <summary>The URL is empty or blank.</summary>
        Missing = 1,

        /// <summary>The text is not an absolute URL.</summary>
        NotAbsolute = 2,

        /// <summary>The scheme is neither http nor https.</summary>
        UnsupportedScheme = 3,

        /// <summary>The scheme is http where https is required.</summary>
        NotHttps = 4,

        /// <summary>The URL carries a user name or password.</summary>
        HasCredentials = 5,

        /// <summary>The URL carries a query string or a fragment (a base URL has neither).</summary>
        HasQueryOrFragment = 6,

        /// <summary>The host is a loopback, private, local-network or reserved address or name, which only a local provider may use.</summary>
        NotPublicAddress = 7,

        /// <summary>The host is an address or name that is never acceptable: link-local (the cloud metadata address), unspecified, multicast, broadcast or a metadata host name.</summary>
        ForbiddenAddress = 8
    }

    /// <summary>
    /// Guards the URLs the server calls on behalf of a staff setting (server-side request forgery, OWASP API7 / A10): a base URL must be https and must not point at a loopback, private,
    /// link-local or other internal address, unless the caller says the target is a local provider (a model server on the same network), and even then the link-local and metadata
    /// addresses stay refused. The check is on the URL text and on literal IP addresses (every spelling of an IPv4 address, such as 2130706433, 0x7f000001 or 127.1, is normalised by
    /// <see cref="Uri"/> before the check). A host NAME can still resolve to a private address, so the code that makes the call must also resolve the name and test every address it
    /// gets with <see cref="IsPublicAddress"/> (or <see cref="IsForbiddenAddress"/> for a local provider) before it connects.
    /// </summary>
    public static class OutboundUrlPolicy
    {
        private static readonly string[] _forbiddenHostNames = ["metadata", "metadata.google.internal", "instance-data", "instance-data.ec2.internal"];

        private static readonly string[] _localHostSuffixes = [".localhost", ".local", ".localdomain", ".internal", ".intranet", ".lan", ".home", ".corp", ".home.arpa"];

        /// <summary>
        /// Checks a URL against the policy.
        /// </summary>
        /// <param name="url">The URL text, for example a provider base URL.</param>
        /// <param name="allowLocal">True for a local provider: http is then allowed and a loopback, private or local-network target is allowed; false for a public provider: https only and a public target only.</param>
        /// <returns>None when the URL is acceptable, otherwise the first problem found.</returns>
        public static OutboundUrlProblem Evaluate(string? url, bool allowLocal)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return OutboundUrlProblem.Missing;
            }

            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
            {
                return OutboundUrlProblem.NotAbsolute;
            }

            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            {
                return OutboundUrlProblem.UnsupportedScheme;
            }

            if (uri.UserInfo.Length > 0)
            {
                return OutboundUrlProblem.HasCredentials;
            }

            if (uri.Query.Length > 0 || uri.Fragment.Length > 0)
            {
                return OutboundUrlProblem.HasQueryOrFragment;
            }

            if (!allowLocal && uri.Scheme != Uri.UriSchemeHttps)
            {
                return OutboundUrlProblem.NotHttps;
            }

            string host = uri.DnsSafeHost.TrimEnd('.').ToLowerInvariant();
            if (host.Length == 0)
            {
                return OutboundUrlProblem.NotAbsolute;
            }

            if (IPAddress.TryParse(host, out var address))
            {
                if (IsForbiddenAddress(address))
                {
                    return OutboundUrlProblem.ForbiddenAddress;
                }

                return !allowLocal && !IsPublicAddress(address) ? OutboundUrlProblem.NotPublicAddress : OutboundUrlProblem.None;
            }

            if (_forbiddenHostNames.Contains(host))
            {
                return OutboundUrlProblem.ForbiddenAddress;
            }

            bool localName = host == "localhost" || !host.Contains('.') || _localHostSuffixes.Any(suffix => host.EndsWith(suffix, StringComparison.Ordinal));
            return !allowLocal && localName ? OutboundUrlProblem.NotPublicAddress : OutboundUrlProblem.None;
        }

        /// <summary>
        /// Says whether an address is never acceptable as a call target, even for a local provider: unspecified, broadcast, multicast and link-local addresses (169.254.0.0/16, which holds the cloud
        /// metadata address, and fe80::/10). An IPv4 address written as IPv4-mapped IPv6 is judged as the IPv4 address.
        /// </summary>
        /// <param name="address">The address, for example one a host name resolved to.</param>
        /// <returns>True when the address is forbidden.</returns>
        public static bool IsForbiddenAddress(IPAddress address)
        {
            ArgumentNullException.ThrowIfNull(address);
            var ip = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
            byte[] bytes = ip.GetAddressBytes();
            if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                return bytes[0] == 0 || bytes[0] >= 224 || (bytes[0] == 169 && bytes[1] == 254);
            }

            if (ip.Equals(IPAddress.IPv6Any) || ip.IsIPv6Multicast || ip.IsIPv6LinkLocal)
            {
                return true;
            }

            var embedded = GetEmbeddedIPv4(ip);
            return embedded is not null && IsForbiddenAddress(embedded);
        }

        /// <summary>
        /// Extracts the IPv4 address an IPv6 address carries inside it, so a private or metadata IPv4 address cannot be reached by writing it in an IPv6 form that a translator or tunnel forwards:
        /// NAT64 (64:ff9b::/96), 6to4 (2002::/16, the address follows the prefix), IPv4-compatible (::/96) and IPv4-translated (::ffff:0:0:0/96). An IPv4-mapped address (::ffff:0:0/96) is handled
        /// by the callers through <see cref="IPAddress.MapToIPv4"/>. Teredo (2001::/32) carries an obfuscated address and is refused as a whole by <see cref="IsPublicAddress"/>.
        /// </summary>
        /// <param name="address">The address to look into.</param>
        /// <returns>The embedded IPv4 address, or null when the address is IPv4 or carries none of these forms.</returns>
        public static IPAddress? GetEmbeddedIPv4(IPAddress address)
        {
            ArgumentNullException.ThrowIfNull(address);
            if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6)
            {
                return null;
            }

            byte[] bytes = address.GetAddressBytes();
            bool zeroPrefix = bytes.Take(8).All(value => value == 0);
            bool nat64 = bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xff && bytes[3] == 0x9b && bytes.Skip(4).Take(8).All(value => value == 0);
            bool sixToFour = bytes[0] == 0x20 && bytes[1] == 0x02;
            bool translated = zeroPrefix && bytes[8] == 0xff && bytes[9] == 0xff && bytes[10] == 0 && bytes[11] == 0;
            bool compatible = zeroPrefix && bytes.Skip(8).Take(4).All(value => value == 0) && bytes.Skip(12).Any(value => value != 0) && !(bytes[12] == 0 && bytes[13] == 0 && bytes[14] == 0 && bytes[15] <= 1);
            if (sixToFour)
            {
                return new IPAddress(bytes.AsSpan(2, 4));
            }

            return nat64 || translated || compatible ? new IPAddress(bytes.AsSpan(12, 4)) : null;
        }

        /// <summary>
        /// Says whether an address is a public internet address: not forbidden (<see cref="IsForbiddenAddress"/>) and not loopback, private (10/8, 172.16/12, 192.168/16, fc00::/7), carrier-grade NAT
        /// (100.64/10), documentation, benchmarking, reserved or site-local. An IPv4 address written as IPv4-mapped IPv6 is judged as the IPv4 address; so is one embedded in a NAT64 (64:ff9b::/96),
        /// 6to4 (2002::/16), IPv4-compatible (::/96) or IPv4-translated address (<see cref="GetEmbeddedIPv4"/>), and a Teredo address (2001::/32) is refused outright.
        /// </summary>
        /// <param name="address">The address, for example one a host name resolved to.</param>
        /// <returns>True when a public provider may be called at this address.</returns>
        public static bool IsPublicAddress(IPAddress address)
        {
            ArgumentNullException.ThrowIfNull(address);
            if (IsForbiddenAddress(address))
            {
                return false;
            }

            var ip = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
            byte[] bytes = ip.GetAddressBytes();
            if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                bool nonPublic = bytes[0] == 10 || bytes[0] == 127
                    || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                    || (bytes[0] == 192 && bytes[1] == 168)
                    || (bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127)
                    || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 0)
                    || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 2)
                    || (bytes[0] == 198 && (bytes[1] == 18 || bytes[1] == 19))
                    || (bytes[0] == 198 && bytes[1] == 51 && bytes[2] == 100)
                    || (bytes[0] == 203 && bytes[1] == 0 && bytes[2] == 113);
                return !nonPublic;
            }

            bool teredo = bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x00 && bytes[3] == 0x00;
            bool nonPublicV6 = teredo || IPAddress.IsLoopback(ip) || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal || (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0d && bytes[3] == 0xb8);
            if (nonPublicV6)
            {
                return false;
            }

            var embedded = GetEmbeddedIPv4(ip);
            return embedded is null || IsPublicAddress(embedded);
        }
    }
}
