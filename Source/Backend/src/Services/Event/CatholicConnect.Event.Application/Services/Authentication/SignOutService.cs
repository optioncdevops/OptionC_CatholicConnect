namespace CatholicConnect.Event.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of ISignOutService for the Event microservice.
    /// Service Responsibility:
    /// - Puts the token of the request on the deny list (Event.RevokedToken) so a copy of it no longer works after Sign Out, and owns the ResultArgs.
    /// </summary>
    public class SignOutService(ITokenRevocationRepository repository, ICurrentToken currentToken, ILogger<SignOutService> logger): ISignOutService
    {
        #region POST Methods

        /// <summary>
        /// Ends the session of the current token.
        /// </summary>
        /// <remarks>
        /// Purpose: The server side of Sign Out for the Event portal and the participant site.
        /// Request Flow: SessionController.SignOut() -> SignOutService.SignOutAsync() -> ITokenRevocationRepository.RevokeAsync().
        /// Validation Details: The caller is authorized by the API; a token without an id (issued before the claim existed) cannot be listed and is answered as signed out.
        /// Business Logic: The token id and expiry come from ICurrentToken; the token stays on the deny list until it would have expired anyway.
        /// Repository Interaction: Calls ITokenRevocationRepository.RevokeAsync().
        /// Response Details: Success with "Signed out successfully."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome and no data.</returns>
        public async Task<ResultArgs> SignOutAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (currentToken.TokenId != string.Empty)
                {
                    await repository.RevokeAsync(currentToken.TokenId, currentToken.ExpiresAtUtc);
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = EventMessages.SignedOut;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SignOutFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
