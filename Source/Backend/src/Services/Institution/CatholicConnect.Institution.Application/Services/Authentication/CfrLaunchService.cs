namespace CatholicConnect.Institution.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of ICfrLaunchService for the Institution microservice (Institutions phase IN2, decision IN19).
    /// Service Responsibility:
    /// - Exchanges the launch code with CFR through ICfrLaunchClient (the DPCommon client), finds the account by the proved e-mail through IAuthenticationRepository, starts the
    ///   session through IAuthenticationService.StartSessionAsync (the same account and institution rules as the password sign-in) and adds the CFR App Switcher values.
    /// </summary>
    public class CfrLaunchService(IAuthenticationRepository repository, IAuthenticationService authenticationService, ICfrLaunchClient launchClient, ILogger<CfrLaunchService> logger): ICfrLaunchService
    {
        #region POST Methods

        /// <summary>
        /// Signs an Institution portal account in from a CFR launch.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page of the institution app (/sso/authorization?code=...&amp;entityType=...&amp;entityId=...).
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> CfrLaunchService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync(),
        /// IAuthenticationRepository.FindLaunchUserIdAsync(), IAuthenticationService.StartSessionAsync().
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR proves only the e-mail; the account is the one live Institution portal account with it (none: NotFound). The institution is the launch's EntityId
        /// (the institution clicked in the CFR hub): the account must hold an active row for it (else Forbidden). Without EntityId one institution goes straight in and several
        /// answer the choice token. The role and the menu come from the database, never from CFR.
        /// Repository Interaction: Calls IAuthenticationRepository.FindLaunchUserIdAsync(); IAuthenticationService.StartSessionAsync() reads the rest.
        /// Response Details: Success with a LaunchSignInResult; UnAuthorized (code refused); NotFound; Forbidden; InternalServerError (logged, also when CFR is not configured).
        /// </remarks>
        /// <param name="input">The one-time launch code, the entity-type hint and the institution of the launch.</param>
        /// <returns>ResultArgs containing a LaunchSignInResult.</returns>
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
                    result.StatusMessage = InstitutionMessages.LaunchFailed;
                }
                else
                {
                    string email = exchange.Email.Trim();
                    int userId = email.Length > AuthenticationLimits.EmailMaxLength ? (int)DefaultNumber.Zero : await repository.FindLaunchUserIdAsync(email);
                    if (userId <= 0)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = InstitutionMessages.LaunchAccountNotFound;
                    }
                    else
                    {
                        var session = await authenticationService.StartSessionAsync(new SessionStartDTO { UserId = userId, InstitutionId = input.EntityId ?? (int)DefaultNumber.Zero });
                        if (session.StatusCode == ErrorCodes.Success && session.ResultData is SignInResult signIn)
                        {
                            result.StatusCode = session.StatusCode;
                            result.StatusMessage = session.StatusMessage;
                            result.ResultData = new LaunchSignInResult
                            {
                                Token = signIn.Token,
                                ExpiresAt = signIn.ExpiresAt,
                                RequiresInstitutionChoice = signIn.RequiresInstitutionChoice,
                                Institutions = signIn.Institutions,
                                User = signIn.User,
                                Roles = signIn.Roles,
                                Menu = signIn.Menu,
                                CfrUserId = exchange.CfrUserId,
                                CfrEmail = email,
                                CfrLaunchToken = exchange.Token,
                                CfrProductId = exchange.ProductId
                            };
                        }
                        else
                        {
                            result = session;
                        }
                    }
                }

                if (result.StatusCode != ErrorCodes.Success)
                {
                    AppLogger.LogWarning(logger, null, InstitutionLogMessages.LaunchRefused, result.StatusCode);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.LaunchSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
