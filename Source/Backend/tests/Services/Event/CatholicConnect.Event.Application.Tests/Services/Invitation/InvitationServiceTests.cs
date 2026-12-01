namespace CatholicConnect.Event.Application.Tests.Services.Invitation
{
    /// <summary>
    /// Tests for <see cref="InvitationService"/>: the history page, the share links built from EventPortal:PublicBaseUrl (escaped, not found, setting missing), the
    /// invitation stored before the mails, the three send outcomes (all, some, none sent: mail off), the encoded mail body, every refusal code, the unauthenticated
    /// refusal and the exception path.
    /// </summary>
    public class InvitationServiceTests
    {
        private readonly FakeInvitationRepository _repository = new();
        private readonly FakeMailService _mail = new();

        private InvitationService Service(UserContextData? user = null, string baseUrl = "https://events.example.org/")
        {
            return new InvitationService(_repository, _mail, Options.Create(new EventPortalSetting { PublicBaseUrl = baseUrl }), new FakePublicLinkProtector(), user ?? TestUsers.SignedIn(), NullLogger<InvitationService>.Instance);
        }

        private static InvitationDTO Invitation(params string[] recipients)
        {
            return new InvitationDTO { Subject = " Come ", Message = "Hello <b>all</b>", Recipients = [.. recipients] };
        }

        [Fact]
        public async Task GetInvitationListAsync_EventOfTheParish_ReturnsThePage()
        {
            _repository.Page = new EventContentPage<InvitationResult> { EventName = "Feast", IsModuleEnabled = true, Items = [new InvitationResult { Id = 1 }], TotalCount = 1 };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetInvitationListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetInvitationListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetInvitationListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetInvitationListAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetInvitationListAsync(new EventContentQueryDTO { EventId = 3 });
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().GetInvitationListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetShareLinksAsync_EventOfTheParish_BuildsTheLinksFromTheSetting()
        {
            _repository.Header = new EventHeaderResult { EventName = "Parish Feast", IsCompleted = false };

            var result = await Service().GetShareLinksAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var links = Assert.IsType<ShareLinksResult>(result.ResultData);
            Assert.Equal("Parish Feast", links.EventName);
            Assert.Equal("https://events.example.org/registration?e=token7", links.RegistrationUrl);
            Assert.Equal("https://events.example.org/sharing?e=token7", links.InvitationUrl);
            Assert.Equal("https://www.facebook.com/sharer/sharer.php?u=https%3A%2F%2Fevents.example.org%2Fregistration%3Fe%3Dtoken7", links.FacebookUrl);
            Assert.Equal("https://x.com/intent/post?url=https%3A%2F%2Fevents.example.org%2Fregistration%3Fe%3Dtoken7&text=Parish%20Feast", links.TwitterUrl);
        }

        [Fact]
        public async Task GetShareLinksAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Header = null;

            var result = await Service().GetShareLinksAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetShareLinksAsync_SettingEmpty_ReturnsInternalServerError()
        {
            var result = await Service(baseUrl: " ").GetShareLinksAsync(7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetShareLinksAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetShareLinksAsync(7);
            _repository.Throws = true;
            var failed = await Service().GetShareLinksAsync(7);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task SendInvitationAsync_MailOff_SavesAndAnswersNotSent()
        {
            var result = await Service().SendInvitationAsync(7, Invitation("a@x.org", "b@x.org"));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.InvitationNotSent, result.StatusMessage);
            var sent = Assert.IsType<InvitationSendResult>(result.ResultData);
            Assert.Equal((9, 2, 0), (sent.InvitationId, sent.RecipientCount, sent.SentCount));
            Assert.Equal(["a@x.org", "b@x.org"], _mail.Asked);
            Assert.Equal([nameof(IInvitationRepository.AddInvitationAsync)], _repository.CallNames);
        }

        [Fact]
        public async Task SendInvitationAsync_AllSent_MarksThemAndAnswersSentSuccessfully()
        {
            _mail.Accepts.Add("a@x.org");
            _mail.Accepts.Add("b@x.org");

            var result = await Service().SendInvitationAsync(7, Invitation("a@x.org", "b@x.org"));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.InvitationSent, result.StatusMessage);
            Assert.Equal(["a@x.org", "b@x.org"], _repository.Marked);
            Assert.Equal(9, _repository.MarkedInvitationId);
        }

        [Fact]
        public async Task SendInvitationAsync_SomeSent_MarksOnlyThoseAndAnswersPartlySent()
        {
            _mail.Accepts.Add("b@x.org");

            var result = await Service().SendInvitationAsync(7, Invitation("a@x.org", "b@x.org"));

            Assert.Equal(EventMessages.InvitationPartlySent, result.StatusMessage);
            Assert.Equal(["b@x.org"], _repository.Marked);
            Assert.Equal(1, Assert.IsType<InvitationSendResult>(result.ResultData).SentCount);
        }

        [Fact]
        public async Task SendInvitationAsync_Body_EncodesTheMessageAndLinksTheLandingPage()
        {
            await Service().SendInvitationAsync(7, Invitation("a@x.org"));

            Assert.Contains("Hello &lt;b&gt;all&lt;/b&gt;", _mail.LastBody, StringComparison.Ordinal);
            Assert.Contains("https://events.example.org/sharing?e=token7", _mail.LastBody, StringComparison.Ordinal);
            Assert.DoesNotContain("<b>", _mail.LastBody, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.InvitationRecipientExists)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SendInvitationAsync_ProcedureRefuses_MapsTheCodeAndSendsNothing(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().SendInvitationAsync(7, Invitation("a@x.org"));

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SendInvitationAsync_SettingEmpty_StoresNothingAndReturnsInternalServerError()
        {
            var result = await Service(baseUrl: string.Empty).SendInvitationAsync(7, Invitation("a@x.org"));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_repository.CallNames);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SendInvitationAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).SendInvitationAsync(7, Invitation("a@x.org"));
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().SendInvitationAsync(7, Invitation("a@x.org"));

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }
    }
}
