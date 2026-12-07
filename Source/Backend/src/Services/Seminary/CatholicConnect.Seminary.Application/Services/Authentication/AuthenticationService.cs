namespace CatholicConnect.Seminary.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the Seminary microservice (the Seminary Portal, module 1).
    /// Service Responsibility:
    /// - Acts on the password check made in SQL Server, issues Seminary Portal tokens through IJwtTokenGenerator, checks the account, the membership and the right fresh on every
    ///   guarded action and owns every ResultArgs.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region Mapping

        /// <summary>
        /// Builds the session user of an account in a seminary: the identity, the entered seminary, the role names and the permission groups.
        /// </summary>
        /// <remarks>
        /// Purpose: One shape for the sign-in, the seminary choice and the session refresh (and the claims of the token).
        /// Business Logic: No membership gives SeminaryId 0 and no role; a staff membership lists Admin, Formator and Faculty as held, and the Administration and Formation Decisions
        /// groups only for an Admin; a seminarian membership is the role Seminarian.
        /// </remarks>
        /// <param name="account">The account.</param>
        /// <param name="membership">The membership in the entered seminary, or null before a choice.</param>
        /// <returns>The session user.</returns>
        public static SessionUserResult ToSessionUser(AccountBaseResult account, MembershipAccessResult? membership)
        {
            ArgumentNullException.ThrowIfNull(account);
            var user = new SessionUserResult { UserId = account.UserId, FirstName = account.FirstName, LastName = account.LastName, Email = account.Email };
            if (membership is null)
            {
                return user;
            }

            user.SeminaryId = membership.SeminaryId;
            user.SeminaryName = membership.SeminaryName;
            user.PortalRole = membership.PortalRole;
            user.StaffId = membership.StaffId ?? 0;
            user.SeminarianId = membership.SeminarianId ?? 0;
            user.HasConfidentialDocuments = membership.HasConfidentialDocuments;
            if (membership.PortalRole == (int)SeminaryPortalRole.Seminarian)
            {
                user.RoleNames.Add(SeminaryMessages.SeminarianRoleName);
                return user;
            }

            if (membership.IsAdmin)
            {
                user.RoleNames.Add(SeminaryMessages.AdminRoleName);
            }

            if (membership.IsFormator)
            {
                user.RoleNames.Add(SeminaryMessages.FormatorRoleName);
            }

            if (membership.IsFaculty)
            {
                user.RoleNames.Add(SeminaryMessages.FacultyRoleName);
            }

            if (membership.IsAdmin && membership.HasAdministration)
            {
                user.PermissionGroups.Add(SeminaryMessages.AdministrationGroupName);
            }

            if (membership.IsAdmin && membership.HasFormationDecisions)
            {
                user.PermissionGroups.Add(SeminaryMessages.FormationDecisionsGroupName);
            }

            return user;
        }

        #endregion Mapping

        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in person: the user in the entered seminary, its menu and the seminaries the person may enter.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the app refresh its user and menu after a reload.
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository.
        /// Validation Details: The request must carry a Seminary Portal token (UserContextData.UserId greater than 0).
        /// Business Logic: A missing, inactive or locked account answers UnAuthorized. Without an entered seminary the session has no menu and NeedsChoice is true; with one, the
        /// membership is read fresh and must still be the token's (staff or seminarian row), otherwise UnAuthorized with "Your Access Has Changed. Please Sign In Again.".
        /// Repository Interaction: Calls GetAccountByIdAsync, GetMembershipsAsync, GetAccessAsync and GetMenuAsync.
        /// Response Details: Success with "Data Retrieved Successfully." and a SessionResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a SessionResult.</returns>
        public async Task<ResultArgs> GetSessionAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var seminaries = await repository.GetMembershipsAsync(account.UserId);
                var membership = userContext.SeminaryId > 0 ? await repository.GetAccessAsync(account.UserId, userContext.SeminaryId, null) : null;
                if (userContext.SeminaryId > 0 && (membership is null || (membership.StaffId ?? 0) != userContext.StaffId || (membership.SeminarianId ?? 0) != userContext.SeminarianId))
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.SessionOutdated, userContext.UserId, userContext.SeminaryId);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = SeminaryMessages.SessionOutdated;
                    return result;
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = new SessionResult { User = ToSessionUser(account, membership), Menu = membership is null ? [] : await repository.GetMenuAsync(account.UserId, membership.SeminaryId), Seminaries = seminaries, NeedsChoice = membership is null };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the seminaries the signed-in person may enter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: AuthenticationController.GetMySeminaries() -> AuthenticationService.GetMySeminariesAsync() -> IAuthenticationRepository.
        /// Validation Details: The request must carry a Seminary Portal token.
        /// Business Logic: A missing, inactive or locked account answers UnAuthorized.
        /// Repository Interaction: Calls GetAccountByIdAsync and GetMembershipsAsync.
        /// Response Details: Success with "Data Retrieved Successfully." and the seminaries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the seminaries.</returns>
        public async Task<ResultArgs> GetMySeminariesAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = await repository.GetMembershipsAsync(account.UserId);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks, fresh from the database, that the signed-in person may run an action of a feature in the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action (FeatureAccessFilter), backend-api-standards 0.21: the account, the membership and the right
        /// are re-read on every request.
        /// Request Flow: FeatureAccessFilter -> AuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccountByIdAsync(), GetAccessAsync().
        /// Validation Details: The request must carry a Seminary Portal token.
        /// Business Logic: A missing, inactive or locked account answers UnAuthorized; no entered seminary answers Forbidden "Please Choose A Seminary First."; a membership that
        /// is gone or differs from the token's (staff row, seminarian row, role) answers UnAuthorized "Your Access Has Changed. Please Sign In Again."; then Read/Write allows
        /// everything, Read Only allows an action that does not change data, Deny refuses with Forbidden; an action of a permission group also needs an Admin holding that group
        /// (Forbidden with the group's message). Refusals are logged as warnings.
        /// Repository Interaction: Calls GetAccountByIdAsync and GetAccessAsync.
        /// Response Details: Success; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="access">The feature, whether the action changes data and the permission group it needs.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access)
        {
            ArgumentNullException.ThrowIfNull(access);
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                if (userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = SeminaryMessages.ChooseSeminaryFirst;
                    return result;
                }

                var membership = await repository.GetAccessAsync(account.UserId, userContext.SeminaryId, (int)access.Feature);
                if (membership is null || membership.PortalRole != userContext.PortalRole || (membership.StaffId ?? 0) != userContext.StaffId || (membership.SeminarianId ?? 0) != userContext.SeminarianId)
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.SessionOutdated, userContext.UserId, userContext.SeminaryId);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = SeminaryMessages.SessionOutdated;
                    return result;
                }

                var right = (AccessRight)membership.AccessRight;
                if (right != AccessRight.ReadWrite && (access.RequiresWrite || right != AccessRight.ReadOnly))
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.FeatureDenied, userContext.UserId, (int)access.Feature, userContext.SeminaryId, access.RequiresWrite);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                    return result;
                }

                bool groupHeld = access.Group switch
                {
                    PermissionGroup.Administration => membership.IsAdmin && membership.HasAdministration,
                    PermissionGroup.FormationDecisions => membership.IsAdmin && membership.HasFormationDecisions,
                    PermissionGroup.None => true,
                    _ => false
                };
                if (!groupHeld)
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.GroupDenied, userContext.UserId, (int)access.Group, userContext.SeminaryId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = access.Group == PermissionGroup.Administration ? SeminaryMessages.AdministrationGroupRequired : SeminaryMessages.FormationDecisionsGroupRequired;
                    return result;
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AccessCheckFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a person in to the Seminary Portal and issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in page.
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail and a wrong password both answer UnAuthorized with "Email Or Password Is Incorrect."; only after a correct password is an inactive,
        /// locked or unlinked account told so (Forbidden). Linked to one seminary: the person enters it at once (its menu, a Sign In row in its audit log). Linked to two or more:
        /// a token without a seminary, no menu and NeedsChoice, so the app shows Choose Seminary.
        /// Repository Interaction: Calls GetAccountByEmailAsync, GetMembershipsAsync, GetAccessAsync, GetMenuAsync and RecordSignInAsync.
        /// Response Details: Success with "Signed In Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged, the password never is).
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        public async Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var account = await repository.GetAccountByEmailAsync(input.Email.Trim(), input.Password);
                if (account is null || !account.PasswordMatches)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = SeminaryMessages.SignInFailed;
                    return result;
                }

                if (!account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = account.IsLocked ? SeminaryMessages.AccountLocked : SeminaryMessages.AccountDisabled;
                    return result;
                }

                var seminaries = account.MembershipCount > 0 ? await repository.GetMembershipsAsync(account.UserId) : [];
                if (seminaries.Count == 0)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = SeminaryMessages.NoSeminaryAccess;
                    return result;
                }

                var membership = seminaries.Count == 1 ? await repository.GetAccessAsync(account.UserId, seminaries[0].SeminaryId, null) : null;
                var menu = membership is null ? [] : await repository.GetMenuAsync(account.UserId, membership.SeminaryId);
                if (membership is not null)
                {
                    await repository.RecordSignInAsync(account.UserId, membership.SeminaryId);
                }

                var user = ToSessionUser(account, membership);
                var token = tokenGenerator.CreateToken(user);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = SeminaryMessages.SignedIn;
                result.ResultData = new SignInResult { User = user, Menu = menu, Seminaries = seminaries, NeedsChoice = membership is null, Token = token.Token, ExpiresAt = token.ExpiresAt };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Enters (or switches to) one of the signed-in person's seminaries and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: AuthenticationController.ChooseSeminary() -> AuthenticationService.ChooseSeminaryAsync() -> IAuthenticationRepository.
        /// Validation Details: ChooseSeminaryDTOValidator ran before the action (SeminaryId greater than 0).
        /// Business Logic: A missing, inactive or locked account answers UnAuthorized; the membership in the asked seminary is read from the database (never trusted from the
        /// client): none answers Forbidden "You Are Not Linked To This Seminary.". The entry is written to the seminary's audit log.
        /// Repository Interaction: Calls GetAccountByIdAsync, GetAccessAsync, GetMembershipsAsync, GetMenuAsync and RecordSignInAsync.
        /// Response Details: Success with "Seminary Changed Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminary to enter.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        public async Task<ResultArgs> ChooseSeminaryAsync(ChooseSeminaryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var membership = await repository.GetAccessAsync(account.UserId, input.SeminaryId, null);
                if (membership is null)
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.SeminaryRefused, account.UserId, input.SeminaryId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = SeminaryMessages.NotLinkedToSeminary;
                    return result;
                }

                var seminaries = await repository.GetMembershipsAsync(account.UserId);
                var menu = await repository.GetMenuAsync(account.UserId, membership.SeminaryId);
                await repository.RecordSignInAsync(account.UserId, membership.SeminaryId);
                var user = ToSessionUser(account, membership);
                var token = tokenGenerator.CreateToken(user);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = SeminaryMessages.SeminaryChanged;
                result.ResultData = new SignInResult { User = user, Menu = menu, Seminaries = seminaries, NeedsChoice = false, Token = token.Token, ExpiresAt = token.ExpiresAt };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.ChooseSeminaryFailed, input.SeminaryId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
