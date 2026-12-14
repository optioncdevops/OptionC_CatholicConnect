namespace CatholicConnect.Parish.Application.Services.CommunicationCenter
{
    /// <summary>
    /// Business-logic implementation of ICommunicationCenterService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Communication Center and logs failures; the user, the role and the parish are the token's. The clergy list of the
    ///   prayer requests is refused to a member (role 10); every other rule (the wall, the access to a conversation) is applied by the procedures.
    /// </summary>
    public class CommunicationCenterService(ICommunicationCenterRepository repository, ICfrArcAlertsClient arcAlertsClient, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CommunicationCenterService> logger): ICommunicationCenterService
    {
        #region GET Methods

        /// <summary>
        /// Returns the alert preferences of the user and the news categories of the diocese with the user's switches.
        /// </summary>
        /// <remarks>
        /// Purpose: The SMS, Email And Notifications tab.
        /// Request Flow: CommunicationCenterController.GetCommunicationPreferences() -> CommunicationCenterService.GetPreferencesAsync() -> ICommunicationCenterRepository.GetPreferencesAsync().
        /// Validation Details: The request must carry a user of a parish.
        /// Business Logic: Defaults when the user has saved nothing yet. ArcAlertsEnabled comes from CFR (ArcAlerts/GetTextAlertAccess): true only when the parish holds an
        /// active Arc Alerts product; a CFR that is not configured or cannot be reached gives false (logged as a warning) and never fails the tab.
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetPreferencesAsync() and ICfrArcAlertsClient.GetAccessAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the preferences; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the preferences.</returns>
        public async Task<ResultArgs> GetPreferencesAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var preferences = await repository.GetPreferencesAsync();
                    try
                    {
                        var access = await arcAlertsClient.GetAccessAsync(userContext.ParishId);
                        preferences.ArcAlertsEnabled = access.Succeeded && access.Data?.HasArcAlerts == true;
                    }
                    catch (Exception arcEx) when (arcEx is HttpRequestException or InvalidOperationException or TaskCanceledException)
                    {
                        AppLogger.LogWarning(logger, arcEx, ParishLogMessages.ArcAlertsSyncFailed, "access check", userContext.UserId, userContext.ParishId);
                    }

                    result.ResultData = preferences;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetPreferencesAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of prayer requests: the live wall, the user's own, or those the clergy see.
        /// </summary>
        /// <remarks>
        /// Purpose: The lists of the Prayer Requests tab.
        /// Request Flow: CommunicationCenterController.GetPrayerWall() / GetMyPrayerRequests() / GetClergyPrayerRequests() -> CommunicationCenterService.GetPrayerRequestsAsync() -> ICommunicationCenterRepository.GetPrayerRequestsAsync().
        /// Validation Details: PagedQueryDTOValidator ran before the action; the request must carry a user of a parish; the action is Three, Four or Five.
        /// Business Logic: The clergy list (Five) is refused to a member (role 10).
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetPrayerRequestsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; BadRequest; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="action">DefaultNumber.Three for the wall, Four for the user's own, Five for the clergy list.</param>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPrayerRequestsAsync(DefaultNumber action, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (action is not (DefaultNumber.Three or DefaultNumber.Four or DefaultNumber.Five))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else if (action == DefaultNumber.Five && userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetPrayerRequestsAsync(action, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetPrayerRequestsAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the conversations the user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The inbox of the Messages tab.
        /// Request Flow: CommunicationCenterController.GetConversations() -> CommunicationCenterService.GetConversationsAsync() -> ICommunicationCenterRepository.GetConversationsAsync().
        /// Validation Details: PagedQueryDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A member sees the own conversations, the parish office every conversation of the parish (in the procedure).
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetConversationsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the subject search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetConversationsAsync(PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetConversationsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetConversationsAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the messages of a conversation the user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The open conversation of the Messages tab.
        /// Request Flow: CommunicationCenterController.GetConversationMessages() -> CommunicationCenterService.GetConversationMessagesAsync() -> ICommunicationCenterRepository.GetConversationMessagesAsync().
        /// Validation Details: ConversationMessageQueryDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A conversation the user may not see answers an empty page (the procedure checks the access).
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetConversationMessagesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The conversation and the paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetConversationMessagesAsync(ConversationMessageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetConversationMessagesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetConversationMessagesAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the newsletter publications of the diocese with the user's subscriptions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Newsletters tab.
        /// Request Flow: CommunicationCenterController.GetNewsletterSubscriptions() -> CommunicationCenterService.GetNewsletterSubscriptionsAsync() -> ICommunicationCenterRepository.GetNewsletterSubscriptionsAsync().
        /// Validation Details: The request must carry a user of a parish.
        /// Business Logic: A small fixed list (the publications of one diocese), not paged.
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetNewsletterSubscriptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the publications.</returns>
        public async Task<ResultArgs> GetNewsletterSubscriptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetNewsletterSubscriptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetNewsletterSubscriptionsAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the pastor and the associate pastors of the parish a new message can go to.
        /// </summary>
        /// <remarks>
        /// Purpose: The To list of New Message (the parish office is always offered by the page).
        /// Request Flow: CommunicationCenterController.GetMessageRecipients() -> CommunicationCenterService.GetMessageRecipientsAsync() -> ICommunicationCenterRepository.GetMessageRecipientsAsync().
        /// Validation Details: The request must carry a user of a parish.
        /// Business Logic: Only the priests of the token's parish; never all users.
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetMessageRecipientsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the priests.</returns>
        public async Task<ResultArgs> GetMessageRecipientsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMessageRecipientsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetMessageRecipientsAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one attached file of a conversation the user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Open an attachment of a message; the browser never receives a path.
        /// Request Flow: CommunicationCenterController.GetConversationAttachment() -> CommunicationCenterService.GetAttachmentAsync() -> ICommunicationCenterRepository.GetAttachmentFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user of a parish; the id must be positive.
        /// Business Logic: The procedure applies the access rule of the conversation; the file is read from Conversations/Attachments/{ParishId} only; a missing file is logged and answers NotFound.
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetAttachmentFileAsync().
        /// Response Details: Success with a FileDownloadResult (its type and the original name); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The attachment.</param>
        /// <returns>ResultArgs holding the file.</returns>
        public async Task<ResultArgs> GetAttachmentAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var file = id > 0 ? await repository.GetAttachmentFileAsync(id) : null;
                string directory = Path.Combine(ParishFilePaths.ConversationAttachmentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture));
                byte[]? content = file is null ? null : await fileHandler.GetFileAsync(directory, file.StoredFileName);
                if (file is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, ParishLogMessages.ConversationAttachmentMissing, id, userContext.ParishId);
                }

                if (file is null || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType, FileName = file.OriginalFileName };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetAttachmentAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the pastor letters or the parish bulletins of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastor And Bulletin tab.
        /// Request Flow: CommunicationCenterController.GetPastorPosts() -> CommunicationCenterService.GetPastorPostsAsync() -> ICommunicationCenterRepository.GetPastorPostsAsync().
        /// Validation Details: PastorPostQueryDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: Every user of the parish may read them.
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetPastorPostsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind and the paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPastorPostsAsync(PastorPostQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetPastorPostsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetPastorPostsAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the count of posts of the last 7 days and whether the user may publish.
        /// </summary>
        /// <remarks>
        /// Purpose: The tile of the Pastor And Bulletin tab and its Publish button.
        /// Request Flow: CommunicationCenterController.GetPastorPostSummary() -> CommunicationCenterService.GetPastorPostSummaryAsync() -> ICommunicationCenterRepository.GetPastorPostSummaryAsync().
        /// Validation Details: The request must carry a user of a parish.
        /// Business Logic: CanPublish is true for the parish office (a role other than member).
        /// Repository Interaction: Calls ICommunicationCenterRepository.GetPastorPostSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the summary; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the summary.</returns>
        public async Task<ResultArgs> GetPastorPostSummaryAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetPastorPostSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunicationCenterFailed, nameof(GetPastorPostSummaryAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new prayer request of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit A Prayer Request.
        /// Request Flow: CommunicationCenterController.SavePrayerRequest() -> CommunicationCenterService.AddPrayerRequestAsync() -> ICommunicationCenterRepository.AddPrayerRequestAsync().
        /// Validation Details: PrayerRequestDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: The requester and the parish are the token's.
        /// Repository Interaction: Calls ICommunicationCenterRepository.AddPrayerRequestAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddPrayerRequestAsync(PrayerRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.AddPrayerRequestAsync(input);
                    result.ResultData = saved.Result;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(AddPrayerRequestAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Starts a conversation of the user with the parish office.
        /// </summary>
        /// <remarks>
        /// Purpose: New Message.
        /// Request Flow: CommunicationCenterController.StartConversation() -> CommunicationCenterService.StartConversationAsync() -> ICommunicationCenterRepository.StartConversationAsync().
        /// Validation Details: ConversationStartDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: The user is the member side of the conversation; RecipientUserId null goes to the parish office, otherwise it must be a priest of the
        /// parish or, since script 865, a person of the Community Directory with an active account (the procedure answers -1 for anyone else, and for the
        /// sender); the recipient is notified.
        /// Repository Interaction: Calls ICommunicationCenterRepository.StartConversationAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; BadRequest for a recipient that is not allowed; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The subject and the first message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> StartConversationAsync(ConversationStartDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.StartConversationAsync(input);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    result.StatusCode = saved.Result > 0 ? ErrorCodes.Created : ErrorCodes.BadRequest;
                    result.StatusMessage = saved.Result > 0 ? ErrorMessages.SavedSuccessfully : ParishMessages.CommunicationRecipientInvalid;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(StartConversationAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a message to a conversation the user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Send in the open conversation.
        /// Request Flow: CommunicationCenterController.ReplyConversation() -> CommunicationCenterService.ReplyConversationAsync() -> ICommunicationCenterRepository.ReplyConversationAsync().
        /// Validation Details: ConversationReplyDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A conversation of another member answers NotFound (the procedure checks the access); a reply of the office notifies the member.
        /// Repository Interaction: Calls ICommunicationCenterRepository.ReplyConversationAsync().
        /// Response Details: Created with "Saved Successfully." and the new message id (the attachments are sent to it next); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The conversation and the message.</param>
        /// <returns>ResultArgs with the new message id.</returns>
        public async Task<ResultArgs> ReplyConversationAsync(ConversationReplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.ReplyConversationAsync(input);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    result.StatusCode = saved.Result > 0 ? ErrorCodes.Created : ErrorCodes.NotFound;
                    result.StatusMessage = saved.Result > 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(ReplyConversationAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores a file attached to the user's own message.
        /// </summary>
        /// <remarks>
        /// Purpose: The paperclip of the reply box.
        /// Request Flow: CommunicationCenterController.SaveConversationAttachment() -> CommunicationCenterService.AddAttachmentAsync() -> IFileHandlerService.SaveFileAsAsync() and ICommunicationCenterRepository.AddAttachmentAsync().
        /// Validation Details: ConversationAttachmentDTOValidator ran before the action (file present, size, name length); the request must carry a user of a parish; the type is
        /// read from the file's first bytes (FileSignature.DetectDocumentOrWebpAsync: PDF, PNG, JPEG, WebP), never from its name or the content type the browser sent.
        /// Business Logic: The stored name is a new GUID with the extension of the type found, saved in Conversations/Attachments/{ParishId}; the client's name is kept for display
        /// without any folder part. When the procedure refuses the row (not the caller's message, older than 30 minutes, 5 files already) or anything fails, the stored file is removed again.
        /// Repository Interaction: Calls ICommunicationCenterRepository.AddAttachmentAsync().
        /// Response Details: Created with "Saved Successfully." and the attachment id; BadRequest; UnsupportedMediaType; NotFound; Conflict (5 files); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The message and the file.</param>
        /// <returns>ResultArgs with the new attachment id.</returns>
        public async Task<ResultArgs> AddAttachmentAsync(ConversationAttachmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            bool keep = false;
            string directory = Path.Combine(ParishFilePaths.ConversationAttachmentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture));
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.ConversationAttachmentRequired;
                    return result;
                }

                var type = await FileSignature.DetectDocumentOrWebpAsync(input.File);
                if (type is null)
                {
                    result.StatusCode = ErrorCodes.UnsupportedMediaType;
                    result.StatusMessage = ParishMessages.ConversationAttachmentTypeInvalid;
                    return result;
                }

                storedName = $"{Guid.NewGuid():N}{type.Value.Extension}";
                await fileHandler.SaveFileAsAsync(input.File, directory, storedName);
                var saved = await repository.AddAttachmentAsync(new ConversationAttachmentRecordDTO
                {
                    MessageId = input.MessageId,
                    StoredFileName = storedName,
                    OriginalFileName = Path.GetFileName(input.File.FileName),
                    ContentType = type.Value.ContentType,
                    FileSize = input.File.Length,
                });
                keep = saved.Result > 0;
                (result.StatusCode, result.StatusMessage) = saved.Result switch
                {
                    > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                    -1 => (ErrorCodes.Conflict, ParishMessages.ConversationAttachmentLimit),
                    _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                };
                result.ResultData = keep ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(AddAttachmentAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (storedName is not null && !keep)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(directory, storedName));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.ConversationAttachmentCleanupFailed, storedName);
                }
            }

            return result;
        }

        /// <summary>
        /// Publishes a pastor letter or parish bulletin.
        /// </summary>
        /// <remarks>
        /// Purpose: Publish on the Pastor And Bulletin tab.
        /// Request Flow: CommunicationCenterController.SavePastorPost() -> CommunicationCenterService.AddPastorPostAsync() -> ICommunicationCenterRepository.AddPastorPostAsync().
        /// Validation Details: PastorPostDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A member (role 10) is refused here and again by the procedure; the author and the parish are the token's.
        /// Repository Interaction: Calls ICommunicationCenterRepository.AddPastorPostAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The post.</param>
        /// <returns>ResultArgs with the new identifier.</returns>
        public async Task<ResultArgs> AddPastorPostAsync(PastorPostDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.AddPastorPostAsync(input);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    result.StatusCode = saved.Result > 0 ? ErrorCodes.Created : ErrorCodes.Forbidden;
                    result.StatusMessage = saved.Result > 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.Forbidden;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(AddPastorPostAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Stores the alert preferences and the news category switches of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save on the SMS, Email And Notifications tab.
        /// Request Flow: CommunicationCenterController.SaveCommunicationPreferences() -> CommunicationCenterService.SavePreferencesAsync() -> ICommunicationCenterRepository.SavePreferencesAsync().
        /// Validation Details: CommunicationPreferenceDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A category of another diocese is ignored by the procedure. After the local save the SMS and Email master switches are sent to CFR
        /// (ArcAlerts/SaveAlertPreferences), which turns the person's Arc Alerts Text and Email alerts on or off only when the parish holds Arc Alerts. A parish without Arc Alerts is
        /// silent; any other refusal or a CFR that cannot be reached keeps the local save and says in the message that Arc Alerts was not updated.
        /// Repository Interaction: Calls ICommunicationCenterRepository.SavePreferencesAsync() and ICfrArcAlertsClient.SavePreferencesAsync().
        /// Response Details: Success with "Updated Successfully." (or the Arc Alerts variant of it); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The preferences.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePreferencesAsync(CommunicationPreferenceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    await repository.SavePreferencesAsync(input);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                    try
                    {
                        var sync = await arcAlertsClient.SavePreferencesAsync(new CfrArcAlertsPreferencesDTO
                        {
                            ProductParishId = userContext.ParishId,
                            ProductUserId = userContext.UserId,
                            Email = userContext.UserDetails.FirstOrDefault()?.Email,
                            SmsOn = input.SmsOn,
                            EmailOn = input.EmailOn
                        });
                        if (sync.Succeeded)
                        {
                            result.StatusMessage = ParishMessages.PreferencesSavedWithArcAlerts;
                        }
                        else if (sync.Data?.HasArcAlerts == true)
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.ArcAlertsSyncRefused, userContext.UserId, userContext.ParishId, sync.Message);
                            result.StatusMessage = ParishMessages.PreferencesSavedArcAlertsFailed + (sync.Message.Length > 0 ? sync.Message : ParishMessages.ArcAlertsUnavailable);
                        }
                    }
                    catch (Exception arcEx) when (arcEx is HttpRequestException or InvalidOperationException or TaskCanceledException)
                    {
                        AppLogger.LogWarning(logger, arcEx, ParishLogMessages.ArcAlertsSyncFailed, "save", userContext.UserId, userContext.ParishId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(SavePreferencesAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Turns "I prayed" on or off for a live wall request.
        /// </summary>
        /// <remarks>
        /// Purpose: The I Prayed button of the prayer wall.
        /// Request Flow: CommunicationCenterController.TogglePrayerRequestPrayed() -> CommunicationCenterService.TogglePrayedAsync() -> ICommunicationCenterRepository.TogglePrayedAsync().
        /// Validation Details: CommunicationIdDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A request that is not on the wall of the parish (any more) answers NotFound.
        /// Repository Interaction: Calls ICommunicationCenterRepository.TogglePrayedAsync().
        /// Response Details: Success with "Updated Successfully." and 1 (added) or 2 (removed); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> TogglePrayedAsync(CommunicationIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.TogglePrayedAsync(input.Id);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    result.StatusCode = saved.Result > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = saved.Result > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(TogglePrayedAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks the unread messages of the other side of a conversation read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a conversation.
        /// Request Flow: CommunicationCenterController.MarkConversationRead() -> CommunicationCenterService.MarkConversationReadAsync() -> ICommunicationCenterRepository.MarkConversationReadAsync().
        /// Validation Details: CommunicationIdDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: Nothing unread is still a success.
        /// Repository Interaction: Calls ICommunicationCenterRepository.MarkConversationReadAsync().
        /// Response Details: Success with "Updated Successfully." and the number marked; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The conversation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkConversationReadAsync(CommunicationIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var marked = await repository.MarkConversationReadAsync(input.Id);
                    result.ResultData = marked.Result;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(MarkConversationReadAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores one newsletter subscription of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: The subscribe switch of the Newsletters tab.
        /// Request Flow: CommunicationCenterController.SaveNewsletterSubscription() -> CommunicationCenterService.SaveNewsletterSubscriptionAsync() -> ICommunicationCenterRepository.SaveNewsletterSubscriptionAsync().
        /// Validation Details: NewsletterSubscriptionDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A publication of another diocese answers NotFound.
        /// Repository Interaction: Calls ICommunicationCenterRepository.SaveNewsletterSubscriptionAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The publication and the switch.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveNewsletterSubscriptionAsync(NewsletterSubscriptionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.SaveNewsletterSubscriptionAsync(input);
                    result.StatusCode = saved.Result > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = saved.Result > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(SaveNewsletterSubscriptionAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Turns every newsletter subscription of the user off.
        /// </summary>
        /// <remarks>
        /// Purpose: Unsubscribe From All Newsletters.
        /// Request Flow: CommunicationCenterController.UnsubscribeAllNewsletters() -> CommunicationCenterService.UnsubscribeAllNewslettersAsync() -> ICommunicationCenterRepository.UnsubscribeAllNewslettersAsync().
        /// Validation Details: The request must carry a user of a parish.
        /// Business Logic: Nothing subscribed is still a success.
        /// Repository Interaction: Calls ICommunicationCenterRepository.UnsubscribeAllNewslettersAsync().
        /// Response Details: Success with "Updated Successfully." and the number changed; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UnsubscribeAllNewslettersAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var changed = await repository.UnsubscribeAllNewslettersAsync();
                    result.ResultData = changed.Result;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(UnsubscribeAllNewslettersAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes a pastor letter or parish bulletin of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on the Pastor And Bulletin tab.
        /// Request Flow: CommunicationCenterController.DeletePastorPost() -> CommunicationCenterService.DeletePastorPostAsync() -> ICommunicationCenterRepository.DeletePastorPostAsync().
        /// Validation Details: CommunicationIdDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: A member (role 10) is refused; a post of another parish or one already removed answers NotFound.
        /// Repository Interaction: Calls ICommunicationCenterRepository.DeletePastorPostAsync().
        /// Response Details: Success with the delete message; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The post.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePastorPostAsync(CommunicationIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var removed = await repository.DeletePastorPostAsync(input.Id);
                    result.StatusCode = removed.Result > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = removed.Result > 0 ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunicationCenterFailed, nameof(DeletePastorPostAsync), userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
