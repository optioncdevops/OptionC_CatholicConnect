namespace CatholicConnect.Parish.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of ICfrLaunchService for the Parish microservice.
    /// Service Responsibility:
    /// - Exchanges the launch code with CFR through ICfrLaunchClient, finds the account through IAuthenticationRepository, issues the token through IJwtTokenGenerator and owns every ResultArgs.
    /// </summary>
    public class CfrLaunchService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, ICfrLaunchClient launchClient, IOptions<CfrLaunchRedirectSetting> redirectOptions, ILogger<CfrLaunchService> logger): ICfrLaunchService
    {
        #region POST Methods

        /// <summary>
        /// Signs a Parish user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page (/sso/authorization?code=...).
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> CfrLaunchService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync() and IAuthenticationRepository.
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR proves only the e-mail (it also sends its user id, the user token and this product's id; none of them names a parish). Everything else is decided here from the account: it is the live account with that e-mail that may use the Parish portal (portal flag set, no password) and that is the only one with that e-mail (NotFound when there is none or several), Forbidden when it is disabled or locked, the same checks as the password sign-in. The role and the menu come from the account, never from CFR. A CFR launch is not tied to a parish id.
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
                if (CfrLaunchConstants.ToEntityType(input.EntityType) == CfrLaunchEntityType.Diocese)
                {
                    string dioceseAppUrl = redirectOptions.Value.DioceseAppUrl;
                    if (dioceseAppUrl.Length == 0)
                    {
                        throw new InvalidOperationException(DPCommonMessages.CfrLaunchNotConfigured);
                    }

                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishMessages.SignedInSuccessfully;
                    result.ResultData = new LaunchSignInResult { RedirectUrl = $"{dioceseAppUrl}{CfrLaunchConstants.LaunchPagePath}?{CfrLaunchConstants.CodeQueryName}={Uri.EscapeDataString(input.Code.Trim())}&{CfrLaunchConstants.EntityTypeQueryName}={CfrLaunchConstants.DioceseText}" };
                    return result;
                }

                var exchange = await launchClient.ExchangeCodeAsync(input.Code.Trim());
                if (exchange is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ParishMessages.LaunchFailed;
                }
                else
                {
                    string email = exchange.Email.Trim();
                    if (email.Length > AuthenticationLimits.EmailMaxLength)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ParishMessages.LaunchAccountNotFound;
                    }
                    else
                    {
                        int userId = await repository.FindLaunchUserIdAsync(email);
                        var lookup = userId > 0 ? await repository.GetAccountByIdAsync(userId, (int)DefaultNumber.Zero, (int)DefaultNumber.Zero) : new AccountLookupResult();
                        var account = lookup.Account;
                        if (account is null)
                        {
                            result.StatusCode = ErrorCodes.NotFound;
                            result.StatusMessage = ParishMessages.LaunchAccountNotFound;
                        }
                        else if (account.IsUnderAge)
                        {
                            result.StatusCode = ErrorCodes.Forbidden;
                            result.StatusMessage = ParishMessages.AccountUnderAge;
                        }
                        else if (!account.IsActive)
                        {
                            result.StatusCode = ErrorCodes.Forbidden;
                            result.StatusMessage = ParishMessages.AccountDisabled;
                        }
                        else if (account.IsLocked)
                        {
                            result.StatusCode = ErrorCodes.Forbidden;
                            result.StatusMessage = ParishMessages.AccountLocked;
                        }
                        else
                        {
                            var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                            var token = tokenGenerator.CreateToken(user);
                            AppLogger.LogInformation(logger, null, ParishLogMessages.LaunchSignedIn, user.UserId, account.ParishId);
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = ParishMessages.SignedInSuccessfully;
                            result.ResultData = new LaunchSignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                        }
                    }
                }

                if (result.StatusCode != ErrorCodes.Success)
                {
                    AppLogger.LogWarning(logger, null, ParishLogMessages.LaunchRefused, result.StatusCode);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.LaunchSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
