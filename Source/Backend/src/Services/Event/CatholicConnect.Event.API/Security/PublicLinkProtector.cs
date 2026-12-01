namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// Makes the short token the public event links carry instead of the event identifier (decision: encrypted, not the id). The token is 14 characters: the identifier masked with a key
    /// stream, then a 6-byte HMAC tag that rejects any altered or invented token. The keys derive from the JWTSetting signing key (a secret every environment already has: user secrets or
    /// the environment variable, never the code), so no new secret is added; the same event always gets the same link, so a shared link never changes.
    /// It lives in the API project because JWTSetting belongs to CatholicConnect.Core; the Application layer uses it through IPublicLinkProtector.
    /// </summary>
    public sealed class PublicLinkProtector: IPublicLinkProtector
    {
        private const int IdBytes = 4;
        private const int TagBytes = 6;
        private const int TokenLength = 14;
        private readonly byte[] _maskKey;
        private readonly byte[] _tagKey;

        /// <summary>
        /// Derives the mask key and the tag key from the signing key.
        /// </summary>
        /// <param name="options">The shared JWTSetting section.</param>
        public PublicLinkProtector(IOptions<JWTSetting> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            byte[] root = System.Text.Encoding.UTF8.GetBytes(options.Value.SecurityKey ?? string.Empty);
            _maskKey = System.Security.Cryptography.HMACSHA256.HashData(root, System.Text.Encoding.UTF8.GetBytes("CatholicConnect.Event.PublicLink.Mask"));
            _tagKey = System.Security.Cryptography.HMACSHA256.HashData(root, System.Text.Encoding.UTF8.GetBytes("CatholicConnect.Event.PublicLink.Tag"));
        }

        /// <summary>
        /// Makes the token of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the registration, sharing and invitation addresses of an event.
        /// Request Flow: InvitationService -> PublicLinkProtector.Protect().
        /// Validation Details: None.
        /// Business Logic: Masks the identifier with the key stream and appends the HMAC tag of the identifier; the result is Base64 URL text of TokenLength characters.
        /// Response Details: The token text.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The short, URL safe token.</returns>
        public string Protect(int eventId)
        {
            byte[] id = new byte[IdBytes];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(id, eventId);
            byte[] token = new byte[IdBytes + TagBytes];
            for (int i = 0; i < IdBytes; i++)
            {
                token[i] = (byte)(id[i] ^ _maskKey[i]);
            }

            Array.Copy(System.Security.Cryptography.HMACSHA256.HashData(_tagKey, id), 0, token, IdBytes, TagBytes);
            return Convert.ToBase64String(token).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>
        /// Reads the event identifier back from a token.
        /// </summary>
        /// <remarks>
        /// Purpose: Open the landing page of an event from its address.
        /// Request Flow: PublicEventService.ResolveLinkAsync() -> PublicLinkProtector.Unprotect().
        /// Validation Details: None.
        /// Business Logic: A token that is empty, of the wrong length, not Base64 URL or whose tag does not match answers null; the tag is compared in constant time.
        /// Response Details: The event identifier, or null when the token is not valid.
        /// </remarks>
        /// <param name="token">The token of the link.</param>
        /// <returns>The event identifier, or null.</returns>
        public int? Unprotect(string token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Trim().Length != TokenLength)
            {
                return null;
            }

            try
            {
                string padded = token.Trim().Replace('-', '+').Replace('_', '/') + "==";
                byte[] bytes = Convert.FromBase64String(padded);
                if (bytes.Length != IdBytes + TagBytes)
                {
                    return null;
                }

                byte[] id = new byte[IdBytes];
                for (int i = 0; i < IdBytes; i++)
                {
                    id[i] = (byte)(bytes[i] ^ _maskKey[i]);
                }

                byte[] expected = System.Security.Cryptography.HMACSHA256.HashData(_tagKey, id);
                if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(expected.AsSpan(0, TagBytes), bytes.AsSpan(IdBytes, TagBytes)))
                {
                    return null;
                }

                int eventId = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(id);
                return eventId > 0 ? eventId : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
