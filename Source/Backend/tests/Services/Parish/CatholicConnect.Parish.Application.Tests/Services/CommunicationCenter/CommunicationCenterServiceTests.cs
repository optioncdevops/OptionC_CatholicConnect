namespace CatholicConnect.Parish.Application.Tests.Services.CommunicationCenter
{
    /// <summary>
    /// Tests for <see cref="CommunicationCenterService"/>: every read and save with its exact status code and message, the refusal of a request without a user
    /// or parish, the clergy list refused to a member, the not-found outcomes and the exception path.
    /// </summary>
    public class CommunicationCenterServiceTests
    {
        private readonly FakeCommunicationCenterRepository _repository = new();

        private readonly FakeCfrArcAlertsClient _arcAlerts = new();

        private readonly FakeFileHandlerService _files = new();

        private CommunicationCenterService Service(UserContextData? user = null)
        {
            return new CommunicationCenterService(_repository, _arcAlerts, _files, user ?? TestUsers.SignedIn(), NullLogger<CommunicationCenterService>.Instance);
        }

        [Fact]
        public async Task GetPreferencesAsync_ParishHoldsArcAlerts_SetsArcAlertsEnabled()
        {
            _arcAlerts.Access = new CfrArcAlertsCallResult { Succeeded = true, Data = new CfrArcAlertsResult { HasArcAlerts = true } };

            var result = await Service().GetPreferencesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.True(Assert.IsType<CommunicationPreferenceResult>(result.ResultData).ArcAlertsEnabled);
        }

        [Fact]
        public async Task GetPreferencesAsync_CfrUnavailable_ReturnsThePreferencesWithoutArcAlerts()
        {
            _arcAlerts.Throws = true;

            var result = await Service().GetPreferencesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.False(Assert.IsType<CommunicationPreferenceResult>(result.ResultData).ArcAlertsEnabled);
        }

        [Fact]
        public async Task SavePreferencesAsync_ParishHoldsArcAlerts_SendsTheSmsAndEmailChoicesAndSaysSo()
        {
            _arcAlerts.Save = new CfrArcAlertsCallResult { Succeeded = true, Data = new CfrArcAlertsResult { HasArcAlerts = true, Outcome = "Updated" } };
            var user = TestUsers.SignedIn();

            var result = await Service(user).SavePreferencesAsync(new CommunicationPreferenceDTO { SmsOn = false, EmailOn = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.PreferencesSavedWithArcAlerts, result.StatusMessage);
            Assert.NotNull(_arcAlerts.ReceivedSave);
            Assert.False(_arcAlerts.ReceivedSave.SmsOn);
            Assert.True(_arcAlerts.ReceivedSave.EmailOn);
            Assert.Equal(user.ParishId, _arcAlerts.ReceivedSave.ProductParishId);
            Assert.Equal(user.UserId, _arcAlerts.ReceivedSave.ProductUserId);
        }

        [Fact]
        public async Task SavePreferencesAsync_ArcAlertsRefused_KeepsTheSaveAndGivesTheReason()
        {
            _arcAlerts.Save = new CfrArcAlertsCallResult { Succeeded = false, Message = "No email.", Data = new CfrArcAlertsResult { HasArcAlerts = true, EmailOutcome = "Failed" } };

            var result = await Service().SavePreferencesAsync(new CommunicationPreferenceDTO { SmsOn = true, EmailOn = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.PreferencesSavedArcAlertsFailed + "No email.", result.StatusMessage);
        }

        [Fact]
        public async Task SavePreferencesAsync_CfrUnavailable_KeepsTheSave()
        {
            _arcAlerts.Throws = true;

            var result = await Service().SavePreferencesAsync(new CommunicationPreferenceDTO { SmsOn = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task GetPreferencesAsync_ReturnsSuccessWithThePreferences()
        {
            var result = await Service().GetPreferencesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Preferences, result.ResultData);
        }

        [Fact]
        public async Task GetPreferencesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetPreferencesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPreferencesAsync_NoParish_ReturnsUnAuthorized()
        {
            var result = await Service(new UserContextData { UserId = 7 }).GetPreferencesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPreferencesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPreferencesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(DefaultNumber.Three)]
        [InlineData(DefaultNumber.Four)]
        [InlineData(DefaultNumber.Five)]
        public async Task GetPrayerRequestsAsync_ListAction_ReturnsThePageAndPassesTheAction(DefaultNumber action)
        {
            var query = new PagedQueryDTO();

            var result = await Service().GetPrayerRequestsAsync(action, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.PrayerPage, result.ResultData);
            Assert.Equal(action, _repository.ReceivedAction);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetPrayerRequestsAsync_OtherAction_ReturnsBadRequest()
        {
            var result = await Service().GetPrayerRequestsAsync(DefaultNumber.One, new PagedQueryDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPrayerRequestsAsync_ClergyListForAMember_ReturnsForbidden()
        {
            var member = new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).GetPrayerRequestsAsync(DefaultNumber.Five, new PagedQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPrayerRequestsAsync_WallForAMember_ReturnsSuccess()
        {
            var member = new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).GetPrayerRequestsAsync(DefaultNumber.Three, new PagedQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task GetPrayerRequestsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetPrayerRequestsAsync(DefaultNumber.Three, null!));
        }

        [Fact]
        public async Task GetPastorPostsAsync_Member_ReturnsThePage()
        {
            var member = new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
            var query = new PastorPostQueryDTO { PostType = 2 };

            var result = await Service(member).GetPastorPostsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.PostPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetPastorPostSummaryAsync_ReturnsTheSummary()
        {
            _repository.PostSummary = new PastorPostSummaryResult { NewCount = 3, CanPublish = true };

            var result = await Service().GetPastorPostSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(3, Assert.IsType<PastorPostSummaryResult>(result.ResultData).NewCount);
        }

        [Fact]
        public async Task GetPastorPostSummaryAsync_NoParish_ReturnsUnAuthorized()
        {
            var result = await Service(new UserContextData { UserId = 7 }).GetPastorPostSummaryAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddPastorPostAsync_Member_ReturnsForbidden()
        {
            var member = new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).AddPastorPostAsync(new PastorPostDTO { PostType = 1, Title = "T", Body = "B" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddPastorPostAsync_Office_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 41 };

            var result = await Service().AddPastorPostAsync(new PastorPostDTO { PostType = 1, Title = "T", Body = "B" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
        }

        [Fact]
        public async Task AddPastorPostAsync_ProcedureRefuses_ReturnsForbidden()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 0 };

            var result = await Service().AddPastorPostAsync(new PastorPostDTO { PostType = 2, Title = "T", Body = "B" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddPastorPostAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddPastorPostAsync(new PastorPostDTO { PostType = 1, Title = "T", Body = "B" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeletePastorPostAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 0 };

            var result = await Service().DeletePastorPostAsync(new CommunicationIdDTO { Id = 9 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeletePastorPostAsync_Member_ReturnsForbidden()
        {
            var member = new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).DeletePastorPostAsync(new CommunicationIdDTO { Id = 9 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetConversationsAsync_ReturnsThePage()
        {
            var query = new PagedQueryDTO();

            var result = await Service().GetConversationsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.ConversationPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMessageRecipientsAsync_ReturnsThePriests()
        {
            _repository.Recipients = [new MessageRecipientResult { UserId = 7, Name = "John Paul", RoleName = "Pastor" }];

            var result = await Service().GetMessageRecipientsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Recipients, result.ResultData);
        }

        [Fact]
        public async Task StartConversationAsync_RecipientRefused_ReturnsBadRequest()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = -1 };

            var result = await Service().StartConversationAsync(new ConversationStartDTO { Subject = "Hi", Body = "Hello", RecipientUserId = 99 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.CommunicationRecipientInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetConversationMessagesAsync_ReturnsThePage()
        {
            var result = await Service().GetConversationMessagesAsync(new ConversationMessageQueryDTO { Id = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.MessagePage, result.ResultData);
        }

        [Fact]
        public async Task GetNewsletterSubscriptionsAsync_ReturnsTheList()
        {
            var result = await Service().GetNewsletterSubscriptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Newsletters, result.ResultData);
        }

        [Fact]
        public async Task GetNewsletterSubscriptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetNewsletterSubscriptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddPrayerRequestAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 21 };

            var result = await Service().AddPrayerRequestAsync(new PrayerRequestDTO { Category = "Healing", Intention = "For my mother" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
        }

        [Fact]
        public async Task AddPrayerRequestAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddPrayerRequestAsync(new PrayerRequestDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddPrayerRequestAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddPrayerRequestAsync(new PrayerRequestDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task StartConversationAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 5 };

            var result = await Service().StartConversationAsync(new ConversationStartDTO { Subject = "Baptism", Body = "Hello" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
        }

        [Fact]
        public async Task ReplyConversationAsync_Saved_ReturnsCreated()
        {
            var result = await Service().ReplyConversationAsync(new ConversationReplyDTO { Id = 5, Body = "Thanks" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task ReplyConversationAsync_Saved_ReturnsTheMessageId()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 42 };

            var result = await Service().ReplyConversationAsync(new ConversationReplyDTO { Id = 5, Body = "Thanks" });

            Assert.Equal(42, result.ResultData);
        }

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 0x0A, 0x25, 0x25, 0x45, 0x4F, 0x46];

        private static FormFile Upload(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        [Fact]
        public async Task AddAttachmentAsync_Pdf_StoresUnderAGuidNameAndReturnsCreated()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 7 };

            var result = await Service().AddAttachmentAsync(new ConversationAttachmentDTO { MessageId = 3, File = Upload(_pdf, @"C:\docs\Letter.pdf") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(7, result.ResultData);
            var record = Assert.IsType<ConversationAttachmentRecordDTO>(_repository.ReceivedArgument);
            Assert.Equal("Letter.pdf", record.OriginalFileName);
            Assert.Equal("application/pdf", record.ContentType);
            Assert.EndsWith(".pdf", record.StoredFileName, StringComparison.Ordinal);
            Assert.NotEqual("Letter.pdf", record.StoredFileName);
            Assert.Single(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task AddAttachmentAsync_NotAnAcceptedType_ReturnsUnsupportedMediaTypeAndStoresNothing()
        {
            var result = await Service().AddAttachmentAsync(new ConversationAttachmentDTO { MessageId = 3, File = Upload("MZ not a document"u8.ToArray(), "virus.pdf") });

            Assert.Equal(ErrorCodes.UnsupportedMediaType, result.StatusCode);
            Assert.Equal(ParishMessages.ConversationAttachmentTypeInvalid, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound)]
        [InlineData(-1, ErrorCodes.Conflict)]
        public async Task AddAttachmentAsync_Refused_RemovesTheStoredFile(int outcome, int expected)
        {
            _repository.Outcome = new CommunicationSaveResult { Result = outcome };

            var result = await Service().AddAttachmentAsync(new ConversationAttachmentDTO { MessageId = 3, File = Upload(_pdf, "a.pdf") });

            Assert.Equal(expected, result.StatusCode);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task GetAttachmentAsync_NotTheUsers_ReturnsNotFound()
        {
            _repository.AttachmentFile = null;

            var result = await Service().GetAttachmentAsync(9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetAttachmentAsync_Stored_ReturnsTheFileWithItsName()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 7 };
            await Service().AddAttachmentAsync(new ConversationAttachmentDTO { MessageId = 3, File = Upload(_pdf, "Letter.pdf") });
            var stored = Assert.IsType<ConversationAttachmentRecordDTO>(_repository.ReceivedArgument);
            _repository.AttachmentFile = new ConversationAttachmentFileResult { StoredFileName = stored.StoredFileName, OriginalFileName = "Letter.pdf", ContentType = "application/pdf" };

            var result = await Service().GetAttachmentAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("Letter.pdf", file.FileName);
            Assert.Equal(_pdf, file.Content);
        }

        [Fact]
        public async Task ReplyConversationAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 0 };

            var result = await Service().ReplyConversationAsync(new ConversationReplyDTO { Id = 5, Body = "Thanks" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task SavePreferencesAsync_Saved_ReturnsUpdated()
        {
            var input = new CommunicationPreferenceDTO { EmailOn = true };

            var result = await Service().SavePreferencesAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SavePreferencesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SavePreferencesAsync(new CommunicationPreferenceDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task TogglePrayedAsync_Toggled_ReturnsUpdatedWithTheOutcomeAndPassesTheId()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 2 };

            var result = await Service().TogglePrayedAsync(new CommunicationIdDTO { Id = 9 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(2, result.ResultData);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task TogglePrayedAsync_NotOnTheWall_ReturnsNotFound()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 0 };

            var result = await Service().TogglePrayedAsync(new CommunicationIdDTO { Id = 9 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task MarkConversationReadAsync_ReturnsUpdatedWithTheCount()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 3 };

            var result = await Service().MarkConversationReadAsync(new CommunicationIdDTO { Id = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(3, result.ResultData);
        }

        [Fact]
        public async Task SaveNewsletterSubscriptionAsync_Saved_ReturnsUpdated()
        {
            var result = await Service().SaveNewsletterSubscriptionAsync(new NewsletterSubscriptionDTO { PublicationId = 2, IsSubscribed = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task SaveNewsletterSubscriptionAsync_UnknownPublication_ReturnsNotFound()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 0 };

            var result = await Service().SaveNewsletterSubscriptionAsync(new NewsletterSubscriptionDTO { PublicationId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UnsubscribeAllNewslettersAsync_ReturnsUpdatedWithTheCount()
        {
            _repository.Outcome = new CommunicationSaveResult { Result = 2 };

            var result = await Service().UnsubscribeAllNewslettersAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(2, result.ResultData);
        }

        [Fact]
        public async Task UnsubscribeAllNewslettersAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UnsubscribeAllNewslettersAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }
    }
}
