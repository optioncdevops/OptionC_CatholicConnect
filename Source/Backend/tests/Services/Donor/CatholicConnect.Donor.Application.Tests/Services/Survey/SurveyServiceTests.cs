namespace CatholicConnect.Donor.Application.Tests.Services.Survey
{
    /// <summary>
    /// Tests of SurveyService: the reads; the editor's 404; the image read (file, missing file, out of scope) and its media type; Create (an
    /// Admin without an event is 400; every outcome); Update and Delete outcomes; the upload (stored under a server name, the previous file
    /// deleted, the new file deleted again when refused); a 500 for every exception.
    /// </summary>
    public class SurveyServiceTests
    {
        private readonly FakeSurveyRepository _repository = new();

        private readonly FakeFileHandler _files = new();

        /// <summary>Builds the service as an Admin (role 2) of organisation 1040.</summary>
        /// <param name="role">The role.</param>
        /// <returns>The service.</returns>
        private SurveyService Service(DonorRole role = DonorRole.Admin)
        {
            return new SurveyService(_repository, _files, new UserContextData { UserId = 12, OrganizationId = 1040, RoleId = (int)role }, NullLogger<SurveyService>.Instance);
        }

        /// <summary>The reads answer 200 with their data.</summary>
        [Fact]
        public async Task Reads_Success_ReturnData()
        {
            ResultArgs[] results = [await Service().GetListAsync(new SurveyQueryDTO()), await Service().GetEventPickerAsync(), await Service().GetDefaultSurveyEventsAsync(new SurveyQueryDTO()), await Service(DonorRole.SuperAdmin).GetDefaultAsync(), await Service().GetByIdAsync(new SurveyKeyDTO { SurveyId = 4 })];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
                Assert.NotNull(result.ResultData);
            });
            Assert.Equal(2, Assert.IsType<DefaultSurveyResult>(results[3].ResultData).SurveyId);
        }

        /// <summary>A survey out of scope answers 404 "No Record Found.".</summary>
        [Fact]
        public async Task GetByIdAsync_OutOfScope_ReturnsNotFound()
        {
            _repository.Survey = null;

            var result = await Service().GetByIdAsync(new SurveyKeyDTO { SurveyId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>The image is read from the SurveyImage folder with the media type of its extension; no name or no file is 404.</summary>
        /// <param name="name">The stored name.</param>
        /// <param name="type">The expected media type.</param>
        [Theory]
        [InlineData("4_a.png", "image/png")]
        [InlineData("4_a.jpg", "image/jpeg")]
        [InlineData("4_a.gif", "image/gif")]
        public async Task GetImageAsync_File_ReturnsItsType(string name, string type)
        {
            _repository.ImageName = name;
            _files.Files[$"{DonorFilePaths.SurveyImageFolder}/{name}"] = [1, 2, 3];

            var result = await Service().GetImageAsync(new SurveyKeyDTO { SurveyId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(type, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        /// <summary>No image name (out of scope) and a name without its file (a legacy image) answer 404.</summary>
        [Fact]
        public async Task GetImageAsync_NoNameOrNoFile_ReturnsNotFound()
        {
            var noName = await Service().GetImageAsync(new SurveyKeyDTO { SurveyId = 4 });
            _repository.ImageName = "legacy.jpg";
            var noFile = await Service().GetImageAsync(new SurveyKeyDTO { SurveyId = 4 });

            Assert.Equal(ErrorCodes.NotFound, noName.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, noFile.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, noFile.StatusMessage);
        }

        /// <summary>An Admin's create without an event answers 400 "Select An Event." and does not reach the repository; the SuperAdmin needs none.</summary>
        [Fact]
        public async Task CreateAsync_AdminWithoutEvent_ReturnsBadRequest()
        {
            var admin = await Service().CreateAsync(new SurveyCreateDTO { SurveyTitle = "T" });
            var superAdmin = await Service(DonorRole.SuperAdmin).CreateAsync(new SurveyCreateDTO { SurveyTitle = "T" });

            Assert.Equal(ErrorCodes.BadRequest, admin.StatusCode);
            Assert.Equal(DonorMessages.SurveyEventRequired, admin.StatusMessage);
            Assert.Equal(ErrorCodes.Created, superAdmin.StatusCode);
            Assert.Equal([nameof(ISurveyRepository.CreateAsync)], _repository.Calls);
        }

        /// <summary>Every outcome of a create maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)SurveyOutcome.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData((int)SurveyOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)SurveyOutcome.TitleExists, ErrorCodes.Conflict, DonorMessages.SurveyTitleExists)]
        [InlineData((int)SurveyOutcome.EventHasSurvey, ErrorCodes.Conflict, DonorMessages.SurveyEventHasSurvey)]
        [InlineData((int)SurveyOutcome.DefaultExists, ErrorCodes.Conflict, DonorMessages.SurveyDefaultExists)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().CreateAsync(new SurveyCreateDTO { EventId = 27, SurveyTitle = "T" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome == (int)SurveyOutcome.Done, result.ResultData is SurveySaveResult { SurveyId: 40 });
        }

        /// <summary>Every outcome of an update maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)SurveyOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData((int)SurveyOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)SurveyOutcome.TitleExists, ErrorCodes.Conflict, DonorMessages.SurveyTitleExists)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new SurveyUpdateDTO { SurveyId = 4, SurveyTitle = "T" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>Every outcome of a delete maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)SurveyOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData((int)SurveyOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)SurveyOutcome.HasAnswers, ErrorCodes.Conflict, DonorMessages.SurveyAnswered)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteAsync(new SurveyKeyDTO { SurveyId = 4 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>An upload stores the file under {surveyId}_{guid}.png in SurveyImage, records it and deletes the previous file.</summary>
        [Fact]
        public async Task UploadImageAsync_Done_StoresAndDeletesThePrevious()
        {
            _repository.PreviousImage = "4_old.png";
            _files.Files[$"{DonorFilePaths.SurveyImageFolder}/4_old.png"] = [1];

            var result = await Service().UploadImageAsync(new SurveyImageDTO { SurveyId = 4, File = TestFiles.Png("cover.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            string stored = Assert.IsType<string>(_repository.LastInput);
            Assert.Matches("^4_[0-9a-f]{32}\\.png$", stored);
            Assert.True(_files.Files.ContainsKey($"{DonorFilePaths.SurveyImageFolder}/{stored}"));
            Assert.Equal([$"{DonorFilePaths.SurveyImageFolder}/4_old.png"], _files.Deleted);
        }

        /// <summary>A refused upload (not the caller's survey) answers 404 and deletes the new file; no file answers 400.</summary>
        [Fact]
        public async Task UploadImageAsync_RefusedOrEmpty_CleansUp()
        {
            _repository.Outcome = (int)SurveyOutcome.NotFound;

            var refused = await Service().UploadImageAsync(new SurveyImageDTO { SurveyId = 99, File = TestFiles.Png("cover.png") });
            var empty = await Service().UploadImageAsync(new SurveyImageDTO { SurveyId = 4 });

            Assert.Equal(ErrorCodes.NotFound, refused.StatusCode);
            Assert.Single(_files.Deleted);
            Assert.Equal(ErrorCodes.BadRequest, empty.StatusCode);
            Assert.Equal(DonorMessages.ImageRequired, empty.StatusMessage);
        }

        /// <summary>An exception of the repository answers 500 "Internal Server Error." for every method.</summary>
        [Fact]
        public async Task AnyMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            ResultArgs[] results =
            [
                await Service().GetListAsync(new SurveyQueryDTO()),
                await Service().GetEventPickerAsync(),
                await Service().GetDefaultSurveyEventsAsync(new SurveyQueryDTO()),
                await Service().GetDefaultAsync(),
                await Service().GetByIdAsync(new SurveyKeyDTO()),
                await Service().GetImageAsync(new SurveyKeyDTO()),
                await Service().CreateAsync(new SurveyCreateDTO { EventId = 27 }),
                await Service().UploadImageAsync(new SurveyImageDTO { SurveyId = 4, File = TestFiles.Png("cover.png") }),
                await Service().UpdateAsync(new SurveyUpdateDTO()),
                await Service().DeleteAsync(new SurveyKeyDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
