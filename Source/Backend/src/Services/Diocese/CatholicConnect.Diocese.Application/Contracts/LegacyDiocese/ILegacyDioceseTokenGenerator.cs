namespace CatholicConnect.Diocese.Application.Contracts.LegacyDiocese
{
    /// <summary>
    /// Signs the short-lived tokens the Diocese service presents to the legacy OptionC Diocese API on behalf of a diocese (owner decision O9:
    /// a shared signing key instead of a legacy password). The token never leaves the server.
    /// </summary>
    public interface ILegacyDioceseTokenGenerator
    {
        /// <summary>
        /// Creates a legacy token for one legacy diocese and user.
        /// </summary>
        /// <param name="link">The legacy identity of the diocese.</param>
        /// <returns>The signed token text.</returns>
        /// <exception cref="InvalidOperationException">LegacyDioceseApi:SigningKey is empty.</exception>
        string CreateToken(LegacyDioceseLinkResult link);
    }
}
