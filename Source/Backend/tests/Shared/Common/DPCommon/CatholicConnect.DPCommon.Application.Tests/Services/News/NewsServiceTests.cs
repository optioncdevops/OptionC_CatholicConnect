namespace CatholicConnect.DPCommon.Application.Tests.Services.News
{
    /// <summary>
    /// Tests for <see cref="NewsService"/>: every outcome of the list, the read, the options, the banner and file reads, the add, the update, the delete and the banner
    /// and file uploads and removals with their exact status code and message; the portal fixed by the controller (a token of the other portal is refused with Forbidden before any data is read), the right read on that portal's feature and passed as canManage; uploads written only to an editable item; the
    /// sanitized description; the Parish portal's audience parishes cleared; the file life cycle (stored under a server-chosen name with the type of the bytes, the
    /// replaced or removed file deleted, the new file deleted on a refusal or failure); the unauthenticated refusal and the exception path.
    /// </summary>
    public class NewsServiceTests
    {
        private const NewsPortal Portal = NewsPortal.Parish;

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private readonly FakeNewsRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();
        private readonly FakeSmtpMailService _mail = new();

        private NewsService Service(UserContextData? user = null)
        {
            return new NewsService(_repository, _files, _mail, user ?? TestUsers.SignedIn(), NullLogger<NewsService>.Instance);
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
            _repository.Item = new NewsDetailResult { Item = new NewsResult { Id = 4, IsEditable = true } };
        }

        private static NewsDTO Form()
        {
            return new NewsDTO { CategoryId = 1, NewsType = 2, Title = "T", NewsDate = "2026-11-23", ShortDescription = "S", Description = "<p>Hi</p><script>alert(1)</script>", Status = 2, PublishAt = DateTimeOffset.UtcNow, AllParishes = false, ParishIds = [4, 5] };
        }

        [Fact]
        public async Task GetListAsync_ReadWrite_ReturnsThePageAndPassesCanManage()
        {
            _repository.Page = new PagedResult<NewsListResult> { Items = [new NewsListResult { Id = 3 }], TotalCount = 1 };
            var query = new NewsQueryDTO();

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

            await Service().GetListAsync(Portal, new NewsQueryDTO());

            Assert.False(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task GetListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetListAsync(Portal, new NewsQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(Portal, new NewsQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(Portal, null!));
        }

        [Fact]
        public async Task GetByIdAsync_Visible_ReturnsTheItem()
        {
            _repository.Item = new NewsDetailResult();

            var result = await Service().GetByIdAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Item, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetByIdAsync_NotVisible_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(Portal, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetByIdAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetByIdAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service().GetOptionsAsync(Portal);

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
            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetBannerAsync_StoredAndVisible_ReturnsTheImageInline()
        {
            _files.Files["News/b.png"] = _png;
            _repository.StoredFile = new NewsStoredFileResult { StoredName = "b.png", OriginalName = "x.png", ContentType = "image/png" };

            var result = await Service().GetBannerAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(string.Empty, file.FileName);
            Assert.Null(_repository.ReceivedFileId);
        }

        [Fact]
        public async Task GetBannerAsync_NotVisibleOrMissingFile_ReturnsNotFound()
        {
            var none = await Service().GetBannerAsync(Portal, 4);
            _repository.StoredFile = new NewsStoredFileResult { StoredName = "gone.png", ContentType = "image/png" };
            var missing = await Service().GetBannerAsync(Portal, 4);

            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, none.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        [Fact]
        public async Task GetBannerAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetBannerAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetBannerAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task GetFileAsync_Attachment_ReturnsTheFileWithItsName()
        {
            _files.Files["News/a.pdf"] = _pdf;
            _repository.StoredFile = new NewsStoredFileResult { StoredName = "a.pdf", OriginalName = "Bulletin.pdf", ContentType = "application/pdf" };

            var result = await Service().GetFileAsync(Portal, 4, 9);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("Bulletin.pdf", file.FileName);
            Assert.Equal(9, _repository.ReceivedFileId);
        }

        [Fact]
        public async Task GetFileAsync_Image_ReturnsItInline()
        {
            _files.Files["News/g.jpg"] = _jpeg;
            _repository.StoredFile = new NewsStoredFileResult { StoredName = "g.jpg", OriginalName = "g.jpg", ContentType = "image/jpeg" };

            var result = await Service().GetFileAsync(Portal, 4, 9);

            Assert.Equal(string.Empty, Assert.IsType<FileDownloadResult>(result.ResultData).FileName);
        }

        [Fact]
        public async Task GetFileAsync_NotFoundNoUserOrThrows_ReturnsTheirStatus()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetFileAsync(Portal, 4, 9)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetFileAsync(Portal, 4, 9)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetFileAsync(Portal, 4, 9)).StatusCode);
        }

        [Fact]
        public async Task AddAsync_Created_ReturnsTheIdAndSanitizesTheDescription()
        {
            _repository.Outcome = new NewsSaveResult { Result = 31 };
            var input = Form();

            var result = await Service(DioceseUser()).AddAsync(NewsPortal.Diocese, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.DoesNotContain("script", input.Description, StringComparison.OrdinalIgnoreCase);
            Assert.Equal([4, 5], input.ParishIds);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task AddAsync_ParishPortal_ClearsAllParishesAndTheParishes()
        {
            var input = Form();
            input.AllParishes = true;
            _repository.Outcome = new NewsSaveResult { Result = 31 };

            await Service().AddAsync(Portal, input);

            Assert.False(input.AllParishes);
            Assert.Empty(input.ParishIds);
        }

        [Theory]
        [InlineData(NewsSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid)]
        [InlineData(NewsSaveStatus.NewsTypeInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsTypeNotAllowed)]
        [InlineData(NewsSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid)]
        [InlineData(NewsSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid)]
        [InlineData(NewsSaveStatus.NotFound, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        public async Task AddAsync_Refused_ReturnsTheMappedAnswer(NewsSaveStatus status, int code, string message)
        {
            _repository.Outcome = new NewsSaveResult { Result = (int)status };

            var result = await Service(DioceseUser()).AddAsync(NewsPortal.Diocese, Form());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddAsync_Created_SendsTheCategoryAlertAndMailsEachRecipient()
        {
            _repository.Outcome = new NewsSaveResult { Result = 40 };
            _repository.AlertRecipients = [new NewsAlertRecipientResult { Email = "a@example.org", FirstName = "Ann" }, new NewsAlertRecipientResult { Email = "b@example.org" }];
            var form = Form();

            var result = await Service(DioceseUser()).AddAsync(NewsPortal.Diocese, form);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal([40], _repository.AlertedNewsIds);
            Assert.Equal(["a@example.org", "b@example.org"], _mail.Sent.Select(mail => mail.To));
            Assert.All(_mail.Sent, mail => Assert.Equal(DPCommonMessages.NewsAlertMailSubjectPrefix + form.Title, mail.Subject));
        }

        [Fact]
        public async Task AddAsync_AlertFails_StillReturnsCreated()
        {
            _repository.Outcome = new NewsSaveResult { Result = 40 };
            _repository.AlertThrows = true;

            var result = await Service(DioceseUser()).AddAsync(NewsPortal.Diocese, Form());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Empty(_mail.Sent);
        }

        [Fact]
        public async Task AddAsync_Refused_SendsNoAlert()
        {
            _repository.Outcome = new NewsSaveResult { Result = (int)NewsSaveStatus.CategoryInvalid };

            await Service(DioceseUser()).AddAsync(NewsPortal.Diocese, Form());

            Assert.Empty(_repository.AlertedNewsIds);
            Assert.Empty(_mail.Sent);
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
        public async Task UpdateAsync_Done_ReturnsUpdated()
        {
            var input = new NewsUpdateDTO { Id = 8, Description = "<b>x</b>" };

            var result = await Service().UpdateAsync(Portal, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(NewsSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(NewsSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid)]
        [InlineData(NewsSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid)]
        public async Task UpdateAsync_Refused_ReturnsTheMappedAnswer(NewsSaveStatus status, int code, string message)
        {
            _repository.Outcome = new NewsSaveResult { Result = (int)status };

            var result = await Service().UpdateAsync(Portal, new NewsUpdateDTO { Id = 8 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateAsync(Portal, new NewsUpdateDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateAsync(Portal, new NewsUpdateDTO())).StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_DoneOrNotFound_ReturnsTheirAnswer()
        {
            var done = await Service().DeleteAsync(Portal, 8);
            _repository.Outcome = new NewsSaveResult { Result = 0 };
            var missing = await Service().DeleteAsync(Portal, 8);

            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, done.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        [Fact]
        public async Task DeleteAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteAsync(Portal, 8)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAsync(Portal, 8)).StatusCode);
        }

        [Fact]
        public async Task UploadBannerAsync_Png_StoresItAndRemovesThePreviousBanner()
        {
            EditableItem();
            _repository.BannerOutcome = new NewsBannerChangeResult { Result = 1, PreviousStoredName = "old.jpg" };

            var result = await Service().UploadBannerAsync(Portal, new NewsBannerUploadDTO { NewsId = 4, File = File(_png, "banner.JPG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsBannerUploaded, result.StatusMessage);
            var stored = Assert.IsType<NewsFileStoreDTO>(_repository.ReceivedArgument);
            Assert.EndsWith(".png", stored.StoredName, StringComparison.Ordinal);
            Assert.Equal("banner.JPG", stored.OriginalName);
            Assert.True(_files.Files.ContainsKey($"News/{stored.StoredName}"));
            Assert.Equal(["News/old.jpg"], _files.Deleted);
        }

        [Fact]
        public async Task UploadBannerAsync_RefusedAtTheSave_RemovesTheNewFileAndReturnsNotFound()
        {
            EditableItem();
            _repository.BannerOutcome = new NewsBannerChangeResult { Result = 0 };

            var result = await Service().UploadBannerAsync(Portal, new NewsBannerUploadDTO { NewsId = 4, File = File(_jpeg, "b.jpg") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task UploadBannerAsync_NotAnImage_ReturnsBadRequestWithoutStoring()
        {
            var result = await Service().UploadBannerAsync(Portal, new NewsBannerUploadDTO { NewsId = 4, File = File(_pdf, "b.png") });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsImageInvalidType, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task UploadBannerAsync_SaveFails_RemovesTheNewFileAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UploadBannerAsync(Portal, new NewsBannerUploadDTO { NewsId = 4, File = File(_png, "b.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadBannerAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadBannerAsync(Portal, new NewsBannerUploadDTO { NewsId = 4, File = File(_png, "b.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadFileAsync_Attachment_StoresAPdfAndReturnsTheFileId()
        {
            EditableItem();
            _repository.Outcome = new NewsSaveResult { Result = 12 };

            var result = await Service().UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 2, File = File(_pdf, "Bulletin.pdf") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsFileUploaded, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            var stored = Assert.IsType<NewsFileStoreDTO>(_repository.ReceivedArgument);
            Assert.Equal("application/pdf", stored.ContentType);
            Assert.Equal(2, stored.Kind);
            Assert.Equal(_pdf.Length, stored.SizeBytes);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadFileAsync_TypeDoesNotMatchTheKind_ReturnsBadRequest()
        {
            var image = await Service().UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 1, File = File(_pdf, "x.png") });
            var attachment = await Service().UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 2, File = File(_png, "x.pdf") });

            Assert.Equal(ErrorCodes.BadRequest, image.StatusCode);
            Assert.Equal(DPCommonMessages.NewsImageInvalidType, image.StatusMessage);
            Assert.Equal(ErrorCodes.BadRequest, attachment.StatusCode);
            Assert.Equal(DPCommonMessages.NewsAttachmentInvalidType, attachment.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Theory]
        [InlineData(NewsSaveStatus.TooManyFiles, ErrorCodes.BadRequest, DPCommonMessages.NewsTooManyFiles)]
        [InlineData(NewsSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task UploadFileAsync_Refused_RemovesTheNewFile(NewsSaveStatus status, int code, string message)
        {
            EditableItem();
            _repository.Outcome = new NewsSaveResult { Result = (int)status };

            var result = await Service().UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 1, File = File(_jpeg, "g.jpg") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadFileAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 1, File = File(_png, "g.png") })).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 1, File = File(_png, "g.png") })).StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task RemoveBannerAsync_Done_RemovesTheFile()
        {
            _repository.BannerOutcome = new NewsBannerChangeResult { Result = 1, PreviousStoredName = "b.png" };

            var result = await Service().RemoveBannerAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsBannerRemoved, result.StatusMessage);
            Assert.Equal(["News/b.png"], _files.Deleted);
            Assert.Equal(string.Empty, Assert.IsType<NewsFileStoreDTO>(_repository.ReceivedArgument).StoredName);
        }

        [Fact]
        public async Task RemoveBannerAsync_NoBannerNoUserOrThrows_ReturnsTheirStatus()
        {
            _repository.BannerOutcome = new NewsBannerChangeResult { Result = 0 };
            Assert.Equal(ErrorCodes.NotFound, (await Service().RemoveBannerAsync(Portal, 4)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).RemoveBannerAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().RemoveBannerAsync(Portal, 4)).StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteFileAsync_Done_RemovesTheFileAndACleanupFailureIsIgnored()
        {
            _repository.FileOutcome = new NewsFileRemoveResult { Result = 1, StoredName = "g.jpg" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteFileAsync(Portal, 4, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(9, _repository.ReceivedFileId);
        }

        [Fact]
        public async Task DeleteFileAsync_NotFoundNoUserOrThrows_ReturnsTheirStatus()
        {
            _repository.FileOutcome = new NewsFileRemoveResult { Result = 0 };
            Assert.Equal(ErrorCodes.NotFound, (await Service().DeleteFileAsync(Portal, 4, 9)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteFileAsync(Portal, 4, 9)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteFileAsync(Portal, 4, 9)).StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task EveryMethod_ParishTokenOnTheDiocesePortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(TestUsers.SignedIn()), NewsPortal.Diocese);
        }

        [Fact]
        public async Task EveryMethod_DioceseTokenOnTheParishPortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(DioceseUser()), NewsPortal.Parish);
        }

        private async Task AssertForbidden(NewsService service, NewsPortal portal)
        {
            var answers = new List<ResultArgs>
            {
                await service.GetListAsync(portal, new NewsQueryDTO()),
                await service.GetByIdAsync(portal, 4),
                await service.GetOptionsAsync(portal),
                await service.GetBannerAsync(portal, 4),
                await service.GetFileAsync(portal, 4, 9),
                await service.AddAsync(portal, Form()),
                await service.UploadBannerAsync(portal, new NewsBannerUploadDTO { NewsId = 4, File = File(_png, "b.png") }),
                await service.UploadFileAsync(portal, new NewsFileUploadDTO { NewsId = 4, Kind = 1, File = File(_png, "g.png") }),
                await service.UpdateAsync(portal, new NewsUpdateDTO { Id = 4 }),
                await service.DeleteAsync(portal, 4),
                await service.RemoveBannerAsync(portal, 4),
                await service.DeleteFileAsync(portal, 4, 9)
            };

            Assert.All(answers, answer => Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (answer.StatusCode, answer.StatusMessage)));
            Assert.Empty(_repository.Calls);
            Assert.Null(_repository.ReceivedPortal);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DiocesePortal_DioceseToken_ReadsTheDioceseRight()
        {
            await Service(DioceseUser()).GetListAsync(NewsPortal.Diocese, new NewsQueryDTO());

            Assert.Equal(NewsPortal.Diocese, _repository.ReceivedPortal);
        }

        [Fact]
        public async Task Uploads_ItemNotEditable_WriteNoFileAndReturnNotFound()
        {
            _repository.Item = new NewsDetailResult { Item = new NewsResult { Id = 4, IsEditable = false } };

            var banner = await Service().UploadBannerAsync(Portal, new NewsBannerUploadDTO { NewsId = 4, File = File(_png, "b.png") });
            var file = await Service().UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 2, File = File(_pdf, "a.pdf") });
            _repository.Item = null;
            var missing = await Service().UploadFileAsync(Portal, new NewsFileUploadDTO { NewsId = 4, Kind = 2, File = File(_pdf, "a.pdf") });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (banner.StatusCode, banner.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, file.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
            Assert.DoesNotContain(nameof(INewsRepository.SetBannerAsync), _repository.Calls);
            Assert.DoesNotContain(nameof(INewsRepository.AddFileAsync), _repository.Calls);
        }

        [Fact]
        public async Task ReadFileTypeAsync_Signatures_GiveTheStoredTypeOrNull()
        {
            Assert.Equal((".png", "image/png"), await NewsService.ReadFileTypeAsync(File(_png, "a.jpg")));
            Assert.Equal((".jpg", "image/jpeg"), await NewsService.ReadFileTypeAsync(File(_jpeg, "a.png")));
            Assert.Equal((".pdf", "application/pdf"), await NewsService.ReadFileTypeAsync(File(_pdf, "a.txt")));
            Assert.Null(await NewsService.ReadFileTypeAsync(File([1, 2, 3], "a.png")));
        }

        [Fact]
        public void MapRefusal_Done_IsAFailure()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), NewsService.MapRefusal(NewsSaveStatus.Done, ErrorCodes.NotFound, ErrorMessages.NoRecordFound));
        }
    }
}
