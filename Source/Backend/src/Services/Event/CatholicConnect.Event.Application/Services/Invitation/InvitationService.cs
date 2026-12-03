namespace CatholicConnect.Event.Application.Services.Invitation
{
    /// <summary>
    /// Business-logic implementation of IInvitationService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Marketing and Send Invitations pages, builds the share links from EventPortal:PublicBaseUrl, stores an invitation
    ///   before handing its mails to the shared mail service (sending stays off until SMTPMailConfig:SendMailFlag is 1, decision EV8) and records what was sent; the
    ///   parish and the user are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class InvitationService(IInvitationRepository repository, ISmtpMailService mailService, IOptions<EventPortalSetting> portal, IPublicLinkProtector linkProtector, UserContextData userContext, ILogger<InvitationService> logger): IInvitationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the invitation recipients of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the invitation history of the Send Invitations page (the legacy "Invitation already sent to" box).
        /// Request Flow: InvitationController.GetInvitations() -> InvitationService.GetInvitationListAsync() -> IInvitationRepository.GetInvitationListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No record found.".
        /// Repository Interaction: Calls IInvitationRepository.GetInvitationListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInvitationListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var page = await repository.GetInvitationListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetInvitationsFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the share links of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Marketing page: the registration link (copy to the clipboard), the Facebook and Twitter share links and the invitation landing link.
        /// Request Flow: InvitationController.GetShareLinks() -> InvitationService.GetShareLinksAsync() -> IInvitationRepository.GetShareHeaderAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound; the links are built from EventPortal:PublicBaseUrl (EventMailContents formats, the
        /// registration address and the event name escaped for the share links); an empty setting is a configuration fault: logged, InternalServerError.
        /// Repository Interaction: Calls IInvitationRepository.GetShareHeaderAsync().
        /// Response Details: Success with "Data retrieved successfully." and a ShareLinksResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the links.</returns>
        public async Task<ResultArgs> GetShareLinksAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var header = await repository.GetShareHeaderAsync(eventId);
                    string baseUrl = portal.Value.PublicBaseUrl.TrimEnd('/');
                    if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else if (baseUrl.Length == 0)
                    {
                        AppLogger.LogError(logger, null, EventLogMessages.EventPortalUrlMissing, eventId);
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.InternalServerError;
                    }
                    else
                    {
                        string registrationUrl = string.Format(CultureInfo.InvariantCulture, EventMailContents.RegistrationUrl, baseUrl, linkProtector.Protect(eventId));
                        result.ResultData = new ShareLinksResult
                        {
                            EventName = header.EventName,
                            IsCompleted = header.IsCompleted,
                            RegistrationUrl = registrationUrl,
                            InvitationUrl = string.Format(CultureInfo.InvariantCulture, EventMailContents.InvitationUrl, baseUrl, linkProtector.Protect(eventId)),
                            FacebookUrl = string.Format(CultureInfo.InvariantCulture, EventMailContents.FacebookShareUrl, Uri.EscapeDataString(registrationUrl)),
                            TwitterUrl = string.Format(CultureInfo.InvariantCulture, EventMailContents.TwitterShareUrl, Uri.EscapeDataString(registrationUrl), Uri.EscapeDataString(header.EventName))
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetShareLinksFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an invitation of an event and sends its mails through the shared mail service.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send Invitation button (the legacy mail-sent-invitations and save-send-invitations in one call).
        /// Request Flow: InvitationController.SendInvitation() -> InvitationService.SendInvitationAsync() -> IInvitationRepository.AddInvitationAsync(), ISmtpMailService.SendMailAsync()
        /// per recipient, IInvitationRepository.MarkInvitationSentAsync().
        /// Validation Details: InvitationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty EventPortal:PublicBaseUrl is a configuration fault (nothing is stored). The invitation is stored first with every recipient Not
        /// Sent (NotFound for an event of another parish, Conflict for a Completed event (-6) or a recipient already invited (-1)); then one mail per recipient (the
        /// message HTML-encoded, the landing link of the event appended, EventMailContents.InvitationBody) is handed to the shared mail service, which sends nothing and
        /// answers false while mail sending is off; the recipients it sent are marked Sent. A mail that was not sent is logged, never an error.
        /// Repository Interaction: Calls IInvitationRepository.AddInvitationAsync() and, when a mail was sent, MarkInvitationSentAsync().
        /// Response Details: Created with an InvitationSendResult and "Sent successfully." (all sent), "The invitation is saved but some mails were not sent." or
        /// "The invitation is saved but the mails were not sent."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The invitation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SendInvitationAsync(int eventId, InvitationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                string baseUrl = portal.Value.PublicBaseUrl.TrimEnd('/');
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (baseUrl.Length == 0)
                {
                    AppLogger.LogError(logger, null, EventLogMessages.EventPortalUrlMissing, eventId);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.InternalServerError;
                }
                else
                {
                    var saved = await repository.AddInvitationAsync(eventId, input);
                    if (saved.Result > 0)
                    {
                        List<string> recipients = [.. input.Recipients.Select(email => email.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)];
                        string link = string.Format(CultureInfo.InvariantCulture, EventMailContents.InvitationUrl, baseUrl, linkProtector.Protect(eventId));
                        string body = string.Format(CultureInfo.InvariantCulture, EventMailContents.InvitationBody, WebUtility.HtmlEncode(input.Message ?? string.Empty).Replace("\n", "<br />", StringComparison.Ordinal), WebUtility.HtmlEncode(link));
                        List<string> sent = [];
                        foreach (string email in recipients)
                        {
                            if (await mailService.SendMailAsync(input.Subject.Trim(), body, email))
                            {
                                sent.Add(email);
                            }
                        }

                        if (sent.Count > 0)
                        {
                            await repository.MarkInvitationSentAsync(eventId, saved.Result, sent);
                        }

                        if (sent.Count < recipients.Count)
                        {
                            AppLogger.LogWarning(logger, null, EventLogMessages.InvitationMailNotSent, saved.Result, eventId, recipients.Count - sent.Count, recipients.Count);
                        }

                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = sent.Count == recipients.Count ? EventMessages.InvitationSent : sent.Count == 0 ? EventMessages.InvitationNotSent : EventMessages.InvitationPartlySent;
                        result.ResultData = new InvitationSendResult { InvitationId = saved.Result, RecipientCount = recipients.Count, SentCount = sent.Count };
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)saved.Result switch
                        {
                            TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            TicketingSaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.InvitationRecipientExists),
                            TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                            TicketingSaveStatus.LookupInvalid or TicketingSaveStatus.DateInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.ModuleDisabled or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.Done or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SendInvitationFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
