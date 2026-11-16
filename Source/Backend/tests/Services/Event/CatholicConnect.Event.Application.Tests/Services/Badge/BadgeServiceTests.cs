namespace CatholicConnect.Event.Application.Tests.Services.Badge
{
    /// <summary>
    /// Tests for <see cref="BadgeService"/>: the people, the templates, one template, the background image, the preview and the print document (with and without a
    /// background), adding a template (with an image under a server-chosen name, the row removed when the file save fails, every code), deleting a template (the file
    /// removed after the row, a failed file delete only logged, every code), the unauthenticated refusals and the exception paths.
    /// </summary>
    public class BadgeServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A];

        private readonly FakeBadgeRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private BadgeService Service(UserContextData? user = null)
        {
            return new BadgeService(_repository, new BadgeHtmlBuilder(), _files, user ?? TestUsers.SignedIn(), NullLogger<BadgeService>.Instance);
        }

        private static BadgeTemplateDTO Template(IFormFile? image = null)
        {
            return new BadgeTemplateDTO { Title = "Gold", BodyText = "[NAME]", TextColor = "#000000", FontSize = 24, Alignment = 2, Image = image };
        }

        private static string Html(ResultArgs result)
        {
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(BadgeLimits.HtmlContentType, file.ContentType);
            return Encoding.UTF8.GetString(file.Content);
        }

        [Fact]
        public async Task GetBadgePeopleAsync_EventOfTheParish_ReturnsThePage()
        {
            var result = await Service().GetBadgePeopleAsync(new BadgePeopleQueryDTO { EventId = 5, Role = 1 });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.People, result.ResultData);
            Assert.Equal(5, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetBadgePeopleAsync_NotOfTheParishNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetBadgePeopleAsync(new BadgePeopleQueryDTO { EventId = 5 });
            _repository.People = null;
            var missing = await Service().GetBadgePeopleAsync(new BadgePeopleQueryDTO { EventId = 5 });
            _repository.Throws = true;
            var failed = await Service().GetBadgePeopleAsync(new BadgePeopleQueryDTO { EventId = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetBadgeTemplatesAsync_EventOfTheParish_ReturnsTheTemplates()
        {
            var result = await Service().GetBadgeTemplatesAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Templates, result.ResultData);
        }

        [Fact]
        public async Task GetBadgeTemplatesAsync_NotOfTheParishNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetBadgeTemplatesAsync(5);
            _repository.Templates = null;
            var missing = await Service().GetBadgeTemplatesAsync(5);
            _repository.Throws = true;
            var failed = await Service().GetBadgeTemplatesAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetBadgeTemplateByIdAsync_TemplateOrNone_AnswersSuccessOrNotFound()
        {
            var found = await Service().GetBadgeTemplateByIdAsync(5, 9);
            _repository.Template = null;
            var missing = await Service().GetBadgeTemplateByIdAsync(5, 9);
            _repository.Throws = true;
            var failed = await Service().GetBadgeTemplateByIdAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal((5, 9), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetBadgeTemplateImageAsync_StoredPng_ReturnsTheImageFromTheBadgeFolder()
        {
            _files.Files[$"{EventFilePaths.BadgeFolder}/back.png"] = _png;

            var result = await Service().GetBadgeTemplateImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal((EventFilePaths.PngContentType, _png), (file.ContentType, file.Content));
        }

        [Fact]
        public async Task GetBadgeTemplateImageAsync_StoredJpeg_AnswersJpegContentType()
        {
            _repository.File = new ContentSaveResult { Result = 1, FileName = "back.jpg" };
            _files.Files[$"{EventFilePaths.BadgeFolder}/back.jpg"] = [0xFF, 0xD8, 0xFF];

            var result = await Service().GetBadgeTemplateImageAsync(5, 9);

            Assert.Equal(EventFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetBadgeTemplateImageAsync_NoImageMissingFileNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var missingFile = await Service().GetBadgeTemplateImageAsync(5, 9);
            _repository.File = new ContentSaveResult();
            var noImage = await Service().GetBadgeTemplateImageAsync(5, 9);
            var anonymous = await Service(TestUsers.Anonymous()).GetBadgeTemplateImageAsync(5, 9);
            _repository.Throws = true;
            var failed = await Service().GetBadgeTemplateImageAsync(5, 9);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missingFile.StatusCode, missingFile.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, noImage.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task PreviewBadgeAsync_Template_ReturnsOneSampleBadgeWithoutAskingForPeople()
        {
            var result = await Service().PreviewBadgeAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            string html = Html(result);
            Assert.Contains(BadgeLimits.SampleName, html, StringComparison.Ordinal);
            Assert.DoesNotContain("Mary Jones", html, StringComparison.Ordinal);
            Assert.Empty(_repository.ReceivedKeys);
            Assert.Equal((5, 9), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task PreviewBadgeAsync_TemplateWithBackground_EmbedsTheImage()
        {
            _repository.PrintData!.Header.HasBackground = true;
            _files.Files[$"{EventFilePaths.BadgeFolder}/back.png"] = _png;

            var result = await Service().PreviewBadgeAsync(5, 9);

            Assert.Contains($"data:{EventFilePaths.PngContentType};base64,{Convert.ToBase64String(_png)}", Html(result), StringComparison.Ordinal);
        }

        [Fact]
        public async Task PreviewBadgeAsync_NoEventOrTemplateNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).PreviewBadgeAsync(5, 9);
            _repository.PrintData = null;
            var missing = await Service().PreviewBadgeAsync(5, 9);
            _repository.Throws = true;
            var failed = await Service().PreviewBadgeAsync(5, 9);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task PrintBadgesAsync_People_ReturnsTheirBadgesAndPassesTheKeys()
        {
            var input = new BadgePrintDTO { EventId = 5, TemplateId = 9, Keys = ["A41", "S3"] };

            var result = await Service().PrintBadgesAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Contains("Mary Jones", Html(result), StringComparison.Ordinal);
            Assert.Equal(["A41", "S3"], _repository.ReceivedKeys);
            Assert.Equal((5, 9), (_repository.ReceivedEventId, _repository.ReceivedId));
            Assert.DoesNotContain(nameof(IBadgeRepository.GetBadgeFileAsync), _repository.CallNames);
        }

        [Fact]
        public async Task PrintBadgesAsync_BackgroundFileMissing_PrintsWithoutTheImage()
        {
            _repository.PrintData!.Header.HasBackground = true;

            var result = await Service().PrintBadgesAsync(new BadgePrintDTO { EventId = 5, TemplateId = 9, Keys = ["A41"] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.DoesNotContain("background-image", Html(result), StringComparison.Ordinal);
        }

        [Fact]
        public async Task PrintBadgesAsync_NobodyOfTheEventNoTemplateNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var input = new BadgePrintDTO { EventId = 5, TemplateId = 9, Keys = ["A99"] };
            var anonymous = await Service(TestUsers.Anonymous()).PrintBadgesAsync(input);
            _repository.PrintData!.People = [];
            var nobody = await Service().PrintBadgesAsync(input);
            _repository.PrintData = null;
            var noTemplate = await Service().PrintBadgesAsync(input);
            _repository.Throws = true;
            var failed = await Service().PrintBadgesAsync(input);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (nobody.StatusCode, nobody.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, noTemplate.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task SaveBadgeTemplateAsync_WithoutImage_AnswersCreatedAndSavesNoFile()
        {
            var result = await Service().SaveBadgeTemplateAsync(5, Template());

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(9, result.ResultData);
            Assert.Null(_repository.ReceivedFileName);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveBadgeTemplateAsync_WithImage_SavesItUnderAServerChosenName()
        {
            var image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", "../../evil.PNG");

            var result = await Service().SaveBadgeTemplateAsync(5, Template(image));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            string fileName = Assert.IsType<string>(_repository.ReceivedFileName);
            Assert.Matches("^[0-9a-f]{32}\\.png$", fileName);
            Assert.Equal(_png, _files.Files[$"{EventFilePaths.BadgeFolder}/{fileName}"]);
        }

        [Fact]
        public async Task SaveBadgeTemplateAsync_FileSaveFails_RemovesTheRowAndAnswersInternalServerError()
        {
            _files.SaveThrows = true;
            var image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", "back.png");

            var result = await Service().SaveBadgeTemplateAsync(5, Template(image));

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Equal([nameof(IBadgeRepository.AddBadgeTemplateAsync), nameof(IBadgeRepository.DeleteBadgeTemplateAsync)], _repository.CallNames);
            Assert.Equal(9, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-23, ErrorCodes.Conflict, EventMessages.BadgeTitleExists)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveBadgeTemplateAsync_ProcedureRefuses_AnswersItsStatusAndSavesNoFile(int code, long status, string message)
        {
            _repository.Added = new ContentSaveResult { Result = code };
            var image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", "back.png");

            var result = await Service().SaveBadgeTemplateAsync(5, Template(image));

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveBadgeTemplateAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).SaveBadgeTemplateAsync(5, Template());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().SaveBadgeTemplateAsync(5, Template());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task DeleteBadgeTemplateAsync_Deleted_RemovesTheBackgroundFile()
        {
            var result = await Service().DeleteBadgeTemplateAsync(5, 9);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (result.StatusCode, result.StatusMessage));
            Assert.Equal([$"{EventFilePaths.BadgeFolder}/back.png"], _files.Deleted);
            Assert.Equal((5, 9), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeleteBadgeTemplateAsync_FileDeleteFails_StillAnswersSuccess()
        {
            _files.DeleteThrows = true;

            var result = await Service().DeleteBadgeTemplateAsync(5, 9);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-24, ErrorCodes.Conflict, EventMessages.BadgeSystemTemplate)]
        [InlineData(-23, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteBadgeTemplateAsync_ProcedureRefuses_AnswersItsStatusAndKeepsTheFile(int code, long status, string message)
        {
            _repository.Deleted = new ContentSaveResult { Result = code, FileName = "back.png" };

            var result = await Service().DeleteBadgeTemplateAsync(5, 1);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteBadgeTemplateAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).DeleteBadgeTemplateAsync(5, 9);
            _repository.Throws = true;
            var failed = await Service().DeleteBadgeTemplateAsync(5, 9);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Empty(_files.Deleted);
        }
    }
}
