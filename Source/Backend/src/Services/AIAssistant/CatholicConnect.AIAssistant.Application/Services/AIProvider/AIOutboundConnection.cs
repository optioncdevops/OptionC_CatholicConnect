namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// The outbound connection guard of the provider HttpClient (server-side request forgery, OWASP API7): the HttpClient connects only to the addresses that pass
    /// OutboundUrlPolicy.IsPublicAddress, tested at the moment of the connection (so a host name that changes its answer between the check and the call cannot reach an internal address),
    /// and never follows a redirect. Used by the host when it registers the HttpClient of the provider adapters.
    /// </summary>
    public static class AIOutboundConnection
    {
        /// <summary>
        /// Creates the HTTP handler of the provider HttpClient: no redirects and the public-address connect callback.
        /// </summary>
        /// <returns>The handler.</returns>
        public static SocketsHttpHandler CreateHandler()
        {
            return new SocketsHttpHandler { AllowAutoRedirect = false, ConnectCallback = ConnectPublicOnlyAsync };
        }

        /// <summary>
        /// Opens a TCP connection to a host only when every address it resolves to is a public address.
        /// </summary>
        /// <param name="context">The host and port to connect to.</param>
        /// <param name="cancellationToken">The cancellation token of the request.</param>
        /// <returns>The connected stream.</returns>
        /// <exception cref="HttpRequestException">The host resolves to no address, or to an address that is not public.</exception>
        public static async ValueTask<Stream> ConnectPublicOnlyAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(context);
            var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
            if (addresses.Length == 0 || addresses.Any(address => !OutboundUrlPolicy.IsPublicAddress(address)))
            {
                throw new HttpRequestException(AIKeyTestMessages.UrlRefused);
            }

            var socket = new System.Net.Sockets.Socket(System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
                return new System.Net.Sockets.NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    }
}
