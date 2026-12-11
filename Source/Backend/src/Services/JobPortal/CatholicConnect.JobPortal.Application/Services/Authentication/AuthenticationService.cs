namespace CatholicConnect.JobPortal.Application.Services.Authentication
{
    /// <summary>
    /// The Job Portal sign-in (phase JP0, decisions JP-D1, JP-D2, JP-D7, JP-D8): what CFR proves (the e-mail), or the password of the parish site (phase JP0b,
    /// dbo.UserDetails), signs a person in, and only when the e-mail belongs to an account of our system; the account is re-read from the database on every
    /// request instead of being trusted from the token. Also the forgot / reset password of the parish-site password (phase JP0b).
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, ICfrLaunchClient launchClient, ISmtpMailService mailService, IOptions<PasswordResetSetting> resetOptions, IHostEnvironment environment, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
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
        /// Business Logic: The e-mail is the one of the token's account, read in the database; never an e-mail from the request. Only a session opened by a CFR
        /// launch (SignInMethod claim) sees the other accounts of the e-mail; a password session, or a token without the claim, sees only its own account,
        /// because a password proves only its own dbo.UserDetails user (security review of JP0b). No account answers UnAuthorized.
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
        /// Checks that the signed-in account is still an active Poster of a diocese, parish or organization.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side role check of every poster action (PosterAccessFilter), so a Job Seeker token never reaches the job or employer actions.
        /// Request Flow: PosterAccessFilter.OnActionExecutionAsync() -> AuthenticationService.CheckPosterAccessAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Business Logic: The account is re-read from the database on every request (it re-checks the source account), never trusted from the token; the role must
        /// be DiocesePoster, ParishPoster or OrganizationPoster. A refusal is logged as a warning.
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
        /// IAuthenticationRepository.GetOrganizationUsersAsync(), SyncAccountsAsync().
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR exchanges the code for the e-mail; the organization users of the e-mail are read from optionccom_ed and every account of the e-mail
        /// is inserted or refreshed in one procedure call, which also starts the session. An e-mail longer than AuthenticationLimits.EmailMaxLength or with a
        /// character outside ASCII is refused before any lookup (the database collation would match look-alike characters). No account answers Forbidden (JP-D2:
        /// only people inside the ecosystem). The token is issued for the first account (Poster roles first), marked as a CFR launch session, and ends with the
        /// session; with several accounts RequiresChoice is set and the app shows Choose Your Account.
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
        /// NotFound, so an account of another person is never reachable. A password session (or a token without the SignInMethod claim) may choose only its own
        /// account, as GetAccountsAsync lists it (security review of JP0b). An inactive token account answers UnAuthorized. The new token keeps the end of the
        /// session (the last sign-in plus the token lifetime) and the sign-in method: switching never extends a session or widens it, and an ended session
        /// answers UnAuthorized.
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
                var token = chosen is null ? null : tokenGenerator.CreateToken(chosen, launchSession ? JobPortalSignInMethod.CfrLaunch : JobPortalSignInMethod.Password);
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

        /// <summary>
        /// Signs a person in with the e-mail and the password of the parish site.
        /// </summary>
        /// <remarks>
        /// Purpose: The password sign-in next to the CFR launch (phase JP0b, owner decision JP-Q7).
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.CheckPasswordAsync(),
        /// SyncPasswordAccountAsync().
        /// Validation Details: PasswordSignInDTOValidator ran before the action.
        /// Business Logic: An e-mail with a character outside ASCII is refused before any lookup (the collation would match look-alike characters), as the launch
        /// does. The procedure checks the password of the live dbo.UserDetails user of the e-mail and keeps the lockout (SignInLimits). A matching password proves
        /// only that dbo.UserDetails user, not the e-mail (an administrator can type any e-mail into a user row), so only that user's own account is refreshed and
        /// signed in (usp_Account_PasswordSignIn, script 702): never the parishioner or organization accounts of the e-mail, and the token is marked as a password session
        /// so Choose Your Account cannot reach them either (security review of JP0b). Every refusal (wrong password, unknown e-mail, a user with no Job Portal
        /// account) answers the same text, so the page never tells which e-mails exist; the e-mail and the password are never logged.
        /// Response Details: Success with "Signed in successfully." and a PasswordSignInResult with the one account; UnAuthorized with "The e-mail or password is
        /// incorrect.", "Too many attempts. Try again in 15 minutes." (SignInLimits.LockMinutes) or the session-ended text; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>ResultArgs with a PasswordSignInResult, or the refusal.</returns>
        public async Task<ResultArgs> SignInAsync(PasswordSignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = JobPortalMessages.SignInFailed };
            try
            {
                string email = input.Email.Trim();
                var check = Ascii.IsValid(email) ? await repository.CheckPasswordAsync(new PasswordSignInDTO { Email = email, Password = input.Password }) : new PasswordCheckResult { Outcome = (int)PasswordSignInOutcome.Refused };
                var outcome = (PasswordSignInOutcome)check.Outcome;
                var account = outcome == PasswordSignInOutcome.Matched && check.UserId is int userId ? await repository.SyncPasswordAccountAsync(userId) : null;
                var token = account is null ? null : tokenGenerator.CreateToken(account, JobPortalSignInMethod.Password);
                if (outcome == PasswordSignInOutcome.Locked)
                {
                    result.StatusMessage = string.Format(CultureInfo.InvariantCulture, JobPortalMessages.SignInLocked, SignInLimits.LockMinutes);
                }
                else if (account is not null && token is null)
                {
                    result.StatusMessage = JobPortalMessages.SessionEnded;
                }
                else if (account is not null && token is not null)
                {
                    AppLogger.LogInformation(logger, null, JobPortalLogMessages.PasswordSignedIn, account.AccountId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = JobPortalMessages.SignedInSuccessfully;
                    result.ResultData = new PasswordSignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, Account = account, Accounts = [account], RequiresChoice = false };
                }

                if (result.StatusCode != ErrorCodes.Success)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.PasswordSignInRefused, (int)outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.PasswordSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Starts a password reset for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Forgot Password page (phase JP0b).
        /// Request Flow: AuthenticationController.ForgotPassword() -> AuthenticationService.ForgotPasswordAsync() -> IAuthenticationRepository.CreateResetTokenAsync() -> ISmtpMailService.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Makes a 32-byte random token and stores only its SHA-256 hash; when the e-mail belongs to a live dbo.UserDetails user under its request
        /// limit, mails the link PasswordReset:ResetUrl plus "#token=" through the shared mail service (the token is in the fragment, so it never reaches a server
        /// log, a proxy or a Referer). A mail that is off or fails is logged and does not change the answer; in Development only, the link of a mail that was not
        /// sent is written to the log so the flow can be tried while mail is off (as Donor). The same neutral text in every case, and every answer waits until
        /// PasswordResetLimits.MinimumAnswerMilliseconds have passed, so neither the text nor the time says which e-mails exist (security review of JP0b). An
        /// e-mail outside ASCII creates nothing.
        /// Repository Interaction: Calls IAuthenticationRepository.CreateResetTokenAsync().
        /// Response Details: Success with "If the e-mail belongs to an account with a password, a reset link has been sent."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail.</param>
        /// <returns>ResultArgs with the neutral answer.</returns>
        public async Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            var answerTime = Stopwatch.StartNew();
            try
            {
                string email = input.Email.Trim();
                string token = HashEncryption.CreateToken(PasswordResetLimits.TokenByteLength);
                var user = Ascii.IsValid(email) ? await repository.CreateResetTokenAsync(email, HashEncryption.Sha256Hex(token)) : null;
                string baseUrl = resetOptions.Value.ResetUrl;
                if (user is not null && baseUrl.Length == 0)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.PasswordResetUrlMissing);
                }
                else if (user is not null)
                {
                    string link = baseUrl + "#token=" + token;
                    bool sent = false;
                    try
                    {
                        sent = await mailService.SendMailAsync(MailContents.PasswordResetSubjectFor(JobPortalMailContents.ProductName), MailContents.PasswordResetLink(user.FirstName, link, PasswordResetLimits.ExpiryMinutes, JobPortalMailContents.ProductName), user.Email);
                        if (!sent)
                        {
                            AppLogger.LogInformation(logger, null, JobPortalLogMessages.PasswordResetMailNotSent, user.UserId);
                        }
                    }
                    catch (Exception mailException)
                    {
                        AppLogger.LogError(logger, mailException, JobPortalLogMessages.PasswordResetMailFailed, user.UserId);
                    }

                    if (!sent && environment.IsDevelopment())
                    {
                        AppLogger.LogInformation(logger, null, JobPortalLogMessages.PasswordResetLinkDevelopment, user.UserId, link);
                    }
                }

                var wait = TimeSpan.FromMilliseconds(PasswordResetLimits.MinimumAnswerMilliseconds) - answerTime.Elapsed;
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait);
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = JobPortalMessages.ForgotPasswordNeutral;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ForgotPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets a new password with a reset token.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password page (phase JP0b). The password is the one of the parish site: the reset changes it there too.
        /// Request Flow: AuthenticationController.ResetPassword() -> AuthenticationService.ResetPasswordAsync() -> IAuthenticationRepository.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator ran before the action (the parish site's password rule).
        /// Business Logic: The token is hashed here; the procedure consumes it and replaces the password in one transaction, so a token works once even under two
        /// concurrent calls, and removes the lockout of the e-mail. No row changed means an unknown, used or expired token (logged without the token).
        /// Repository Interaction: Calls IAuthenticationRepository.ResetPasswordAsync().
        /// Response Details: Success with "Your password has been reset. Sign in with the new password."; UnprocessableEntity with "The reset link is invalid or
        /// has expired."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int rows = await repository.ResetPasswordAsync(HashEncryption.Sha256Hex(input.Token.Trim()), input.NewPassword);
                if (rows > 0)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = JobPortalMessages.PasswordResetSuccessful;
                }
                else
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.ResetTokenRefused);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = JobPortalMessages.ResetLinkInvalid;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ResetPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
