namespace CatholicConnect.Parish.Infrastructure.Repositories.CommunicationCenter
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICommunicationCenterRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_CommunicationPreference_Manage, Parish.usp_CommunityPrayer_Manage, Parish.usp_Conversation_Manage and Parish.usp_NewsletterSubscription_Manage
    ///   (script 698) through IDapperHandler for the user, the role and the parish of UserContextData (never values of the request); only Result DTOs leave this layer.
    /// </summary>
    public class CommunicationCenterRepository(IDapperHandler dapperHandler, UserContextData userContext): ICommunicationCenterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the alert preferences of the user and the news categories of the diocese with the user's switches.
        /// </summary>
        /// <remarks>
        /// Purpose: The SMS, Email And Notifications tab.
        /// Request Flow: ICommunicationCenterService.GetPreferencesAsync() -> ICommunicationCenterRepository.GetPreferencesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Defaults (every channel on, Notification on per category) come from the procedure when the user has no rows.
        /// Repository Interaction: Runs StoredProcedure.CommunicationPreferenceManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The preferences with the categories.
        /// </remarks>
        /// <returns>The preferences.</returns>
        public async Task<CommunicationPreferenceResult> GetPreferencesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var preferences = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunicationPreferenceManage, parameters, async grid =>
            {
                var row = await grid.ReadSingleAsync<CommunicationPreferenceResult>();
                row.Categories = [.. await grid.ReadAsync<NewsCategorySubscriptionResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return preferences;
        }

        /// <summary>
        /// Reads one page of prayer requests: the live wall, the user's own, or those the clergy see.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer wall, My Prayer Requests and Clergy Only Requests of the Prayer Requests tab.
        /// Request Flow: ICommunicationCenterService.GetPrayerRequestsAsync() -> ICommunicationCenterRepository.GetPrayerRequestsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The wall holds visibility 1 or 2 up to ValidUntil; the clergy list visibility 1 or 4; newest first.
        /// Repository Interaction: Runs StoredProcedure.PrayerRequestManage with ActionId Three, Four or Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PrayerRequestResult.
        /// </remarks>
        /// <param name="action">DefaultNumber.Three for the wall, Four for the user's own, Five for the clergy list.</param>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PrayerRequestResult>> GetPrayerRequestsAsync(DefaultNumber action, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PrayerRequestManage, parameters, async grid => new PagedResult<PrayerRequestResult>
            {
                Items = [.. await grid.ReadAsync<PrayerRequestResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the conversations the user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The inbox of the Messages tab.
        /// Request Flow: ICommunicationCenterService.GetConversationsAsync() -> ICommunicationCenterRepository.GetConversationsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A member sees the own conversations; a role other than member sees every conversation of the parish; newest message first.
        /// Repository Interaction: Runs StoredProcedure.ConversationManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ConversationResult.
        /// </remarks>
        /// <param name="query">The paging and the subject search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ConversationResult>> GetConversationsAsync(PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConversationManage, parameters, async grid => new PagedResult<ConversationResult>
            {
                Items = [.. await grid.ReadAsync<ConversationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the messages of a conversation the user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The open conversation of the Messages tab.
        /// Request Flow: ICommunicationCenterService.GetConversationMessagesAsync() -> ICommunicationCenterRepository.GetConversationMessagesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The same access as the list; newest first.
        /// Repository Interaction: Runs StoredProcedure.ConversationManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ConversationMessageResult; empty when the conversation is not the user's.
        /// </remarks>
        /// <param name="query">The conversation and the paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ConversationMessageResult>> GetConversationMessagesAsync(ConversationMessageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ConversationManage, parameters, async grid =>
            {
                List<ConversationMessageResult> items = [.. await grid.ReadAsync<ConversationMessageResult>()];
                int total = await grid.ReadSingleAsync<int>();
                // Result set 3 comes from script 860; a database still on the procedure of 701 has no third set, and the messages are answered without attachments.
                var files = (grid.IsConsumed ? [] : await grid.ReadAsync<ConversationAttachmentResult>()).ToLookup(file => file.MessageId);
                foreach (var item in items)
                {
                    item.Attachments = [.. files[item.Id]];
                }

                return new PagedResult<ConversationMessageResult> { Items = items, TotalCount = total, PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the newsletter publications of the diocese with the user's subscriptions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Newsletters tab.
        /// Request Flow: ICommunicationCenterService.GetNewsletterSubscriptionsAsync() -> ICommunicationCenterRepository.GetNewsletterSubscriptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The system publications and those of the diocese of the parish; a publication without a row is not subscribed.
        /// Repository Interaction: Runs StoredProcedure.NewsletterSubscriptionManage with ActionId DefaultNumber.One through IDapperHandler.QueryAsync.
        /// Response Details: The publications.
        /// </remarks>
        /// <returns>The publications.</returns>
        public async Task<IReadOnlyList<NewsletterSubscriptionResult>> GetNewsletterSubscriptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<NewsletterSubscriptionResult>(StoredProcedure.NewsletterSubscriptionManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads the pastor and the associate pastors of the parish a new message can go to.
        /// </summary>
        /// <remarks>
        /// Purpose: The To list of New Message.
        /// Request Flow: ICommunicationCenterService.GetMessageRecipientsAsync() -> ICommunicationCenterRepository.GetMessageRecipientsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: dbo.Parish.PastorId and dbo.ParishClergy roles 6 and 11 of the token's parish, active users only, never the user; Pastor first.
        /// Repository Interaction: Runs StoredProcedure.ConversationManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The priests.
        /// </remarks>
        /// <returns>The priests.</returns>
        public async Task<IReadOnlyList<MessageRecipientResult>> GetMessageRecipientsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<MessageRecipientResult>(StoredProcedure.ConversationManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads where one attachment of a conversation the user may see is stored.
        /// </summary>
        /// <remarks>
        /// Purpose: Download an attached file.
        /// Request Flow: ICommunicationCenterService.GetAttachmentAsync() -> ICommunicationCenterRepository.GetAttachmentFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The access rule of the conversation list (the member, the priest of the conversation, or the office).
        /// Repository Interaction: Runs StoredProcedure.ConversationAttachmentManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="id">The attachment.</param>
        /// <returns>The stored file, or null when not found or not the user's.</returns>
        public async Task<ConversationAttachmentFileResult?> GetAttachmentFileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<ConversationAttachmentFileResult>(StoredProcedure.ConversationAttachmentManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        /// <summary>
        /// Reads one page of the pastor letters or the parish bulletins of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastor And Bulletin tab.
        /// Request Flow: ICommunicationCenterService.GetPastorPostsAsync() -> ICommunicationCenterRepository.GetPastorPostsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The posts of the token's parish that are not deleted; newest first.
        /// Repository Interaction: Runs StoredProcedure.PastorPostManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PastorPostResult.
        /// </remarks>
        /// <param name="query">The kind and the paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PastorPostResult>> GetPastorPostsAsync(PastorPostQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.PostType, query.PostType, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PastorPostManage, parameters, async grid => new PagedResult<PastorPostResult>
            {
                Items = [.. await grid.ReadAsync<PastorPostResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the count of posts of the last 7 days and whether the user may publish.
        /// </summary>
        /// <remarks>
        /// Purpose: The tile of the Pastor And Bulletin tab and its Publish button.
        /// Request Flow: ICommunicationCenterService.GetPastorPostSummaryAsync() -> ICommunicationCenterRepository.GetPastorPostSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: CanPublish is true for a role other than member (the parish office).
        /// Repository Interaction: Runs StoredProcedure.PastorPostManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The summary.
        /// </remarks>
        /// <returns>The summary.</returns>
        public async Task<PastorPostSummaryResult> GetPastorPostSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var summary = await dapperHandler.QuerySingleAsync<PastorPostSummaryResult>(StoredProcedure.PastorPostManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new prayer request of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit A Prayer Request.
        /// Request Flow: ICommunicationCenterService.AddPrayerRequestAsync() -> ICommunicationCenterRepository.AddPrayerRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The requester and the parish are the token's.
        /// Repository Interaction: Runs StoredProcedure.PrayerRequestManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier.
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The new identifier.</returns>
        public async Task<CommunicationSaveResult> AddPrayerRequestAsync(PrayerRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.PrayFor, input.PrayFor, DbType.String, size: CommunicationCenterLimits.PrayForMaxLength);
            parameters.Add(Params.CommunicationCenter.Category, input.Category.Trim(), DbType.String, size: CommunicationCenterLimits.CategoryMaxLength);
            parameters.Add(Params.CommunicationCenter.Intention, input.Intention.Trim(), DbType.String, size: CommunicationCenterLimits.IntentionMaxLength);
            parameters.Add(Params.CommunicationCenter.Visibility, input.Visibility, DbType.Byte);
            parameters.Add(Params.CommunicationCenter.ValidUntil, input.ValidUntil.Date, DbType.Date);
            parameters.Add(Params.CommunicationCenter.IncludeAtMass, input.IncludeAtMass, DbType.Boolean);
            parameters.Add(Params.CommunicationCenter.PriestContact, input.PriestContact, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.PrayerRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Starts a conversation of the user with the parish office.
        /// </summary>
        /// <remarks>
        /// Purpose: New Message.
        /// Request Flow: ICommunicationCenterService.StartConversationAsync() -> ICommunicationCenterRepository.StartConversationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The conversation and its first message are written in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ConversationManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier.
        /// </remarks>
        /// <param name="input">The subject and the first message.</param>
        /// <returns>The new identifier.</returns>
        public async Task<CommunicationSaveResult> StartConversationAsync(ConversationStartDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.Subject, input.Subject.Trim(), DbType.String, size: CommunicationCenterLimits.SubjectMaxLength);
            parameters.Add(Params.CommunicationCenter.Body, input.Body.Trim(), DbType.String, size: CommunicationCenterLimits.BodyMaxLength);
            parameters.Add(Params.CommunicationCenter.RecipientUserId, input.RecipientUserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.ConversationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds a message to a conversation the user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Send in the open conversation.
        /// Request Flow: ICommunicationCenterService.ReplyConversationAsync() -> ICommunicationCenterRepository.ReplyConversationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A reply of the office also writes a notification to the member (in the procedure's transaction).
        /// Repository Interaction: Runs StoredProcedure.ConversationManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The id of the new message (script 860), 0 when the conversation is not found.
        /// </remarks>
        /// <param name="input">The conversation and the message.</param>
        /// <returns>The new message id, or 0 when not found.</returns>
        public async Task<CommunicationSaveResult> ReplyConversationAsync(ConversationReplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.Body, input.Body.Trim(), DbType.String, size: CommunicationCenterLimits.BodyMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.ConversationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Writes the row of a stored attachment of the user's own message.
        /// </summary>
        /// <remarks>
        /// Purpose: The paperclip of the reply box.
        /// Request Flow: ICommunicationCenterService.AddAttachmentAsync() -> ICommunicationCenterRepository.AddAttachmentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the sender of the message, within 30 minutes, in the token's parish; at most 5 files per message.
        /// Repository Interaction: Runs StoredProcedure.ConversationAttachmentManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new id; 0 not found; -1 the message already has 5 files.
        /// </remarks>
        /// <param name="input">The message and the stored file.</param>
        /// <returns>The new id, 0 or -1.</returns>
        public async Task<CommunicationSaveResult> AddAttachmentAsync(ConversationAttachmentRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.MessageId, input.MessageId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.StoredFileName, input.StoredFileName, DbType.String, size: CommunicationCenterLimits.StoredFileNameMaxLength);
            parameters.Add(Params.CommunicationCenter.OriginalFileName, input.OriginalFileName, DbType.String, size: CommunicationCenterLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.CommunicationCenter.ContentType, input.ContentType, DbType.String, size: CommunicationCenterLimits.ContentTypeMaxLength);
            parameters.Add(Params.CommunicationCenter.FileSize, input.FileSize, DbType.Int64);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.ConversationAttachmentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Stores a new pastor letter or parish bulletin.
        /// </summary>
        /// <remarks>
        /// Purpose: Publish on the Pastor And Bulletin tab.
        /// Request Flow: ICommunicationCenterService.AddPastorPostAsync() -> ICommunicationCenterRepository.AddPastorPostAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a member (Result 0); the author and the parish are the token's.
        /// Repository Interaction: Runs StoredProcedure.PastorPostManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new id, or 0.
        /// </remarks>
        /// <param name="input">The post.</param>
        /// <returns>The new id, or 0.</returns>
        public async Task<CommunicationSaveResult> AddPastorPostAsync(PastorPostDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.PostType, input.PostType, DbType.Byte);
            parameters.Add(Params.CommunicationCenter.Title, input.Title.Trim(), DbType.String, size: CommunicationCenterLimits.PostTitleMaxLength);
            parameters.Add(Params.CommunicationCenter.Summary, string.IsNullOrWhiteSpace(input.Summary) ? null : input.Summary.Trim(), DbType.String, size: CommunicationCenterLimits.PostSummaryMaxLength);
            parameters.Add(Params.CommunicationCenter.Body, input.Body.Trim(), DbType.String, size: CommunicationCenterLimits.PostBodyMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.PastorPostManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Stores the alert preferences and the news category switches of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save on the SMS, Email And Notifications tab.
        /// Request Flow: ICommunicationCenterService.SavePreferencesAsync() -> ICommunicationCenterRepository.SavePreferencesAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the quiet hours are HH:mm text that SQL Server converts to time.
        /// Business Logic: The categories travel as JSON; only categories of the diocese are kept; one transaction.
        /// Repository Interaction: Runs StoredProcedure.CommunicationPreferenceManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 when saved.
        /// </remarks>
        /// <param name="input">The preferences.</param>
        /// <returns>1 when saved.</returns>
        public async Task<CommunicationSaveResult> SavePreferencesAsync(CommunicationPreferenceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.SmsOn, input.SmsOn, DbType.Boolean);
            parameters.Add(Params.CommunicationCenter.EmailOn, input.EmailOn, DbType.Boolean);
            parameters.Add(Params.CommunicationCenter.NotificationOn, input.NotificationOn, DbType.Boolean);
            parameters.Add(Params.CommunicationCenter.QuietFrom, string.IsNullOrWhiteSpace(input.QuietFrom) ? null : input.QuietFrom, DbType.String);
            parameters.Add(Params.CommunicationCenter.QuietUntil, string.IsNullOrWhiteSpace(input.QuietUntil) ? null : input.QuietUntil, DbType.String);
            parameters.Add(Params.CommunicationCenter.Categories, CommonMethods.SerializeObject(input.Categories), DbType.String);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.CommunicationPreferenceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Turns "I prayed" on or off for a live wall request.
        /// </summary>
        /// <remarks>
        /// Purpose: The I Prayed button of the prayer wall.
        /// Request Flow: ICommunicationCenterService.TogglePrayedAsync() -> ICommunicationCenterRepository.TogglePrayedAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a live wall request of the parish.
        /// Repository Interaction: Runs StoredProcedure.PrayerRequestManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 added, 2 removed, 0 not found.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>1 added, 2 removed, 0 not found.</returns>
        public async Task<CommunicationSaveResult> TogglePrayedAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.PrayerRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Marks the unread messages of the other side of a conversation read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a conversation.
        /// Request Flow: ICommunicationCenterService.MarkConversationReadAsync() -> ICommunicationCenterRepository.MarkConversationReadAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The same access as the list; the user's own messages are never marked.
        /// Repository Interaction: Runs StoredProcedure.ConversationManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The number of messages marked (0 also when not found).
        /// </remarks>
        /// <param name="id">The conversation.</param>
        /// <returns>The number of messages marked.</returns>
        public async Task<CommunicationSaveResult> MarkConversationReadAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.ConversationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Stores one newsletter subscription of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: The subscribe switch of the Newsletters tab.
        /// Request Flow: ICommunicationCenterService.SaveNewsletterSubscriptionAsync() -> ICommunicationCenterRepository.SaveNewsletterSubscriptionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a publication of the diocese or a system one.
        /// Repository Interaction: Runs StoredProcedure.NewsletterSubscriptionManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 when saved, 0 when not found.
        /// </remarks>
        /// <param name="input">The publication and the switch.</param>
        /// <returns>1 when saved, 0 when not found.</returns>
        public async Task<CommunicationSaveResult> SaveNewsletterSubscriptionAsync(NewsletterSubscriptionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.PublicationId, input.PublicationId, DbType.Int32);
            parameters.Add(Params.CommunicationCenter.IsSubscribed, input.IsSubscribed, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.NewsletterSubscriptionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Turns every newsletter subscription of the user off.
        /// </summary>
        /// <remarks>
        /// Purpose: Unsubscribe From All Newsletters.
        /// Request Flow: ICommunicationCenterService.UnsubscribeAllNewslettersAsync() -> ICommunicationCenterRepository.UnsubscribeAllNewslettersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Nothing subscribed is still a success.
        /// Repository Interaction: Runs StoredProcedure.NewsletterSubscriptionManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The number of subscriptions changed.
        /// </remarks>
        /// <returns>The number of subscriptions changed.</returns>
        public async Task<CommunicationSaveResult> UnsubscribeAllNewslettersAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.NewsletterSubscriptionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes a pastor letter or parish bulletin of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on the Pastor And Bulletin tab.
        /// Request Flow: ICommunicationCenterService.DeletePastorPostAsync() -> ICommunicationCenterRepository.DeletePastorPostAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A soft delete; the procedure refuses a member and a post of another parish (Result 0).
        /// Repository Interaction: Runs StoredProcedure.PastorPostManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 removed, 0 not found.
        /// </remarks>
        /// <param name="id">The post.</param>
        /// <returns>1 removed, 0 not found.</returns>
        public async Task<CommunicationSaveResult> DeletePastorPostAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CommunicationSaveResult>(StoredProcedure.PastorPostManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
