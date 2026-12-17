namespace CatholicConnect.Parish.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Repository interface for the deny list of signed-out access tokens of the Parish microservice (Parish.RevokedToken).
    /// Repository Responsibility:
    /// - Declares the Parish.usp_RevokedToken_Manage calls used by Sign Out and by the token check of every signed-in request.
    /// </summary>
    public interface ITokenRevocationRepository
    {
        #region GET Methods

        /// <summary>
        /// Asks whether a token was signed out.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse a copy of a token after its user signed out.
        /// Request Flow: JwtBearerEvents.OnTokenValidated -> ITokenRevocationRepository.IsRevokedAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure looks the id up in the table.
        /// Repository Interaction: Runs StoredProcedure.RevokedTokenManage with ActionId Two and @Jti.
        /// Response Details: True when the token is on the list.
        /// </remarks>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <returns>True when the token was signed out.</returns>
        Task<bool> IsRevokedAsync(string tokenId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Puts a token on the deny list until it would have expired.
        /// </summary>
        /// <remarks>
        /// Purpose: The server side of Sign Out.
        /// Request Flow: ISignOutService.SignOutAsync() -> ITokenRevocationRepository.RevokeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure stores the id once (a second sign-out changes nothing) and removes the ids whose token has expired.
        /// Repository Interaction: Runs StoredProcedure.RevokedTokenManage with ActionId One, @Jti and @ExpiresAtUtc.
        /// Response Details: The number the procedure answers.
        /// </remarks>
        /// <param name="tokenId">The jti claim of the token.</param>
        /// <param name="expiresAtUtc">The expiry time of the token (UTC).</param>
        /// <returns>The number the procedure answers.</returns>
        Task<int> RevokeAsync(string tokenId, DateTime expiresAtUtc);

        #endregion POST Methods
    }
}
