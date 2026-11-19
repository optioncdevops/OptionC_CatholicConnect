namespace CatholicConnect.Donor.Application.Tests.Services.EventShare
{
    /// <summary>
    /// Tests of EventShareService: the social link (a fresh 43-character URL-safe token, only its SHA-256 hash stored, every outcome), the e-mail
    /// share (one link per address, mail off logged with the count and the user only: never an address or a token), the group picker and share
    /// (created, all already shared, not found), Shared Events, the anonymous resolve (one generic answer) and the accept (done, not valid,
    /// membership removed), and a 500 for every failure.
    /// </summary>
    public class EventShareServiceTests
    {
        private readonly FakeEventShareRepository _repository = new();

        private readonly RecordingLogger<EventShareService> _logger = new();

        /// <summary>Builds the service as donor 1396 of organisation 1040.</summary>
        /// <returns>The service.</returns>
        private EventShareService Service()
        {
            return new EventShareService(_repository, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3 }, _logger);
        }

        /// <summary>A created link answers 201 with a new 43-character URL-safe token whose SHA-256 hash (and only that) was stored; two links differ.</summary>
        [Fact]
        public async Task CreateLinkAsync_Done_ReturnsANewTokenAndStoresItsHash()
        {
            var first = await Service().CreateLinkAsync(new ShareLinkDTO { EventId = 27, Channel = 1 });
            var second = await Service().CreateLinkAsync(new ShareLinkDTO { EventId = 27, Channel = 2 });

            Assert.Equal(ErrorCodes.Created, first.StatusCode);
            Assert.Equal(DonorMessages.ShareLinkCreated, first.StatusMessage);
            var link = Assert.IsType<ShareLinkResult>(first.ResultData);
            Assert.Equal(27, link.EventId);
            Assert.Equal(1, link.Channel);
            Assert.Matches("^[A-Za-z0-9_-]{43}$", link.Token);
            Assert.NotEqual(link.Token, Assert.IsType<ShareLinkResult>(second.ResultData).Token);
            var saved = Assert.Single(_repository.Saves[0].Links);
            Assert.Equal(HashEncryption.Sha256Hex(link.Token), saved.TokenHash);
            Assert.Null(saved.RecipientEmail);
            Assert.Equal(1, _repository.Saves[0].Channel);
            Assert.DoesNotContain(_logger.Messages, message => message.Contains(link.Token, StringComparison.Ordinal));
        }

        /// <summary>The refusals of a link save map to their status and message, with no token in the answer.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)EventShareOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)EventShareOutcome.NotGlobal, ErrorCodes.UnprocessableEntity, DonorMessages.ShareNotGlobal)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateLinkAsync_Refused_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().CreateLinkAsync(new ShareLinkDTO { EventId = 27, Channel = 1 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>An e-mail share stores one hashed link per address (channel 3) and answers 201 "mail is off"; the log has the count and the user, never an address.</summary>
        [Fact]
        public async Task ShareByEmailAsync_Done_StoresOneLinkPerAddressAndLogsNoAddress()
        {
            var result = await Service().ShareByEmailAsync(new ShareEmailDTO { EventId = 27, Emails = ["one@e2e.catholicconnect.local", " two@e2e.catholicconnect.local "], Content = "Join us" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.ShareMailOff, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<ShareLinkSaveResult>(result.ResultData).LinkCount);
            var save = Assert.Single(_repository.Saves);
            Assert.Equal(EventShareLimits.ChannelEmail, save.Channel);
            Assert.Equal(["one@e2e.catholicconnect.local", "two@e2e.catholicconnect.local"], save.Links.Select(link => link.RecipientEmail));
            Assert.Equal(2, save.Links.Select(link => link.TokenHash).Distinct().Count());
            Assert.All(save.Links, link => Assert.Matches("^[0-9a-f]{64}$", link.TokenHash));
            string logged = Assert.Single(_logger.Messages);
            Assert.Contains("2", logged, StringComparison.Ordinal);
            Assert.Contains("1396", logged, StringComparison.Ordinal);
            Assert.DoesNotContain("@", logged, StringComparison.Ordinal);
        }

        /// <summary>The refusals of an e-mail share map to their status and message, and nothing is logged as sent.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)EventShareOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)EventShareOutcome.NotGlobal, ErrorCodes.UnprocessableEntity, DonorMessages.ShareNotGlobal)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ShareByEmailAsync_Refused_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().ShareByEmailAsync(new ShareEmailDTO { EventId = 27, Emails = ["one@e2e.catholicconnect.local"], Content = "Join us" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_logger.Messages);
        }

        /// <summary>The group picker answers 200 with the picker, 404 for an event the caller may not share.</summary>
        [Fact]
        public async Task GetGroupsAsync_MapsThePicker()
        {
            var none = await Service().GetGroupsAsync(new EventShareKeyDTO { EventId = 27 });
            _repository.Picker = new ShareGroupPickerResult { EventId = 27, EventName = "Retreat", Groups = [new PledgeFormGroupResult { GroupId = 17, GroupName = "Choir" }] };
            var found = await Service().GetGroupsAsync(new EventShareKeyDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, none.StatusMessage);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Picker, found.ResultData);
        }

        /// <summary>A group share answers 201 when a group is new, 200 "already shared" when none is, 404 when refused.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="anyNew">Whether a group is new.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)EventShareOutcome.Done, true, ErrorCodes.Created, DonorMessages.ShareGroupsDone)]
        [InlineData((int)EventShareOutcome.Done, false, ErrorCodes.Success, DonorMessages.ShareGroupsAlreadyShared)]
        [InlineData((int)EventShareOutcome.NotFound, false, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(99, false, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ShareToGroupsAsync_Outcome_MapsToStatusAndMessage(int outcome, bool anyNew, int status, string message)
        {
            _repository.Outcome = outcome;
            _repository.GroupRows = [new ShareGroupRowResult { GroupId = 17, GroupName = "Choir", IsShared = anyNew }, new ShareGroupRowResult { GroupId = 18, GroupName = "Youth" }];

            var result = await Service().ShareToGroupsAsync(new ShareGroupsDTO { EventId = 27, GroupIds = [17, 18] });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome == (int)EventShareOutcome.Done, result.ResultData is ShareGroupsSaveResult);
        }

        /// <summary>Shared Events answers 200 with the page as read.</summary>
        [Fact]
        public async Task GetGroupSharedEventsAsync_ReturnsThePage()
        {
            var query = new GroupSharedEventQueryDTO { GroupId = 17 };

            var result = await Service().GetGroupSharedEventsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Shared, result.ResultData);
            Assert.Same(query, _repository.LastInput);
        }

        /// <summary>Resolve looks up the SHA-256 hash of the trimmed token and answers the names, or the generic 404 for any link that is not valid.</summary>
        [Fact]
        public async Task ResolveAsync_AnswersTheNamesOrOneGenericMessage()
        {
            var unknown = await Service().ResolveAsync(new ShareTokenDTO { Token = " abc " });
            _repository.Names = new ShareResolveResult { EventName = "Retreat", OrganizationName = "St Mary" };
            var known = await Service().ResolveAsync(new ShareTokenDTO { Token = "abc" });

            Assert.Equal(ErrorCodes.NotFound, unknown.StatusCode);
            Assert.Equal(DonorMessages.ShareLinkInvalid, unknown.StatusMessage);
            Assert.Null(unknown.ResultData);
            Assert.Equal(ErrorCodes.Success, known.StatusCode);
            Assert.Same(_repository.Names, known.ResultData);
            Assert.Equal([HashEncryption.Sha256Hex("abc"), HashEncryption.Sha256Hex("abc")], _repository.Hashes);
        }

        /// <summary>Every outcome of an accept maps to its status and message; only Done returns the event to open.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)EventShareOutcome.Done, ErrorCodes.Success, DonorMessages.ShareAccepted)]
        [InlineData((int)EventShareOutcome.NotFound, ErrorCodes.NotFound, DonorMessages.ShareLinkInvalid)]
        [InlineData((int)EventShareOutcome.MembershipRemoved, ErrorCodes.Forbidden, DonorMessages.ShareMembershipRemoved)]
        [InlineData((int)EventShareOutcome.NotGlobal, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AcceptAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AcceptAsync(new ShareTokenDTO { Token = "abc" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome == (int)EventShareOutcome.Done, result.ResultData is ShareAcceptResult);
            Assert.Equal(HashEncryption.Sha256Hex("abc"), Assert.Single(_repository.Hashes));
        }

        /// <summary>Every method answers 500 when the repository fails, and no log line holds the token.</summary>
        [Fact]
        public async Task AllMethods_RepositoryThrows_ReturnInternalServerErrorWithoutTheToken()
        {
            _repository.Throws = true;
            const string token = "SecretTokenValueThatMustNotBeLogged";

            ResultArgs[] results =
            [
                await Service().GetGroupsAsync(new EventShareKeyDTO { EventId = 27 }),
                await Service().GetGroupSharedEventsAsync(new GroupSharedEventQueryDTO()),
                await Service().CreateLinkAsync(new ShareLinkDTO { EventId = 27, Channel = 1 }),
                await Service().ShareByEmailAsync(new ShareEmailDTO { EventId = 27, Emails = ["one@e2e.catholicconnect.local"], Content = "Join us" }),
                await Service().ShareToGroupsAsync(new ShareGroupsDTO { EventId = 27, GroupIds = [17] }),
                await Service().ResolveAsync(new ShareTokenDTO { Token = token }),
                await Service().AcceptAsync(new ShareTokenDTO { Token = token })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.DoesNotContain(_logger.Messages, message => message.Contains(token, StringComparison.Ordinal) || message.Contains('@', StringComparison.Ordinal));
        }
    }
}
