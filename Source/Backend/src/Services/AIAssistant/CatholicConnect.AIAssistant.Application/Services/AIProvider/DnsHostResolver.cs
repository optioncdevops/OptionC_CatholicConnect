namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// Resolves a host name with the system DNS so the adapter can test every address before it connects.
    /// </summary>
    public class DnsHostResolver: IAIHostResolver
    {
        /// <summary>
        /// Resolves a host name with Dns.GetHostAddressesAsync.
        /// </summary>
        /// <param name="host">The host name or address text.</param>
        /// <returns>Every address of the host; empty when it does not resolve.</returns>
        public async Task<IReadOnlyList<IPAddress>> ResolveAsync(string host)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(host);
            try
            {
                return await Dns.GetHostAddressesAsync(host);
            }
            catch (System.Net.Sockets.SocketException)
            {
                return [];
            }
        }
    }
}
