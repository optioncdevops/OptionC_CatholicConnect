namespace CatholicConnect.Donor.Application.Services.EventShare
{
    /// <summary>
    /// Business-logic implementation of IEventShareService for the Donor microservice.
    /// Service Responsibility:
    /// - Creates share links as opaque random tokens (32 bytes from RandomNumberGenerator, URL-safe Base64) and hands only their SHA-256 hash to the
    ///   repository (the legacy deterministic AES of each id with a passphrase in the source, defect 1, is gone; no id is in a link).
    /// - E-mail shares create one link per address; mail is off, so the service logs that it would send (the count and the user only: never an
    ///   address or a token) and answers a catalogue message.
    /// - Group shares, the group picker and Shared Events; the anonymous resolve (one generic answer for any link that is not valid) and the
    ///   accept (the referral and the automatic join, owner decision 2026-11-17). The Donor service has no rate limiter yet (sign-in has none), so
    ///   the anonymous resolve is not rate limited (LOG.md).
    /// </summary>
    public class EventShareService(IEventShareRepository repository, UserContextData userContext, ILogger<EventShareService> logger): IEventShareService
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's joined groups of the event's organisation where the event is not shared yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The group picker of Share Via Group (legacy GetGroupsByEvent: the donor from the browser, a read through the save procedure,
        /// only the caller's own earlier shares hidden, defects 9, 10 and 12).
        /// Request Flow: EventShareController.GetGroups() -> EventShareService.GetGroupsAsync() -> IEventShareRepository.GetGroupsAsync().
        /// Validation Details: EventShareKeyDTOValidator ran before the action.
        /// Business Logic: No row (the event is not a fund-raising, not-deleted, not-suspended event of the caller's organisations) -> NotFound
        /// "No Record Found.".
        /// Repository Interaction: Calls IEventShareRepository.GetGroupsAsync() (Donor.usp_EventShare_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the ShareGroupPickerResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the picker.</returns>
        public async Task<ResultArgs> GetGroupsAsync(EventShareKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var picker = await repository.GetGroupsAsync(key);
                result.ResultData = picker;
                result.StatusCode = picker is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = picker is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetSharedEventsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the shares in the caller's joined, subscribed groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The Shared Events tab of Group Details (legacy GetSharedEventsByGroup: the donor from the browser, deleted and not fund-raising
        /// events listed, client paging, defects 9, 13 and 26).
        /// Request Flow: EventShareController.GetGroupSharedEvents() -> EventShareService.GetGroupSharedEventsAsync() -> IEventShareRepository.GetGroupSharedEventsAsync().
        /// Validation Details: GroupSharedEventQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IEventShareRepository.GetGroupSharedEventsAsync() (Donor.usp_EventShare_Manage ActionId 6).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the optional group.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetGroupSharedEventsAsync(GroupSharedEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetGroupSharedEventsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetSharedEventsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a share link of an event for Facebook or Twitter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Facebook and Twitter rows of the share panel (legacy GetEncryptedLink: an anonymous service that encrypted any posted ids,
        /// then a success toast 8 seconds later whatever happened, defects 1, 2 and 25).
        /// Request Flow: EventShareController.CreateLink() -> EventShareService.CreateLinkAsync() -> IEventShareRepository.CreateLinksAsync().
        /// Validation Details: ShareLinkDTOValidator ran before the action (channel 1 or 2).
        /// Business Logic: A token of EventShareLimits.TokenByteLength random bytes as URL-safe Base64; its SHA-256 hash is stored with the event,
        /// the event's organisation, the caller and the channel. Outcome Done -> Created "Share Link Created Successfully." with the token (the
        /// browser builds /share/{token} and opens the provider's share page); NotFound (an event the caller may not share) -> NotFound "No
        /// Record Found."; NotGlobal -> UnprocessableEntity "This Event Can Only Be Shared In Groups."; any other code -> InternalServerError
        /// "Failed To Save Record.". The token is never logged.
        /// Repository Interaction: Calls IEventShareRepository.CreateLinksAsync() (Donor.usp_EventShare_Manage ActionId 1).
        /// Response Details: ResultArgs with the ShareLinkResult on Done, else no data.
        /// </remarks>
        /// <param name="input">The event and the channel.</param>
        /// <returns>ResultArgs with the link.</returns>
        public async Task<ResultArgs> CreateLinkAsync(ShareLinkDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                string token = CommonMethods.ToBase64Url(Convert.ToBase64String(RandomNumberGenerator.GetBytes(EventShareLimits.TokenByteLength)));
                var saved = await repository.CreateLinksAsync(new ShareLinkSaveDTO { EventId = input.EventId, Channel = input.Channel, Links = [new ShareLinkRowDTO { TokenHash = HashEncryption.Sha256Hex(token) }] });
                var outcome = (EventShareOutcome)saved.Outcome;
                if (outcome == EventShareOutcome.Done)
                {
                    result.ResultData = new ShareLinkResult { EventId = input.EventId, Channel = input.Channel, Token = token };
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = DonorMessages.ShareLinkCreated;
                }
                else if (outcome == EventShareOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (outcome == EventShareOutcome.NotGlobal)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.ShareNotGlobal;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ShareEventFailed, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Shares an event by e-mail: one link per address; mail is off.
        /// </summary>
        /// <remarks>
        /// Purpose: Share Via Email of a donor and Invite Donors of an Admin (legacy ShareEventsToEmail: an anonymous mail relay with unencoded HTML
        /// that answered the last send only; the event-share prototype whose Invite did nothing, defects 2 and 22).
        /// Request Flow: EventShareController.ShareByEmail() -> EventShareService.ShareByEmailAsync() -> IEventShareRepository.CreateLinksAsync().
        /// Validation Details: ShareEmailDTOValidator ran before the action (1 to 10 distinct valid addresses, content 1 to 100 characters).
        /// Business Logic: One token per address (channel 3), each stored as its hash with the recipient. Outcome Done -> Created "Share Saved.
        /// Mail Is Off, So No Email Was Sent." and a log line with the number of messages and the user (never an address or a token); NotFound
        /// -> NotFound "No Record Found."; NotGlobal (a donor, an event that only allows group sharing) -> UnprocessableEntity "This Event Can
        /// Only Be Shared In Groups."; any other code -> InternalServerError "Failed To Save Record.". The Admin's own event is not limited by
        /// its global share switch (the procedure decides by the token's role).
        /// Repository Interaction: Calls IEventShareRepository.CreateLinksAsync() (Donor.usp_EventShare_Manage ActionId 1).
        /// Response Details: ResultArgs with the ShareLinkSaveResult on Done, else no data.
        /// </remarks>
        /// <param name="input">The event, the addresses and the content.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ShareByEmailAsync(ShareEmailDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var save = new ShareLinkSaveDTO { EventId = input.EventId, Channel = EventShareLimits.ChannelEmail };
                foreach (string email in input.Emails)
                {
                    string token = CommonMethods.ToBase64Url(Convert.ToBase64String(RandomNumberGenerator.GetBytes(EventShareLimits.TokenByteLength)));
                    save.Links.Add(new ShareLinkRowDTO { TokenHash = HashEncryption.Sha256Hex(token), RecipientEmail = email.Trim() });
                }

                var saved = await repository.CreateLinksAsync(save);
                var outcome = (EventShareOutcome)saved.Outcome;
                if (outcome == EventShareOutcome.Done)
                {
                    AppLogger.LogInformation(logger, null, DonorLogMessages.ShareMailNotSent, saved.LinkCount, userContext.UserId);
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = DonorMessages.ShareMailOff;
                }
                else if (outcome == EventShareOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (outcome == EventShareOutcome.NotGlobal)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.ShareNotGlobal;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ShareEventFailed, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Shares an event in groups of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Share Via Group (legacy SaveSharedEventsViaGroup 2: no membership, organisation or status check, a NullReference on a missing
        /// list, defect 12).
        /// Request Flow: EventShareController.ShareToGroups() -> EventShareService.ShareToGroupsAsync() -> IEventShareRepository.ShareToGroupsAsync().
        /// Validation Details: ShareGroupsDTOValidator ran before the action (1 to 50 distinct groups, description at most 500).
        /// Business Logic: Outcome Done with at least one group shared now -> Created "Event Shared Successfully."; Done with every group shared
        /// already -> Success "This Event Is Already Shared In The Selected Groups." (one share per event and group, legacy); NotFound (the event
        /// is not the caller's to share, or a group is not a joined group of the caller in the event's organisation; nothing saved) -> NotFound
        /// "No Record Found."; any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls IEventShareRepository.ShareToGroupsAsync() (Donor.usp_EventShare_Manage ActionId 5).
        /// Response Details: ResultArgs with the ShareGroupsSaveResult on Done, else no data.
        /// </remarks>
        /// <param name="input">The event, the groups and the description.</param>
        /// <returns>ResultArgs with the rows.</returns>
        public async Task<ResultArgs> ShareToGroupsAsync(ShareGroupsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.ShareToGroupsAsync(input);
                var outcome = (EventShareOutcome)saved.Outcome;
                if (outcome == EventShareOutcome.Done)
                {
                    bool anyShared = saved.Rows.Exists(row => row.IsShared);
                    result.ResultData = saved;
                    result.StatusCode = anyShared ? ErrorCodes.Created : ErrorCodes.Success;
                    result.StatusMessage = anyShared ? DonorMessages.ShareGroupsDone : DonorMessages.ShareGroupsAlreadyShared;
                }
                else if (outcome == EventShareOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ShareEventFailed, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Resolves a link to the event and organisation names (anonymous).
        /// </summary>
        /// <remarks>
        /// Purpose: The share landing before sign-in (legacy Login/Index decrypted the ids of the link; a decryption error became 0 silently).
        /// Request Flow: EventShareController.Resolve() -> EventShareService.ResolveAsync() -> IEventShareRepository.ResolveAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action (not empty, at most 64 characters).
        /// Business Logic: The SHA-256 hash of the token is looked up; an unknown, malformed or no longer valid link (event deleted, not
        /// fund-raising or suspended, licence ended, sharer no longer a member) answers NotFound "This Link Is Not Valid Or Has Expired." in every
        /// case, so a link cannot be probed. Only the two names are answered.
        /// Repository Interaction: Calls IEventShareRepository.ResolveAsync() (Donor.usp_EventShare_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with the ShareResolveResult; NotFound; InternalServerError (logged without the token).
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the names.</returns>
        public async Task<ResultArgs> ResolveAsync(ShareTokenDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var names = await repository.ResolveAsync(HashEncryption.Sha256Hex(input.Token.Trim()));
                result.ResultData = names;
                result.StatusCode = names is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = names is null ? DonorMessages.ShareLinkInvalid : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ResolveShareFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Accepts a link: records the referral and joins the event's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The share landing after sign-in or sign-up (legacy Donor.DonorRegister for new e-mails only and the anonymous
        /// save-eventshare-treeview; existing users were turned away, defects 3 to 7; owner decision 2026-11-17: everyone joins).
        /// Request Flow: EventShareController.Accept() -> EventShareService.AcceptAsync() -> IEventShareRepository.AcceptAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action.
        /// Business Logic: Outcome Done -> Success "Invitation Accepted Successfully." (the referral row when the caller is not the sharer and has
        /// none for the event; the caller an accepted, subscribed Donor of the event's organisation); NotFound -> NotFound "This Link Is Not
        /// Valid Or Has Expired."; MembershipRemoved -> Forbidden "You Are No Longer A Member Of This Organization, Please Contact
        /// Administrator." (nothing written); any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls IEventShareRepository.AcceptAsync() (Donor.usp_EventShare_Manage ActionId 3).
        /// Response Details: ResultArgs with the ShareAcceptResult on Done (the event to open), else no data.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AcceptAsync(ShareTokenDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var accepted = await repository.AcceptAsync(HashEncryption.Sha256Hex(input.Token.Trim()));
                var outcome = (EventShareOutcome)accepted.Outcome;
                if (outcome == EventShareOutcome.Done)
                {
                    result.ResultData = accepted;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DonorMessages.ShareAccepted;
                }
                else if (outcome == EventShareOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = DonorMessages.ShareLinkInvalid;
                }
                else if (outcome == EventShareOutcome.MembershipRemoved)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DonorMessages.ShareMembershipRemoved;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.AcceptShareFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
