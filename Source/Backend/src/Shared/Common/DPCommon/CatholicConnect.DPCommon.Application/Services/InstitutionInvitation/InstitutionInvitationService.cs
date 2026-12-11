namespace CatholicConnect.DPCommon.Application.Services.InstitutionInvitation
{
    /// <summary>
    /// Business-logic implementation of IInstitutionInvitationService for the DPCommon library (Institutions phase IN2).
    /// Service Responsibility:
    /// - Makes the invitation token (only its SHA-256 hash is stored) and the random first password, runs the invitation procedure through IInstitutionInvitationRepository,
    ///   mails the invitation through ISmtpMailService with the links of InstitutionPortalSetting, and logs identifiers only (never the e-mail, password or token).
    /// - Owns the ResultArgs answers of the owner-side revoke and replace of the Admin (security review, IN2); the owner scope is checked in SQL Server with the caller of
    ///   UserContextData.
    /// </summary>
    public class InstitutionInvitationService(IInstitutionInvitationRepository repository, ISmtpMailService mailService, IOptionsMonitor<InstitutionPortalSetting> options, UserContextData userContext, ILogger<InstitutionInvitationService> logger): IInstitutionInvitationService
    {
        #region POST Methods

        /// <summary>
        /// Creates or reuses the account of the institution's portal Admin, gives it the access and mails the invitation; never throws.
        /// </summary>
        /// <remarks>
        /// Purpose: The invitation of the first Admin named on the create form of an institution (decision IN8), right after the insert committed.
        /// Request Flow: InstitutionService.AddAsync() -> InstitutionInvitationService.InviteAdminAsync() -> IInstitutionInvitationRepository.InviteAsync() -> ISmtpMailService.
        /// Validation Details: The institution id comes from the insert, never from the request.
        /// Business Logic: A 32-byte token (valid 7 days) and a 20-character random password nobody knows; the procedure keeps an existing account of the e-mail (IN19: no
        /// token, the access mail with InstitutionPortal:SignInUrl) or creates one (the invitation with InstitutionPortal:SetPasswordUrl plus "token="). An empty URL setting,
        /// mail switched off or a failed send is logged and leaves the account and token in place (Forgot Password sends a new link). Any exception is logged and answered
        /// Failed, so the caller's "Saved Successfully." never changes.
        /// Service Interaction: Calls IInstitutionInvitationRepository.InviteAsync() and ISmtpMailService.SendMailAsync().
        /// Response Details: Invited, AccessGranted, NothingToInvite or Failed.
        /// </remarks>
        /// <param name="institutionId">The institution the insert has just created.</param>
        /// <returns>What happened.</returns>
        public async Task<InstitutionInvitationOutcome> InviteAdminAsync(int institutionId)
        {
            return await InviteStaffAsync(institutionId, null);
        }

        /// <summary>
        /// Creates or reuses the account of one staff row (or of the portal Admin when no staff row is given), gives it the access and mails the invitation; never throws.
        /// </summary>
        /// <remarks>
        /// Purpose: The invitation of the first Admin (InviteAdminAsync) and of a staff row whose Can Sign In is switched on or that the Import Staff confirm saved with Can Sign
        /// In (Institution portal, phase IN3, decision IN10).
        /// Request Flow: InviteAdminAsync() / StaffService / StaffImportService -> InstitutionInvitationService.InviteStaffAsync() -> IInstitutionInvitationRepository.InviteAsync() -> ISmtpMailService.
        /// Validation Details: The institution comes from the insert or the token and the staff row from a row the caller's procedure has just checked, never from the request alone.
        /// Business Logic: A 32-byte token (valid 7 days) and a 20-character random password nobody knows; the procedure (661 action 1, @StaffId) keeps an existing account of
        /// the e-mail (IN19: no token, the access mail with InstitutionPortal:SignInUrl) or creates one (the invitation with InstitutionPortal:SetPasswordUrl plus "token=").
        /// An empty URL setting, mail switched off or a failed send is logged and leaves the account and token in place (Forgot Password sends a new link). Any exception is
        /// logged and answered Failed.
        /// Service Interaction: Calls IInstitutionInvitationRepository.InviteAsync() and ISmtpMailService.SendMailAsync().
        /// Response Details: Invited, AccessGranted, NothingToInvite or Failed.
        /// </remarks>
        /// <param name="institutionId">The institution of the token or of the insert.</param>
        /// <param name="staffId">The staff row to invite, or null for the institution's portal Admin.</param>
        /// <returns>What happened.</returns>
        public async Task<InstitutionInvitationOutcome> InviteStaffAsync(int institutionId, int? staffId)
        {
            InstitutionInvitationOutcome outcome;
            try
            {
                string token = HashEncryption.CreateToken(InstitutionInvitationLimits.TokenByteLength);
                var input = new InstitutionInvitationDTO { InstitutionId = institutionId, StaffId = staffId, Password = CommonMethods.GenerateRandomPassword(InstitutionInvitationLimits.InvitePasswordLength), TokenHash = HashEncryption.Sha256Hex(token) };
                var invited = await repository.InviteAsync(input);
                if (invited is null)
                {
                    AppLogger.LogInformation(logger, null, DPCommonLogMessages.InstitutionInvitationNothingToDo, institutionId);
                    outcome = InstitutionInvitationOutcome.NothingToInvite;
                }
                else
                {
                    AppLogger.LogInformation(logger, null, DPCommonLogMessages.InstitutionInvitationCreated, invited.UserId, institutionId, invited.IsNewAccount);
                    outcome = invited.IsNewAccount ? InstitutionInvitationOutcome.Invited : InstitutionInvitationOutcome.AccessGranted;
                    var setting = options.CurrentValue;
                    string baseUrl = invited.IsNewAccount ? setting.SetPasswordUrl : setting.SignInUrl;
                    if (baseUrl.Length == 0)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.InstitutionPortalUrlMissing, invited.IsNewAccount ? nameof(InstitutionPortalSetting.SetPasswordUrl) : nameof(InstitutionPortalSetting.SignInUrl), invited.UserId);
                    }
                    else
                    {
                        try
                        {
                            string subject = invited.IsNewAccount ? MailContents.InstitutionInvitationSubject : MailContents.InstitutionAccessSubject;
                            string body = invited.IsNewAccount ? MailContents.InstitutionInvitation(invited.FirstName, invited.InstitutionName, baseUrl + (baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "token=" + token, InstitutionInvitationLimits.ExpiryDays) : MailContents.InstitutionAccessGranted(invited.FirstName, invited.InstitutionName, baseUrl);
                            bool sent = await mailService.SendMailAsync(subject, body, invited.Email);
                            if (!sent)
                            {
                                AppLogger.LogInformation(logger, null, DPCommonLogMessages.InstitutionInvitationMailNotSent, invited.UserId);
                            }
                        }
                        catch (Exception mailException)
                        {
                            AppLogger.LogError(logger, mailException, DPCommonLogMessages.InstitutionInvitationMailFailed, invited.UserId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.InstitutionInvitationFailed, institutionId);
                outcome = InstitutionInvitationOutcome.Failed;
            }

            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Revokes the Institution portal access of the current Admin(s), or of one staff row, of an institution the signed-in user's portal owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revoke Access action of the Administrators tab (security review, IN2: an adopted account must not keep the portal for ever).
        /// Request Flow: InstitutionController.RevokeInstitutionAdministrator() -> InstitutionInvitationService.RevokeAdminAsync() -> IInstitutionInvitationRepository.RevokeAsync().
        /// Validation Details: InstitutionAdministratorRevokeDTOValidator ran before the action; the request must carry a user of a diocese or a congregation.
        /// Business Logic: The procedure checks the owner rule of dbo.usp_Institution_Manage with the caller of the token and, in one transaction, switches the login off, uses the
        /// unused password tokens, clears the staff link and clears HasInstitutionPortalAccess of an account with no active login left. A positive count is "Access Revoked
        /// Successfully."; -12 nothing to revoke is Conflict; 0 and -3 are mapped by InstitutionService.MapRefusal (NotFound, Forbidden).
        /// Service Interaction: Calls IInstitutionInvitationRepository.RevokeAsync().
        /// Response Details: Success with "Access Revoked Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The institution and the optional staff row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RevokeAdminAsync(InstitutionAdministratorRevokeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int revoked = await repository.RevokeAsync(input);
                    if (revoked > 0)
                    {
                        AppLogger.LogInformation(logger, null, DPCommonLogMessages.InstitutionAdminRevokedLog, userContext.UserId, revoked, input.InstitutionId);
                    }

                    (result.StatusCode, result.StatusMessage) = revoked > 0 ? (ErrorCodes.Success, DPCommonMessages.InstitutionAdminRevoked) : InstitutionService.MapRefusal((InstitutionOutcome)revoked);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.RevokeInstitutionAdministratorFailed, input.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Names a new Admin of an institution the signed-in user's portal owns: the current Admin loses the access and is ended, the new one is added and invited.
        /// </summary>
        /// <remarks>
        /// Purpose: The Replace Admin action of the Administrators tab (security review, IN2), with the same three fields as the Admin of the Add Institution form.
        /// Request Flow: InstitutionController.ReplaceInstitutionAdministrator() -> InstitutionInvitationService.ReplaceAdminAsync() -> IInstitutionInvitationRepository.ReplaceAsync()
        /// -> InviteAdminAsync().
        /// Validation Details: InstitutionAdministratorReplaceDTOValidator ran before the action; the request must carry a user of a diocese or a congregation.
        /// Business Logic: One transaction in the procedure (owner rule, revoke and end the current Admin rows, add the new Admin row); after it commits the new row is invited
        /// exactly as after a create (InviteAdminAsync never throws and never changes the answer: a failed mail is logged and Forgot Password sends a new link). -9 closed
        /// institution and -13 the person already holds the role are Conflict, -10 is BadRequest; 0 and -3 are mapped by InstitutionService.MapRefusal.
        /// Service Interaction: Calls IInstitutionInvitationRepository.ReplaceAsync() and InviteAdminAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The institution and the new Admin.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReplaceAdminAsync(InstitutionAdministratorReplaceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int staffId = await repository.ReplaceAsync(input);
                    if (staffId > 0)
                    {
                        var invitation = await InviteAdminAsync(input.InstitutionId);
                        AppLogger.LogInformation(logger, null, DPCommonLogMessages.InstitutionAdminReplacedLog, userContext.UserId, staffId, input.InstitutionId, invitation);
                    }

                    var outcome = (InstitutionOutcome)staffId;
                    (result.StatusCode, result.StatusMessage) = staffId > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : outcome == InstitutionOutcome.CloseStateInvalid ? (ErrorCodes.Conflict, DPCommonMessages.InstitutionAdminInstitutionClosed) : outcome == InstitutionOutcome.AdminNameMissing ? (ErrorCodes.BadRequest, DPCommonMessages.InstitutionAdminRequired) : InstitutionService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.ReplaceInstitutionAdministratorFailed, input.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
