namespace CatholicConnect.Donor.Application.Tests.Services.SurveyShare
{
    /// <summary>
    /// Tests of SurveyShareService: Send Survey (one distinct SHA-256 hash per new recipient, only the hashes stored, mail off logged with the
    /// count and the user only; nobody new; out of scope), the anonymous resolve and the open (the token hashed, one generic answer), the pickers,
    /// and a 500 for every exception.
    /// </summary>
    public class SurveyShareServiceTests
    {
        private readonly FakeSurveyReportRepository _repository = new();

        private readonly RecordingLogger<SurveyShareService> _logger = new();

        /// <summary>Builds the service as Admin 12 of organisation 1040.</summary>
        /// <returns>The service.</returns>
        private SurveyShareService Service()
        {
            return new SurveyShareService(_repository, new UserContextData { UserId = 12, OrganizationId = 1040, RoleId = 2 }, _logger);
        }

        /// <summary>A share with two new recipients stores two distinct hashes, answers 201 with the count, and logs the count and the user only.</summary>
        [Fact]
        public async Task ShareAsync_NewRecipients_StoresHashesAndLogsTheCount()
        {
            var result = await Service().ShareAsync(new SurveyShareDTO { SurveyId = 4, DonorIds = [7], GroupIds = [3] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.SurveyShared, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<SurveyShareSaveResult>(result.ResultData).RecipientCount);
            var save = Assert.Single(_repository.Saves);
            Assert.Equal([3], save.GroupIds);
            Assert.Equal([7, 8], save.Recipients.Select(recipient => recipient.DonorId));
            Assert.All(save.Recipients, recipient => Assert.Matches("^[0-9a-f]{64}$", recipient.TokenHash));
            Assert.NotEqual(save.Recipients[0].TokenHash, save.Recipients[1].TokenHash);
            string logged = Assert.Single(_logger.Messages);
            Assert.Contains("2", logged, StringComparison.Ordinal);
            Assert.Contains("12", logged, StringComparison.Ordinal);
            Assert.DoesNotContain("@", logged, StringComparison.Ordinal);
        }

        /// <summary>Nobody new answers 200 "already shared" without a log; out of scope answers 404 and saves nothing.</summary>
        [Fact]
        public async Task ShareAsync_NobodyNewOrOutOfScope_AnswersItsStatus()
        {
            _repository.Recipients = [];
            var nobody = await Service().ShareAsync(new SurveyShareDTO { SurveyId = 4, DonorIds = [7] });
            _repository.Outcome = (int)SurveyOutcome.NotFound;
            var outOfScope = await Service().ShareAsync(new SurveyShareDTO { SurveyId = 99, DonorIds = [7] });

            Assert.Equal(ErrorCodes.Success, nobody.StatusCode);
            Assert.Equal(DonorMessages.SurveyAlreadyShared, nobody.StatusMessage);
            Assert.Empty(_logger.Messages);
            Assert.Equal(ErrorCodes.NotFound, outOfScope.StatusCode);
            Assert.Single(_repository.Saves);
        }

        /// <summary>Resolve and Open hash the trimmed token; a link that is not valid answers 404 with the one generic text.</summary>
        [Fact]
        public async Task ResolveAndOpen_HashTheTokenAndAnswerGenerically()
        {
            var resolved = await Service().ResolveAsync(new ShareTokenDTO { Token = " abc " });
            var opened = await Service().OpenAsync(new ShareTokenDTO { Token = "abc" });
            _repository.InScope = false;
            var invalid = await Service().ResolveAsync(new ShareTokenDTO { Token = "abc" });
            var notMine = await Service().OpenAsync(new ShareTokenDTO { Token = "abc" });

            Assert.Equal(ErrorCodes.Success, resolved.StatusCode);
            Assert.Equal(27, Assert.IsType<SurveyShareOpenResult>(opened.ResultData).EventId);
            Assert.All(_repository.Hashes, hash => Assert.Equal(HashEncryption.Sha256Hex("abc"), hash));
            Assert.Equal(ErrorCodes.NotFound, invalid.StatusCode);
            Assert.Equal(DonorMessages.ShareLinkInvalid, invalid.StatusMessage);
            Assert.Equal(DonorMessages.ShareLinkInvalid, notMine.StatusMessage);
        }

        /// <summary>The pickers answer 200; an exception answers 500 for every method.</summary>
        [Fact]
        public async Task PickersAndExceptions_MapToTheirStatus()
        {
            Assert.Equal(ErrorCodes.Success, (await Service().GetDonorsAsync(new SurveySharePickerQueryDTO { SurveyId = 4 })).StatusCode);
            Assert.Equal(ErrorCodes.Success, (await Service().GetGroupsAsync(new SurveySharePickerQueryDTO { SurveyId = 4 })).StatusCode);

            _repository.Throws = true;
            ResultArgs[] results = [await Service().GetDonorsAsync(new SurveySharePickerQueryDTO()), await Service().GetGroupsAsync(new SurveySharePickerQueryDTO()), await Service().ShareAsync(new SurveyShareDTO()), await Service().ResolveAsync(new ShareTokenDTO { Token = "x" }), await Service().OpenAsync(new ShareTokenDTO { Token = "x" })];
            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }
    }
}
