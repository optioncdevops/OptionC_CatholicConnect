namespace CatholicConnect.JobPortal.Application.Services.Authentication
{
    /// <summary>
    /// The Job Portal sign-in (phase JP0, decisions JP-D1, JP-D2, JP-D7, JP-D8): only what CFR proves (the e-mail) signs a person in, and only when the e-mail
    /// belongs to an account of our system; the account is re-read from the database on every request instead of being trusted from the token.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, ICfrLaunchClient launchClient, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in account, re-read from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The app's session refresh: who is signed in, in which role and place, as the database says now.
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Business Logic: The account id is the UserId claim of the validated token (UserContextData); an account that is no longer active answers UnAuthorized.
        /// Response Details: Success with "Data retrieved successfully." and the AccountResult; UnAuthorized with "Your account is no longer active..."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the AccountResult, or UnAuthorized when the account is no longer active.</returns>
        public async Task<ResultArgs> GetSessionAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = await repository.GetAccountByIdAsync(userContext.UserId);
                if (account is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = JobPortalMessages.AccountInactive;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = account;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active accounts of the signed-in person's e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Choose Your Account and the account switch of the header.
        /// Request Flow: AuthenticationController.GetAccounts() -> AuthenticationService.GetAccountsAsync() -> IAuthenticationRepository.GetAccountsSharingEmailAsync().
        /// Business Logic: The e-mail is the one of the token's account, read in the database; never an e-mail from the request. No account answers UnAuthorized.
        /// Response Details: Success with "Data retrieved successfully." and the accounts, Poster roles first; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the list of AccountResult, or UnAuthorized when the account is no longer active.</returns>
        public async Task<ResultArgs> GetAccountsAsync()
        {
            var result = new ResultArgs();
            try
            {
                var accounts = await repository.GetAccountsSharingEmailAsync(userContext.UserId);
                if (accounts.Count == 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = JobPortalMessages.AccountInactive;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = accounts;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.GetAccountsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a person in from the CFR app hub with a one-time launch code.
        /// </summary>
        /// <remarks>
        /// Purpose: The only sign-in of Job Portal (JP-D1): the app receives the code at /sso/authorization and posts it here.
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> AuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync(),
        /// IAuthenticationRepository.GetOrganizationUsersAsync(), SyncAccountsAsync().
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR exchanges the code for the e-mail; the organization users of the e-mail are read from optionccom_ed and every account of the e-mail
        /// is inserted or refreshed in one procedure call, which also starts the session. An e-mail longer than AuthenticationLimits.EmailMaxLength or with a
        /// character outside ASCII is refused before any lookup (the database collation would match look-alike characters). No account answers Forbidden (JP-D2:
        /// only people inside the ecosystem). The token is issued for the first account (Poster roles first) and ends with the session; with several accounts
        /// RequiresChoice is set and the app shows Choose Your Account.
        /// Response Details: Success with "Signed in successfully." or "Choose the account to use in Job Portal." and a LaunchSignInResult; UnAuthorized (CFR
        /// refused the code, or no session could be started); Forbidden (no account); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The launch code.</param>
        /// <returns>ResultArgs with a LaunchSignInResult, or the refusal.</returns>
        public async Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var exchange = await launchClient.ExchangeCodeAsync(input.Code.Trim());
                string email = exchange?.Email.Trim() ?? string.Empty;
                if (exchange is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = JobPortalMessages.LaunchFailed;
                }
                else if (email.Length > AuthenticationLimits.EmailMaxLength || !Ascii.IsValid(email))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = JobPortalMessages.LaunchNoAccount;
                }
                else
                {
                    var organizationUsers = await repository.GetOrganizationUsersAsync(email);
                    var accounts = await repository.SyncAccountsAsync(email, CommonMethods.SerializeObject(organizationUsers));
                    var token = accounts.Count == 0 ? null : tokenGenerator.CreateToken(accounts[0]);
                    if (accounts.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = JobPortalMessages.LaunchNoAccount;
                    }
                    else if (token is null)
                    {
                        result.StatusCode = ErrorCodes.UnAuthorized;
                        result.StatusMessage = JobPortalMessages.SessionEnded;
                    }
                    else
                    {
                        var account = accounts[0];
                        bool requiresChoice = accounts.Count > 1;
                        AppLogger.LogInformation(logger, null, JobPortalLogMessages.LaunchSignedIn, account.AccountId, accounts.Count);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = requiresChoice ? JobPortalMessages.ChooseAccount : JobPortalMessages.SignedInSuccessfully;
                        result.ResultData = new LaunchSignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, Account = account, Accounts = accounts, RequiresChoice = requiresChoice, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                    }
                }

                if (result.StatusCode != ErrorCodes.Success)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.LaunchRefused, result.StatusCode);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.LaunchSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Issues a token for another account of the signed-in person's e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Choose Your Account (several accounts for one e-mail, for example a parishioner who is also an organization Admin).
        /// Request Flow: AuthenticationController.ChooseAccount() -> AuthenticationService.ChooseAccountAsync() -> IAuthenticationRepository.GetAccountsSharingEmailAsync().
        /// Validation Details: ChooseAccountDTOValidator ran before the action.
        /// Business Logic: The chosen account must be an active account with the same e-mail as the token's account, read in the database; any other id answers
        /// NotFound, so an account of another person is never reachable. An inactive token account answers UnAuthorized. The new token keeps the end of the
        /// session (the last CFR launch plus the token lifetime): switching never extends a session, and an ended session answers UnAuthorized.
        /// Response Details: Success with "Account changed successfully." and a SignInResult; UnAuthorized (account inactive, or "Your Job Portal session has
        /// ended..."); NotFound with "Account not found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account chosen.</param>
        /// <returns>ResultArgs with a SignInResult, or the refusal.</returns>
        public async Task<ResultArgs> ChooseAccountAsync(ChooseAccountDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var accounts = await repository.GetAccountsSharingEmailAsync(userContext.UserId);
                var chosen = accounts.Find(account => account.AccountId == input.AccountId);
                var token = chosen is null ? null : tokenGenerator.CreateToken(chosen);
                if (accounts.Count == 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = JobPortalMessages.AccountInactive;
                }
                else if (chosen is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = JobPortalMessages.AccountNotFound;
                }
                else if (token is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = JobPortalMessages.SessionEnded;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = JobPortalMessages.AccountChanged;
                    result.ResultData = new SignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, Account = chosen };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ChooseAccountFailed, userContext.UserId, input.AccountId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
