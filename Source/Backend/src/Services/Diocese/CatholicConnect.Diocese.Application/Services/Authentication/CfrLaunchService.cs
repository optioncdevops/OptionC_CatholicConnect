namespace CatholicConnect.Diocese.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of ICfrLaunchService for the Diocese microservice.
    /// Service Responsibility:
    /// - Exchanges the launch code with CFR through ICfrLaunchClient, finds the account through IAuthenticationRepository, issues the token through IJwtTokenGenerator and owns every ResultArgs.
    /// </summary>
    public class CfrLaunchService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, ICfrLaunchClient launchClient, ILogger<CfrLaunchService> logger): ICfrLaunchService
    {
        #region POST Methods

        /// <summary>
        /// Signs a Diocese user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page (/sso/authorization?code=...).
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> CfrLaunchService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync() and IAuthenticationRepository.
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR proves only the e-mail (it also sends its user id, the user token and this product's id; none of them names a diocese). Everything else is decided here from the account: it is the live account with that e-mail that may use the Diocese portal (portal flag set, no password) and that is the only one with that e-mail (NotFound when there is none or several), Forbidden when it is disabled or locked, the same checks as the password sign-in. The role and the menu come from the account, never from CFR. A CFR launch is not tied to a diocese id.
        /// Repository Interaction: Calls IAuthenticationRepository.FindLaunchUserIdAsync() and GetAccountByIdAsync().
        /// Response Details: Success with "Signed In Successfully." and a LaunchSignInResult; UnAuthorized; Forbidden; NotFound; InternalServerError (logged, also when CFR launch is not configured).
        /// </remarks>
        /// <param name="input">The one-time launch code and the optional entity-type hint.</param>
        /// <returns>ResultArgs containing the session, the token and the CFR App Switcher values.</returns>
        public async Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var exchange = await launchClient.ExchangeCodeAsync(input.Code.Trim());
                if (exchange is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = DioceseMessages.LaunchFailed;
                }
                else
                {
                    string email = exchange.Email.Trim();
                    if (email.Length > AuthenticationLimits.EmailMaxLength)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = DioceseMessages.LaunchAccountNotFound;
                    }
                    else
                    {
                        int userId = await repository.FindLaunchUserIdAsync(email);
                        var lookup = userId > 0 ? await repository.GetAccountByIdAsync(userId, (int)DefaultNumber.Zero) : new AccountLookupResult();
                        var account = lookup.Account;
                        if (account is null)
                        {
                            result.StatusCode = ErrorCodes.NotFound;
                            result.StatusMessage = DioceseMessages.LaunchAccountNotFound;
                        }
                        else if (!account.IsActive)
                        {
                            result.StatusCode = ErrorCodes.Forbidden;
                            result.StatusMessage = DioceseMessages.AccountDisabled;
                        }
                        else if (account.IsLocked)
                        {
                            result.StatusCode = ErrorCodes.Forbidden;
                            result.StatusMessage = DioceseMessages.AccountLocked;
                        }
                        else
                        {
                            var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                            var token = tokenGenerator.CreateToken(user);
                            AppLogger.LogInformation(logger, null, DioceseLogMessages.LaunchSignedIn, user.UserId, account.DioceseId);
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = DioceseMessages.SignedInSuccessfully;
                            result.ResultData = new LaunchSignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                        }
                    }
                }

                if (result.StatusCode != ErrorCodes.Success)
                {
                    AppLogger.LogWarning(logger, null, DioceseLogMessages.LaunchRefused, result.StatusCode);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.LaunchSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
