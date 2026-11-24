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
        /// Business Logic: CFR proves the e-mail and the parish the person chose by exchanging the one-time code; the browser sends neither. The kind of entity CFR names is the authority: only a parish is accepted (Forbidden with LaunchEntityRequired for an organization or nothing, LaunchEntityMismatch for a Diocese), and CFR must know this product's id of it (Forbidden with LaunchEntityNotLinked). The account is the live account with that e-mail whose ParishId is that id and whose portal flag is set (no password); NotFound when there is none, Forbidden when it is disabled or locked. Identity is by ids, never by name. A launch the URL names as a diocese is answered with the address of the Diocese app before the code is spent (the CFR link opens the Parish app first).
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
                    var entityType = CfrLaunchConstants.ToEntityType(exchange.EntityType);
                    string email = exchange.Email.Trim();
                    if (entityType != CfrLaunchEntityType.Parish)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = entityType == CfrLaunchEntityType.Diocese ? ParishMessages.LaunchEntityMismatch : ParishMessages.LaunchEntityRequired;
                    }
                    else if (exchange.ProductEntityId is not > 0 || email.Length > AuthenticationLimits.EmailMaxLength)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.LaunchEntityNotLinked;
                    }
                    else
                    {
                        int userId = await repository.FindLaunchUserIdAsync(email, exchange.ProductEntityId.Value);
                        var lookup = userId > 0 ? await repository.GetAccountByIdAsync(userId, (int)DefaultNumber.Zero) : new AccountLookupResult();
                        var account = lookup.Account;
                        if (account is null || account.ParishId != exchange.ProductEntityId.Value)
                        {
                            result.StatusCode = ErrorCodes.NotFound;
                            result.StatusMessage = ParishMessages.LaunchAccountNotFound;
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
                            AppLogger.LogInformation(logger, null, ParishLogMessages.LaunchSignedIn, user.UserId, exchange.ProductEntityId.Value);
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
