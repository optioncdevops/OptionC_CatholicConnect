namespace CatholicConnect.Parish.Application.Contracts.Authentication
{
    /// <summary>
    /// Service contract of Sign Out for the Parish portal users: the token of the request is put on the deny list.
    /// </summary>
    public interface ISignOutService
    {
        #region POST Methods

        /// <summary>
        /// Ends the session of the current token: from now on the Parish API refuses it with 401.
        /// </summary>
        /// <remarks>
        /// Purpose: The server side of Sign Out.
        /// Request Flow: SessionController.EndSession() -> ISignOutService.SignOutAsync() -> ITokenRevocationRepository.RevokeAsync().
        /// Validation Details: The API has validated the token.
        /// Business Logic: The token id stays on the deny list until the token would have expired.
        /// Repository Interaction: Calls ITokenRevocationRepository.RevokeAsync().
        /// Response Details: Success with "Signed Out Successfully."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome and no data.</returns>
        Task<ResultArgs> SignOutAsync();

        #endregion POST Methods
    }
}
