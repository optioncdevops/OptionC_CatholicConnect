namespace CatholicConnect.DPCommon.Application.Tests.Services.ChurchEvent
{
    /// <summary>
    /// Tests for <see cref="ChurchEventService"/>: every outcome of the list, the read, the options, the calendar, the banner and file reads, the add, the update, the delete
    /// and the banner and file uploads and removals with their exact status code and message; the portal fixed by the controller (a token of the other portal is refused with
    /// Forbidden before any data is read), the right read on that portal's Events feature and passed as canManage (a caller without it, a Diocese Calendar user among them,
    /// is never a manager); uploads written only to an editable event; the form rules (sanitized description, the Parish portal's parishes, the values a choice switches
    /// off); the flyer life cycle (any of PNG, JPEG or PDF, the replaced flyer deleted); the unauthenticated refusal and the exception path.
    /// </summary>
    public class ChurchEventServiceTests
    {
        private const ChurchEventPortal Portal = ChurchEventPortal.Parish;

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private readonly FakeChurchEventRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private ChurchEventService Service(UserContextData? user = null)
        {
            return new ChurchEventService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<ChurchEventService>.Instance);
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
            _repository.Item = new ChurchEventDetailResult { Item = new ChurchEventResult { Id = 4, IsEditable = true } };
        }

        private static ChurchEventDTO Form()
        {
            return new ChurchEventDTO
            {
                CategoryId = 1,
                Title = "T",
                StartDate = "2026-12-01",
                EndDate = "2026-12-01",
                IsAllDay = false,
                TimeFrom = "18:00",
                TimeTo = "20:00",
                Recurrence = 1,
                RecurrenceUntil = "2027-02-01",
                ShortDescription = "S",
                Description = "<p>Hi</p><script>alert(1)</script>",
                IsRegistrationRequired = true,
                RegistrationUrl = "https://register.example",
                RegistrationDeadline = "2026-11-30",
                Status = 2,
                PublishAt = DateTimeOffset.UtcNow,
                AllParishes = false,
                ParishIds = [4, 5]
            };
        }

        [Fact]
        public async Task GetListAsync_ReadWrite_ReturnsThePageAndPassesCanManage()
        {
            _repository.Page = new PagedResult<ChurchEventListResult> { Items = [new ChurchEventListResult { Id = 3 }], TotalCount = 1 };
            var query = new ChurchEventQueryDTO { When = 1 };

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

            await Service().GetListAsync(Portal, new ChurchEventQueryDTO());

            Assert.False(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task GetListAsync_NoUserThrowsOrNullQuery_ReturnsTheirAnswer()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetListAsync(Portal, new ChurchEventQueryDTO());
            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (anonymous.StatusCode, anonymous.StatusMessage));
            Assert.Empty(_repository.Calls);
            _repository.Throws = true;
            var failed = await Service().GetListAsync(Portal, new ChurchEventQueryDTO());
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(Portal, null!));
        }

        [Fact]
        public async Task GetByIdAsync_Visible_ReturnsTheEventWithItsRelatedEvents()
        {
            _repository.Item = new ChurchEventDetailResult { Related = [new ChurchEventSummaryResult { Id = 9, Title = "Next", StartDate = "2026-12-05", EndDate = "2026-12-05" }] };

            var result = await Service().GetByIdAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<ChurchEventDetailResult>(result.ResultData).Related);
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
        public async Task GetByIdAsync_CallerWithoutTheEventsRight_IsNeverAManager()
        {
            _repository.AccessRight = 0;
            _repository.Item = new ChurchEventDetailResult();

            await Service(DioceseUser()).GetByIdAsync(ChurchEventPortal.Diocese, 4);

            Assert.False(_repository.ReceivedCanManage);
            Assert.Equal(ChurchEventPortal.Diocese, _repository.ReceivedPortal);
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
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
        }

        [Fact]
        public async Task GetCalendarAsync_Range_ReturnsTheOccurrencesAndPassesTheRight()
        {
            _repository.AccessRight = 2;
            _repository.Occurrences = [new ChurchEventOccurrenceResult { EventId = 3, OccurrenceStart = "2026-12-01" }, new ChurchEventOccurrenceResult { EventId = 3, OccurrenceStart = "2026-12-08" }];
            var query = new ChurchEventCalendarQueryDTO { FromDate = "2026-12-01", ToDate = "2026-12-31", CategoryId = 2 };

            var result = await Service().GetCalendarAsync(Portal, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<List<ChurchEventOccurrenceResult>>(result.ResultData).Count);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.False(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task GetCalendarAsync_NoUserThrowsOrNullQuery_ReturnsTheirAnswer()
        {
            var query = new ChurchEventCalendarQueryDTO { FromDate = "2026-12-01", ToDate = "2026-12-31" };
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetCalendarAsync(Portal, query)).StatusCode);
            _repository.Throws = true;
            var failed = await Service().GetCalendarAsync(Portal, query);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCalendarAsync(Portal, null!));
        }

        [Fact]
        public async Task GetBannerAsync_StoredAndVisible_ReturnsTheImageInline()
        {
            _files.Files["Events/b.png"] = _png;
            _repository.StoredFile = new ChurchEventStoredFileResult { StoredName = "b.png", OriginalName = "x.png", ContentType = "image/png" };

            var result = await Service().GetBannerAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(string.Empty, file.FileName);
            Assert.Null(_repository.ReceivedFileId);
        }

        [Fact]
        public async Task GetBannerAsync_NotVisibleMissingNoUserOrThrows_ReturnsTheirStatus()
        {
            var none = await Service().GetBannerAsync(Portal, 4);
            _repository.StoredFile = new ChurchEventStoredFileResult { StoredName = "gone.png", ContentType = "image/png" };
            var missing = await Service().GetBannerAsync(Portal, 4);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (none.StatusCode, none.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetBannerAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetBannerAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task GetFileAsync_PdfFlyer_ReturnsItWithItsNameAndAnImageInline()
        {
            _files.Files["Events/f.pdf"] = _pdf;
            _repository.StoredFile = new ChurchEventStoredFileResult { StoredName = "f.pdf", OriginalName = "Flyer.pdf", ContentType = "application/pdf" };
            var pdf = await Service().GetFileAsync(Portal, 4, 9);
            _files.Files["Events/g.jpg"] = _jpeg;
            _repository.StoredFile = new ChurchEventStoredFileResult { StoredName = "g.jpg", OriginalName = "g.jpg", ContentType = "image/jpeg" };
            var image = await Service().GetFileAsync(Portal, 4, 9);

            Assert.Equal("Flyer.pdf", Assert.IsType<FileDownloadResult>(pdf.ResultData).FileName);
            Assert.Equal(string.Empty, Assert.IsType<FileDownloadResult>(image.ResultData).FileName);
            Assert.Equal(9, _repository.ReceivedFileId);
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
            _repository.Outcome = new ChurchEventSaveResult { Result = 31 };
            var input = Form();

            var result = await Service(DioceseUser()).AddAsync(ChurchEventPortal.Diocese, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.DoesNotContain("script", input.Description, StringComparison.OrdinalIgnoreCase);
            Assert.Equal([4, 5], input.ParishIds);
            Assert.Equal("18:00", input.TimeFrom);
            Assert.Equal("2027-02-01", input.RecurrenceUntil);
            Assert.Equal("https://register.example", input.RegistrationUrl);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task AddAsync_ParishPortal_ClearsAllParishesAndTheParishes()
        {
            var input = Form();
            input.AllParishes = true;
            _repository.Outcome = new ChurchEventSaveResult { Result = 31 };

            await Service().AddAsync(Portal, input);

            Assert.False(input.AllParishes);
            Assert.Empty(input.ParishIds);
        }

        [Fact]
        public async Task AddAsync_ChoicesSwitchedOff_ClearTheirValues()
        {
            var input = Form();
            input.IsAllDay = true;
            input.Recurrence = 0;
            input.IsRegistrationRequired = false;
            input.CostInfo = "Free";
            _repository.Outcome = new ChurchEventSaveResult { Result = 31 };

            await Service().AddAsync(Portal, input);

            Assert.Null(input.TimeFrom);
            Assert.Null(input.TimeTo);
            Assert.Null(input.RecurrenceUntil);
            Assert.Null(input.RegistrationUrl);
            Assert.Null(input.RegistrationDeadline);
            Assert.Equal("Free", input.CostInfo);
        }

        [Theory]
        [InlineData(ChurchEventSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid)]
        [InlineData(ChurchEventSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid)]
        [InlineData(ChurchEventSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid)]
        [InlineData(ChurchEventSaveStatus.NotFound, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        public async Task AddAsync_Refused_ReturnsTheMappedAnswer(ChurchEventSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ChurchEventSaveResult { Result = (int)status };

            var result = await Service(DioceseUser()).AddAsync(ChurchEventPortal.Diocese, Form());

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
            var input = new ChurchEventUpdateDTO { Id = 8, Description = "<b>x</b><script>y</script>", IsAllDay = true, TimeFrom = "09:00" };

            var result = await Service().UpdateAsync(Portal, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(input.TimeFrom);
            Assert.DoesNotContain("script", input.Description, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData(ChurchEventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ChurchEventSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid)]
        [InlineData(ChurchEventSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid)]
        public async Task UpdateAsync_Refused_ReturnsTheMappedAnswer(ChurchEventSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ChurchEventSaveResult { Result = (int)status };

            var result = await Service().UpdateAsync(Portal, new ChurchEventUpdateDTO { Id = 8 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateAsync(Portal, new ChurchEventUpdateDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateAsync(Portal, new ChurchEventUpdateDTO())).StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_DoneNotFoundNoUserOrThrows_ReturnsTheirAnswer()
        {
            var done = await Service().DeleteAsync(Portal, 8);
            _repository.Outcome = new ChurchEventSaveResult { Result = 0 };
            var missing = await Service().DeleteAsync(Portal, 8);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (done.StatusCode, done.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteAsync(Portal, 8)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAsync(Portal, 8)).StatusCode);
        }

        [Fact]
        public async Task UploadBannerAsync_Png_StoresItAndRemovesThePreviousBanner()
        {
            EditableItem();
            _repository.ReplaceOutcome = new ChurchEventFileReplaceResult { Result = 1, PreviousStoredName = "old.jpg" };

            var result = await Service().UploadBannerAsync(Portal, new ChurchEventBannerUploadDTO { EventId = 4, File = File(_png, "banner.JPG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsBannerUploaded, result.StatusMessage);
            var stored = Assert.IsType<ChurchEventFileStoreDTO>(_repository.ReceivedArgument);
            Assert.EndsWith(".png", stored.StoredName, StringComparison.Ordinal);
            Assert.Equal("banner.JPG", stored.OriginalName);
            Assert.True(_files.Files.ContainsKey($"Events/{stored.StoredName}"));
            Assert.Equal(["Events/old.jpg"], _files.Deleted);
        }

        [Fact]
        public async Task UploadBannerAsync_RefusedNotAnImageOrFails_StoresNothing()
        {
            EditableItem();
            _repository.ReplaceOutcome = new ChurchEventFileReplaceResult { Result = 0 };
            var refused = await Service().UploadBannerAsync(Portal, new ChurchEventBannerUploadDTO { EventId = 4, File = File(_jpeg, "b.jpg") });
            var pdf = await Service().UploadBannerAsync(Portal, new ChurchEventBannerUploadDTO { EventId = 4, File = File(_pdf, "b.png") });
            _repository.Throws = true;
            var failed = await Service().UploadBannerAsync(Portal, new ChurchEventBannerUploadDTO { EventId = 4, File = File(_png, "b.png") });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (refused.StatusCode, refused.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, DPCommonMessages.NewsImageInvalidType), (pdf.StatusCode, pdf.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadFileAsync_PdfFlyer_StoresItAndRemovesTheReplacedFlyer()
        {
            EditableItem();
            _repository.ReplaceOutcome = new ChurchEventFileReplaceResult { Result = 12, PreviousStoredName = "old-flyer.pdf" };

            var result = await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File(_pdf, "Flyer.pdf") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsFileUploaded, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            var stored = Assert.IsType<ChurchEventFileStoreDTO>(_repository.ReceivedArgument);
            Assert.Equal("application/pdf", stored.ContentType);
            Assert.Equal(2, stored.Kind);
            Assert.Equal(_pdf.Length, stored.SizeBytes);
            Assert.True(_files.Files.ContainsKey($"Events/{stored.StoredName}"));
            Assert.Equal(["Events/old-flyer.pdf"], _files.Deleted);
        }

        [Fact]
        public async Task UploadFileAsync_ImageFlyer_IsAccepted()
        {
            EditableItem();
            _repository.ReplaceOutcome = new ChurchEventFileReplaceResult { Result = 13 };

            var result = await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File(_jpeg, "flyer.jpg") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("image/jpeg", Assert.IsType<ChurchEventFileStoreDTO>(_repository.ReceivedArgument).ContentType);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadFileAsync_TypeDoesNotSuitTheKind_ReturnsBadRequest()
        {
            var image = await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_pdf, "x.png") });
            var flyer = await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File([1, 2, 3], "x.pdf") });

            Assert.Equal((ErrorCodes.BadRequest, DPCommonMessages.NewsImageInvalidType), (image.StatusCode, image.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, DPCommonMessages.ChurchEventFlyerInvalidType), (flyer.StatusCode, flyer.StatusMessage));
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
        }

        [Theory]
        [InlineData(ChurchEventSaveStatus.TooManyFiles, ErrorCodes.BadRequest, DPCommonMessages.ChurchEventTooManyImages)]
        [InlineData(ChurchEventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task UploadFileAsync_Refused_RemovesTheNewFile(ChurchEventSaveStatus status, int code, string message)
        {
            EditableItem();
            _repository.ReplaceOutcome = new ChurchEventFileReplaceResult { Result = (int)status };

            var result = await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_jpeg, "g.jpg") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadFileAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_png, "g.png") })).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_png, "g.png") })).StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task RemoveBannerAsync_Done_RemovesTheFile()
        {
            _repository.ReplaceOutcome = new ChurchEventFileReplaceResult { Result = 1, PreviousStoredName = "b.png" };

            var result = await Service().RemoveBannerAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsBannerRemoved, result.StatusMessage);
            Assert.Equal(["Events/b.png"], _files.Deleted);
            Assert.Equal(string.Empty, Assert.IsType<ChurchEventFileStoreDTO>(_repository.ReceivedArgument).StoredName);
        }

        [Fact]
        public async Task RemoveBannerAsync_NoBannerNoUserOrThrows_ReturnsTheirStatus()
        {
            _repository.ReplaceOutcome = new ChurchEventFileReplaceResult { Result = 0 };
            Assert.Equal(ErrorCodes.NotFound, (await Service().RemoveBannerAsync(Portal, 4)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).RemoveBannerAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().RemoveBannerAsync(Portal, 4)).StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteFileAsync_Done_RemovesTheFileAndACleanupFailureIsIgnored()
        {
            _repository.FileOutcome = new ChurchEventFileRemoveResult { Result = 1, StoredName = "g.jpg" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteFileAsync(Portal, 4, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(9, _repository.ReceivedFileId);
        }

        [Fact]
        public async Task DeleteFileAsync_NotFoundNoUserOrThrows_ReturnsTheirStatus()
        {
            _repository.FileOutcome = new ChurchEventFileRemoveResult { Result = 0 };
            Assert.Equal(ErrorCodes.NotFound, (await Service().DeleteFileAsync(Portal, 4, 9)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteFileAsync(Portal, 4, 9)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteFileAsync(Portal, 4, 9)).StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task EveryMethod_ParishTokenOnTheDiocesePortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(TestUsers.SignedIn()), ChurchEventPortal.Diocese);
        }

        [Fact]
        public async Task EveryMethod_DioceseTokenOnTheParishPortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(DioceseUser()), ChurchEventPortal.Parish);
        }

        private async Task AssertForbidden(ChurchEventService service, ChurchEventPortal portal)
        {
            var answers = new List<ResultArgs>
            {
                await service.GetListAsync(portal, new ChurchEventQueryDTO()),
                await service.GetByIdAsync(portal, 4),
                await service.GetOptionsAsync(portal),
                await service.GetCalendarAsync(portal, new ChurchEventCalendarQueryDTO { FromDate = "2026-12-01", ToDate = "2026-12-31" }),
                await service.GetBannerAsync(portal, 4),
                await service.GetFileAsync(portal, 4, 9),
                await service.AddAsync(portal, Form()),
                await service.UploadBannerAsync(portal, new ChurchEventBannerUploadDTO { EventId = 4, File = File(_png, "b.png") }),
                await service.UploadFileAsync(portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File(_pdf, "f.pdf") }),
                await service.UpdateAsync(portal, new ChurchEventUpdateDTO { Id = 4 }),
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
        public async Task Uploads_EventNotEditable_WriteNoFileAndReturnNotFound()
        {
            _repository.Item = new ChurchEventDetailResult { Item = new ChurchEventResult { Id = 4, IsEditable = false } };

            var banner = await Service().UploadBannerAsync(Portal, new ChurchEventBannerUploadDTO { EventId = 4, File = File(_png, "b.png") });
            var file = await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 2, File = File(_pdf, "a.pdf") });
            _repository.Item = null;
            var missing = await Service().UploadFileAsync(Portal, new ChurchEventFileUploadDTO { EventId = 4, Kind = 1, File = File(_png, "a.png") });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (banner.StatusCode, banner.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, file.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
            Assert.DoesNotContain(nameof(IChurchEventRepository.SetBannerAsync), _repository.Calls);
            Assert.DoesNotContain(nameof(IChurchEventRepository.AddFileAsync), _repository.Calls);
        }

        [Fact]
        public void ApplyFormRules_NullInput_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ChurchEventService.ApplyFormRules(Portal, null!));
        }

        [Fact]
        public void MapRefusal_Done_IsAFailure()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), ChurchEventService.MapRefusal(ChurchEventSaveStatus.Done, ErrorCodes.NotFound, ErrorMessages.NoRecordFound));
        }
    }
}
