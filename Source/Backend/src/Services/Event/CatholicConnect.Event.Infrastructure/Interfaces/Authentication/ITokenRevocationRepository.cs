namespace CatholicConnect.Event.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Repository interface for the deny list of signed-out access tokens of the Event microservice (QA D68).
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_RevokedToken_Manage: put a token id on the list and ask whether a token id is on it.
    /// </summary>
    public interface ITokenRevocationRepository
    {
        #region GET Methods

        /// <summary>
        /// Asks whether a token was signed out.
        /// </summary>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <returns>True when the token id is on the deny list.</returns>
        Task<bool> IsRevokedAsync(string tokenId);

        /// <summary>
        /// Reads the time from which the tokens of a staff user are valid (QA D71).
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <returns>The cut-off (UTC), or null when the user never changed the password.</returns>
        Task<DateTime?> GetCutoffAsync(int userId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Puts a token on the deny list until it would have expired anyway.
        /// </summary>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <param name="expiresAtUtc">When the token would have expired (UTC); the row is dropped after that.</param>
        /// <returns>The procedure's result, 1 when the token is on the list.</returns>
        Task<int> RevokeAsync(string tokenId, DateTime expiresAtUtc);

        #endregion POST Methods
    }
}
