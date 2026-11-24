namespace CatholicConnect.DPCommon.Application.Tests.Services.Newsletter
{
    /// <summary>
    /// Tests for <see cref="NewsletterService"/>: every outcome of the list, the read, the options, the cover and issue file reads, the add, the update, the current-issue
    /// switch, the delete and the cover and issue file uploads and removals with their exact status code and message; the portal fixed by the controller (a token of the other
    /// portal is refused with Forbidden before any data is read), the right read on that portal's Newsletter feature and passed as canManage; uploads written only to an editable
    /// newsletter; the form rules (the Parish portal's parishes, the external link of a File newsletter); the issue file life cycle (any of PDF, PNG or JPEG, the replaced file
    /// deleted, publishing without a file and removing the file of a Published File newsletter refused); the unauthenticated refusal and the exception path.
    /// </summary>
    public class NewsletterServiceTests
    {
        private const NewsletterPortal Portal = NewsletterPortal.Parish;

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private readonly FakeNewsletterRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private NewsletterService Service(UserContextData? user = null)
        {
            return new NewsletterService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<NewsletterService>.Instance);
        }

        private static UserContextData DioceseUser()
        {
            return new UserContextData { UserId = 5, DioceseId = 1, ParishId = 0, RoleId = 1 };
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        private void EditableItem()
        {
            _repository.Item = new NewsletterDetailResult { Item = new NewsletterResult { Id = 4, IsEditable = true } };
        }

        private static NewsletterDTO Form()
        {
            return new NewsletterDTO
            {
                PublicationId = 1,
                Title = "Summer Magazine",
                IssuePeriod = "Summer 2026",
                IssueDate = "2026-06-01",
                SourceType = 2,
                ExternalUrl = "https://issuu.example/summer",
                IsCurrent = true,
                Status = 2,
                PublishAt = DateTimeOffset.UtcNow,
                AllParishes = false,
                ParishIds = [4, 5]
            };
        }

        [Fact]
        public async Task GetListAsync_ReadWrite_ReturnsThePageAndPassesCanManage()
        {
            _repository.Page = new PagedResult<NewsletterListResult> { Items = [new NewsletterListResult { Id = 3 }], TotalCount = 1 };
            var query = new NewsletterQueryDTO { IsCurrent = true, Year = 2026 };

            var result = await Service().GetListAsync(Portal, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(Portal, _repository.ReceivedPortal);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task GetListAsync_ReadOnly_PassesCanManageFalse()
        {
            _repository.AccessRight = 2;

            await Service().GetListAsync(Portal, new NewsletterQueryDTO());

            Assert.False(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task GetListAsync_NoUserThrowsOrNullQuery_ReturnsTheirAnswer()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetListAsync(Portal, new NewsletterQueryDTO());
            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (anonymous.StatusCode, anonymous.StatusMessage));
            Assert.Empty(_repository.Calls);
            _repository.Throws = true;
            var failed = await Service().GetListAsync(Portal, new NewsletterQueryDTO());
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(Portal, null!));
        }

        [Fact]
        public async Task GetByIdAsync_Visible_ReturnsTheNewsletter()
        {
            _repository.Item = new NewsletterDetailResult { Files = [new NewsletterFileResult { Id = 9, Kind = 2 }] };

            var result = await Service().GetByIdAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<NewsletterDetailResult>(result.ResultData).Files);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetByIdAsync_NotVisibleNoUserOrThrows_ReturnsTheirStatus()
        {
            var missing = await Service().GetByIdAsync(Portal, 4);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetByIdAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetByIdAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service(DioceseUser()).GetOptionsAsync(NewsletterPortal.Diocese);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetOptionsAsync(Portal)).StatusCode);
            _repository.Throws = true;
            var result = await Service().GetOptionsAsync(Portal);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
        }

        [Fact]
        public async Task GetCoverAsync_StoredAndVisible_ReturnsTheImageInline()
        {
            _files.Files["Newsletters/c.png"] = _png;
            _repository.StoredFile = new NewsletterStoredFileResult { StoredName = "c.png", OriginalName = "x.png", ContentType = "image/png" };

            var result = await Service().GetCoverAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(string.Empty, file.FileName);
            Assert.Null(_repository.ReceivedKind);
        }

        [Fact]
        public async Task GetCoverAsync_NotVisibleMissingNoUserOrThrows_ReturnsTheirStatus()
        {
            var none = await Service().GetCoverAsync(Portal, 4);
            _repository.StoredFile = new NewsletterStoredFileResult { StoredName = "gone.png", ContentType = "image/png" };
            var missing = await Service().GetCoverAsync(Portal, 4);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (none.StatusCode, none.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetCoverAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetCoverAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task GetIssueFileAsync_Pdf_ReturnsItWithItsNameAnImageInlineAndAnEmptyNameFallsBackToTheStoredName()
        {
            _files.Files["Newsletters/f.pdf"] = _pdf;
            _repository.StoredFile = new NewsletterStoredFileResult { StoredName = "f.pdf", OriginalName = "Summer.pdf", ContentType = "application/pdf" };
            var pdf = await Service().GetIssueFileAsync(Portal, 4);
            _repository.StoredFile = new NewsletterStoredFileResult { StoredName = "f.pdf", OriginalName = " ", ContentType = "application/pdf" };
            var unnamed = await Service().GetIssueFileAsync(Portal, 4);
            _files.Files["Newsletters/g.jpg"] = _jpeg;
            _repository.StoredFile = new NewsletterStoredFileResult { StoredName = "g.jpg", OriginalName = "g.jpg", ContentType = "image/jpeg" };
            var image = await Service().GetIssueFileAsync(Portal, 4);

            Assert.Equal("Summer.pdf", Assert.IsType<FileDownloadResult>(pdf.ResultData).FileName);
            Assert.Equal("f.pdf", Assert.IsType<FileDownloadResult>(unnamed.ResultData).FileName);
            Assert.Equal(string.Empty, Assert.IsType<FileDownloadResult>(image.ResultData).FileName);
            Assert.Equal(NewsletterFileKind.IssueFile, _repository.ReceivedKind);
        }

        [Fact]
        public async Task GetIssueFileAsync_NotFoundNoUserOrThrows_ReturnsTheirStatus()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetIssueFileAsync(Portal, 4)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetIssueFileAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetIssueFileAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task AddAsync_Created_ReturnsTheIdAndKeepsTheDiocesePortalAudience()
        {
            _repository.Outcome = new NewsletterSaveResult { Result = 31 };
            var input = Form();

            var result = await Service(DioceseUser()).AddAsync(NewsletterPortal.Diocese, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.Equal([4, 5], input.ParishIds);
            Assert.Equal("https://issuu.example/summer", input.ExternalUrl);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task AddAsync_ParishPortalAndAFileNewsletter_ClearTheParishesAndTheLink()
        {
            var input = Form();
            input.AllParishes = true;
            input.SourceType = 1;
            _repository.Outcome = new NewsletterSaveResult { Result = 31 };

            await Service().AddAsync(Portal, input);

            Assert.False(input.AllParishes);
            Assert.Empty(input.ParishIds);
            Assert.Null(input.ExternalUrl);
        }

        [Theory]
        [InlineData(NewsletterSaveStatus.PublicationInvalid, ErrorCodes.UnprocessableEntity, "The Selected Publication Is Not Valid.")]
        [InlineData(NewsletterSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid)]
        [InlineData(NewsletterSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid)]
        [InlineData(NewsletterSaveStatus.FileRequired, ErrorCodes.UnprocessableEntity, "Upload The Newsletter File Before Publishing.")]
        [InlineData(NewsletterSaveStatus.NotFound, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        public async Task AddAsync_Refused_ReturnsTheMappedAnswer(NewsletterSaveStatus status, int code, string message)
        {
            _repository.Outcome = new NewsletterSaveResult { Result = (int)status };

            var result = await Service(DioceseUser()).AddAsync(NewsletterPortal.Diocese, Form());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).AddAsync(Portal, Form())).StatusCode);
            Assert.Empty(_repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().AddAsync(Portal, Form())).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(Portal, null!));
        }

        [Fact]
        public async Task UpdateAsync_Done_ReturnsUpdatedAndAppliesTheFormRules()
        {
            var input = new NewsletterUpdateDTO { Id = 8, SourceType = 1, ExternalUrl = "https://x.example" };

            var result = await Service().UpdateAsync(Portal, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(input.ExternalUrl);
        }

        [Theory]
        [InlineData(NewsletterSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(NewsletterSaveStatus.PublicationInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsletterPublicationInvalid)]
        [InlineData(NewsletterSaveStatus.FileRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsletterFileRequiredToPublish)]
        public async Task UpdateAsync_Refused_ReturnsTheMappedAnswer(NewsletterSaveStatus status, int code, string message)
        {
            _repository.Outcome = new NewsletterSaveResult { Result = (int)status };

            var result = await Service().UpdateAsync(Portal, new NewsletterUpdateDTO { Id = 8 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateAsync(Portal, new NewsletterUpdateDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateAsync(Portal, new NewsletterUpdateDTO())).StatusCode);
        }

        [Fact]
        public async Task SetCurrentAsync_DoneNotFoundNoUserOrThrows_ReturnsTheirAnswer()
        {
            var input = new NewsletterCurrentDTO { Id = 8, IsCurrent = true };
            var done = await Service().SetCurrentAsync(Portal, input);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.True(_repository.ReceivedCanManage);
            _repository.Outcome = new NewsletterSaveResult { Result = 0 };
            var missing = await Service().SetCurrentAsync(Portal, input);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (done.StatusCode, done.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).SetCurrentAsync(Portal, input)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SetCurrentAsync(Portal, input)).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SetCurrentAsync(Portal, null!));
        }

        [Fact]
        public async Task DeleteAsync_DoneNotFoundNoUserOrThrows_ReturnsTheirAnswer()
        {
            var done = await Service().DeleteAsync(Portal, 8);
            _repository.Outcome = new NewsletterSaveResult { Result = 0 };
            var missing = await Service().DeleteAsync(Portal, 8);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (done.StatusCode, done.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteAsync(Portal, 8)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAsync(Portal, 8)).StatusCode);
        }

        [Fact]
        public async Task UploadCoverAsync_Png_StoresItAndRemovesThePreviousCover()
        {
            EditableItem();
            _repository.ReplaceOutcome = new NewsletterFileReplaceResult { Result = 1, PreviousStoredName = "old.jpg" };

            var result = await Service().UploadCoverAsync(Portal, new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_png, "cover.JPG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Cover Uploaded Successfully.", result.StatusMessage);
            var stored = Assert.IsType<NewsletterFileStoreDTO>(_repository.ReceivedArgument);
            Assert.EndsWith(".png", stored.StoredName, StringComparison.Ordinal);
            Assert.Equal("cover.JPG", stored.OriginalName);
            Assert.True(_files.Files.ContainsKey($"Newsletters/{stored.StoredName}"));
            Assert.Equal(["Newsletters/old.jpg"], _files.Deleted);
        }

        [Fact]
        public async Task UploadCoverAsync_RefusedNotAnImageOrFails_StoresNothing()
        {
            EditableItem();
            _repository.ReplaceOutcome = new NewsletterFileReplaceResult { Result = 0 };
            var refused = await Service().UploadCoverAsync(Portal, new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_jpeg, "c.jpg") });
            var pdf = await Service().UploadCoverAsync(Portal, new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_pdf, "c.png") });
            _repository.Throws = true;
            var failed = await Service().UploadCoverAsync(Portal, new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_png, "c.png") });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (refused.StatusCode, refused.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, "Cover Must Be A PNG Or JPEG Image."), (pdf.StatusCode, pdf.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadIssueFileAsync_Pdf_StoresItAndRemovesTheReplacedFile()
        {
            EditableItem();
            _repository.ReplaceOutcome = new NewsletterFileReplaceResult { Result = 12, PreviousStoredName = "old-issue.pdf" };

            var result = await Service().UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "Summer.pdf") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsFileUploaded, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            var stored = Assert.IsType<NewsletterFileStoreDTO>(_repository.ReceivedArgument);
            Assert.Equal("application/pdf", stored.ContentType);
            Assert.Equal(_pdf.Length, stored.SizeBytes);
            Assert.Equal("Summer.pdf", stored.OriginalName);
            Assert.True(_files.Files.ContainsKey($"Newsletters/{stored.StoredName}"));
            Assert.Equal(["Newsletters/old-issue.pdf"], _files.Deleted);
        }

        [Fact]
        public async Task UploadIssueFileAsync_ImageIsAcceptedAndAnUnknownTypeIsRefused()
        {
            EditableItem();
            _repository.ReplaceOutcome = new NewsletterFileReplaceResult { Result = 13 };

            var image = await Service().UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_jpeg, "scan.jpg") });
            var unknown = await Service().UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File([1, 2, 3], "x.pdf") });

            Assert.Equal(ErrorCodes.Created, image.StatusCode);
            Assert.Equal("image/jpeg", Assert.IsType<NewsletterFileStoreDTO>(_repository.ReceivedArgument).ContentType);
            Assert.Equal((ErrorCodes.BadRequest, "Newsletter File Must Be A PDF, PNG Or JPEG File."), (unknown.StatusCode, unknown.StatusMessage));
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task UploadIssueFileAsync_RefusedNoUserOrThrows_RemovesTheNewFile()
        {
            EditableItem();
            _repository.ReplaceOutcome = new NewsletterFileReplaceResult { Result = 0 };
            var refused = await Service().UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "a.pdf") });
            var anonymous = await Service(TestUsers.Anonymous()).UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "a.pdf") });
            _repository.Throws = true;
            var failed = await Service().UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "a.pdf") });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (refused.StatusCode, refused.StatusMessage));
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task RemoveCoverAsync_Done_RemovesTheFile()
        {
            _repository.ReplaceOutcome = new NewsletterFileReplaceResult { Result = 1, PreviousStoredName = "c.png" };

            var result = await Service().RemoveCoverAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Cover Removed Successfully.", result.StatusMessage);
            Assert.Equal(["Newsletters/c.png"], _files.Deleted);
            Assert.Equal(string.Empty, Assert.IsType<NewsletterFileStoreDTO>(_repository.ReceivedArgument).StoredName);
        }

        [Fact]
        public async Task RemoveCoverAsync_NoCoverNoUserOrThrows_ReturnsTheirStatus()
        {
            _repository.ReplaceOutcome = new NewsletterFileReplaceResult { Result = 0 };
            Assert.Equal(ErrorCodes.NotFound, (await Service().RemoveCoverAsync(Portal, 4)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).RemoveCoverAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().RemoveCoverAsync(Portal, 4)).StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteIssueFileAsync_Done_RemovesTheFileAndACleanupFailureIsIgnored()
        {
            _repository.FileOutcome = new NewsletterFileRemoveResult { Result = 1, StoredName = "f.pdf" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteIssueFileAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteIssueFileAsync_PublishedFileNewsletter_IsRefusedAndKeepsTheFile()
        {
            _repository.FileOutcome = new NewsletterFileRemoveResult { Result = (int)NewsletterSaveStatus.FileRequired };

            var result = await Service().DeleteIssueFileAsync(Portal, 4);

            Assert.Equal((ErrorCodes.UnprocessableEntity, "The File Of A Published Newsletter Can Be Replaced But Not Removed."), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteIssueFileAsync_NotFoundNoUserOrThrows_ReturnsTheirStatus()
        {
            _repository.FileOutcome = new NewsletterFileRemoveResult { Result = 0 };
            Assert.Equal(ErrorCodes.NotFound, (await Service().DeleteIssueFileAsync(Portal, 4)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteIssueFileAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteIssueFileAsync(Portal, 4)).StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task EveryMethod_ParishTokenOnTheDiocesePortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(TestUsers.SignedIn()), NewsletterPortal.Diocese);
        }

        [Fact]
        public async Task EveryMethod_DioceseTokenOnTheParishPortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(DioceseUser()), NewsletterPortal.Parish);
        }

        private async Task AssertForbidden(NewsletterService service, NewsletterPortal portal)
        {
            var answers = new List<ResultArgs>
            {
                await service.GetListAsync(portal, new NewsletterQueryDTO()),
                await service.GetByIdAsync(portal, 4),
                await service.GetOptionsAsync(portal),
                await service.GetCoverAsync(portal, 4),
                await service.GetIssueFileAsync(portal, 4),
                await service.AddAsync(portal, Form()),
                await service.UploadCoverAsync(portal, new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_png, "c.png") }),
                await service.UploadIssueFileAsync(portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "f.pdf") }),
                await service.UpdateAsync(portal, new NewsletterUpdateDTO { Id = 4 }),
                await service.SetCurrentAsync(portal, new NewsletterCurrentDTO { Id = 4, IsCurrent = true }),
                await service.DeleteAsync(portal, 4),
                await service.RemoveCoverAsync(portal, 4),
                await service.DeleteIssueFileAsync(portal, 4)
            };

            Assert.All(answers, answer => Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (answer.StatusCode, answer.StatusMessage)));
            Assert.Empty(_repository.Calls);
            Assert.Null(_repository.ReceivedPortal);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task Uploads_NewsletterNotEditable_WriteNoFileAndReturnNotFound()
        {
            _repository.Item = new NewsletterDetailResult { Item = new NewsletterResult { Id = 4, IsEditable = false } };

            var cover = await Service().UploadCoverAsync(Portal, new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_png, "c.png") });
            var file = await Service().UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "a.pdf") });
            _repository.Item = null;
            var missing = await Service().UploadIssueFileAsync(Portal, new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_png, "a.png") });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (cover.StatusCode, cover.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, file.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
            Assert.DoesNotContain(nameof(INewsletterRepository.SetCoverAsync), _repository.Calls);
            Assert.DoesNotContain(nameof(INewsletterRepository.AddFileAsync), _repository.Calls);
        }

        [Fact]
        public void ApplyFormRules_NullInput_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => NewsletterService.ApplyFormRules(Portal, null!));
        }

        [Fact]
        public void MapRefusal_Done_IsAFailure()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), NewsletterService.MapRefusal(NewsletterSaveStatus.Done, ErrorCodes.NotFound, ErrorMessages.NoRecordFound));
        }
    }
}
