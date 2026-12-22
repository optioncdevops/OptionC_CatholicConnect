namespace CatholicConnect.JobPortal.Application.Services.Authentication
{
    /// <summary>
    /// The Job Portal sign-in (phase JP0, decisions JP-D1, JP-D2, JP-D7, JP-D8; JP11): what CFR proves (the CFR user) signs a person in, and only when the person
    /// has a live place in CFR (a diocese, a parish or a school); the account is re-read from the database on every request instead of being trusted from the
    /// token. There is no password sign-in (JP11, decision C-D2).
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
        /// Returns the active accounts of the signed-in person.
        /// </summary>
        /// <remarks>
        /// Purpose: Choose Your Account and the account switch of the header.
        /// Request Flow: AuthenticationController.GetAccounts() -> AuthenticationService.GetAccountsAsync() -> IAuthenticationRepository.GetAccountsSharingEmailAsync().
        /// Business Logic: The person is the CFR user of the token's account, read in the database; never a value from the request. Only a session opened by a
        /// CFR launch (SignInMethod claim) sees the other accounts; a token without the claim sees only its own account. No account answers UnAuthorized.
        /// Response Details: Success with "Data retrieved successfully." and the accounts, Poster roles first; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the list of AccountResult, or UnAuthorized when the account is no longer active.</returns>
        public async Task<ResultArgs> GetAccountsAsync()
        {
            var result = new ResultArgs();
            try
            {
                var accounts = (await repository.GetAccountsSharingEmailAsync(userContext.UserId)).FindAll(account => userContext.SignInMethod == (int)JobPortalSignInMethod.CfrLaunch || account.AccountId == userContext.UserId);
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

        /// <summary>
        /// Checks that the signed-in account is still an active Poster of a diocese, parish or school.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side role check of every poster action (PosterAccessFilter), so a Job Seeker token never reaches the job or employer actions.
        /// Request Flow: PosterAccessFilter.OnActionExecutionAsync() -> AuthenticationService.CheckPosterAccessAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Business Logic: The account is re-read from the database on every request (it re-checks the source account), never trusted from the token; the role must
        /// be DiocesePoster, ParishPoster or OrganizationPoster (a school), which the database gives only while the place holds a Job Portal licence. A refusal
        /// is logged as a warning.
        /// Response Details: Success; UnAuthorized with "Your account is no longer active..."; Forbidden with the poster-only message; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with Success, UnAuthorized for an account that is no longer active, or Forbidden for an account that is not a Poster.</returns>
        public async Task<ResultArgs> CheckPosterAccessAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = await repository.GetAccountByIdAsync(userContext.UserId);
                bool isPoster = account is not null && account.PortalRole is >= (int)JobPortalRole.DiocesePoster and <= (int)JobPortalRole.OrganizationPoster;
                if (account is not null && !isPoster)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.PosterAccessDenied, userContext.UserId, account.PortalRole);
                }

                (result.StatusCode, result.StatusMessage) = account is null
                    ? (ErrorCodes.UnAuthorized, JobPortalMessages.AccountInactive)
                    : isPoster ? (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully) : (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.AccessCheckFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks that the signed-in account is still an active Job Seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side role check of every seeker action (SeekerAccessFilter, phase JP3 decision D3-1), so a Poster token never reaches My Profile,
        /// My Résumés or Job Preferences.
        /// Request Flow: SeekerAccessFilter.OnActionExecutionAsync() -> AuthenticationService.CheckSeekerAccessAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Business Logic: The account is re-read from the database on every request (it re-checks the source account), never trusted from the token; the role must
        /// be JobSeeker. A refusal is logged as a warning. The procedures check the same again.
        /// Response Details: Success; UnAuthorized with "Your account is no longer active..."; Forbidden with "This page is for job seekers."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with Success, UnAuthorized for an account that is no longer active, or Forbidden for an account that is not a Job Seeker.</returns>
        public async Task<ResultArgs> CheckSeekerAccessAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = await repository.GetAccountByIdAsync(userContext.UserId);
                bool isSeeker = account?.PortalRole == (int)JobPortalRole.JobSeeker;
                if (account is not null && !isSeeker)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.SeekerAccessDenied, userContext.UserId, account.PortalRole);
                }

                (result.StatusCode, result.StatusMessage) = account is null
                    ? (ErrorCodes.UnAuthorized, JobPortalMessages.AccountInactive)
                    : isSeeker ? (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully) : (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.SeekerAccessCheckFailed, userContext.UserId);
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
        /// IAuthenticationRepository.SyncAccountsAsync().
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR exchanges the code for the CFR user (its id and e-mail); every account of that user, one per live CFR place (a diocese, a parish or
        /// a school), is inserted or refreshed in one procedure call, which also starts the session. The e-mail is never used to find an account. No account
        /// answers Forbidden (JP-D2: only people inside the ecosystem). The token is issued for the first account (Poster roles first), marked as a CFR launch
        /// session, and ends with the session; with several accounts RequiresChoice is set and the app shows Choose Your Account.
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
                if (exchange is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = JobPortalMessages.LaunchFailed;
                }
                else
                {
                    var accounts = await repository.SyncAccountsAsync(exchange.CfrUserId);
                    var token = accounts.Count == 0 ? null : tokenGenerator.CreateToken(accounts[0], JobPortalSignInMethod.CfrLaunch);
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
                        result.ResultData = new LaunchSignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, Account = account, Accounts = accounts, RequiresChoice = requiresChoice, CfrUserId = exchange.CfrUserId, CfrEmail = exchange.Email.Trim(), CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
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
        /// Issues a token for another account of the signed-in person.
        /// </summary>
        /// <remarks>
        /// Purpose: Choose Your Account (several accounts for one person, for example a parish staff member who is also a school parent).
        /// Request Flow: AuthenticationController.ChooseAccount() -> AuthenticationService.ChooseAccountAsync() -> IAuthenticationRepository.GetAccountsSharingEmailAsync().
        /// Validation Details: ChooseAccountDTOValidator ran before the action.
        /// Business Logic: The chosen account must be an active account of the same CFR user as the token's account, read in the database; any other id answers
        /// NotFound, so an account of another person is never reachable. A token without the CFR launch SignInMethod claim may choose only its own account, as
        /// GetAccountsAsync lists it. An inactive token account answers UnAuthorized. The new token keeps the end of the session (the last sign-in plus the token
        /// lifetime): switching never extends a session, and an ended session answers UnAuthorized.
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
                bool launchSession = userContext.SignInMethod == (int)JobPortalSignInMethod.CfrLaunch;
                var accounts = (await repository.GetAccountsSharingEmailAsync(userContext.UserId)).FindAll(account => launchSession || account.AccountId == userContext.UserId);
                var chosen = accounts.Find(account => account.AccountId == input.AccountId);
                var token = chosen is null ? null : tokenGenerator.CreateToken(chosen, JobPortalSignInMethod.CfrLaunch);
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
