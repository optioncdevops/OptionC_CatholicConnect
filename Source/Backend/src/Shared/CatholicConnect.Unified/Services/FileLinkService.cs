namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Signs file links with ASP.NET Core Data Protection (a time-limited protector with its own purpose), so no key is kept in configuration: the token holds the relative path and
    /// its expiry, encrypted and authenticated, and is URL-safe. The keys are the host's Data Protection keys: hosts behind a load balancer must share them.
    /// </summary>
    /// <param name="provider">The Data Protection provider of the host.</param>
    public class FileLinkService(IDataProtectionProvider provider): IFileLinkService
    {
        /// <summary>How long a link works, in minutes.</summary>
        public const int LifetimeMinutes = 5;

        /// <summary>The Data Protection purpose of file links (a token made for another purpose is refused).</summary>
        public const string Purpose = "CatholicConnect.FileLink";

        /// <summary>The path, on the service host, under which linked files are served.</summary>
        public const string RequestPath = "/files";

        /// <summary>The query name that carries the token.</summary>
        public const string TokenQueryName = "token";
        private readonly ITimeLimitedDataProtector _protector = provider.CreateProtector(Purpose).ToTimeLimitedDataProtector();

        /// <summary>
        /// Writes a relative file path the way links carry it: forward slashes, no slash at either end.
        /// </summary>
        /// <param name="relativeFilePath">The path, with either slash.</param>
        /// <returns>The path with forward slashes; empty for null or blank input.</returns>
        public static string ToLinkPath(string? relativeFilePath)
        {
            return (relativeFilePath ?? string.Empty).Replace('\\', '/').Trim().Trim('/');
        }

        /// <summary>
        /// Creates a link to one file that works for LifetimeMinutes; call it only after the caller's right to the file has been checked.
        /// </summary>
        /// <param name="relativeFilePath">The path of the file relative to Doc_BasePath (either slash).</param>
        /// <returns>The relative path with forward slashes, the signed token and its expiry (UTC).</returns>
        public FileLinkResult CreateLink(string relativeFilePath)
        {
            string path = ToLinkPath(relativeFilePath);
            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(LifetimeMinutes);
            return new FileLinkResult { RelativePath = path, Token = _protector.Protect(path, expiresAt), ExpiresAt = expiresAt.UtcDateTime };
        }

        /// <summary>
        /// Reads the relative path a token was created for; a token that was changed, made for another purpose or key, or has expired is refused.
        /// </summary>
        /// <param name="token">The token from the link.</param>
        /// <returns>The relative path with forward slashes, or null when the token is missing, changed or expired.</returns>
        public string? ReadLink(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            try
            {
                return _protector.Unprotect(token);
            }
            catch (CryptographicException)
            {
                return null;
            }
        }
    }
}
