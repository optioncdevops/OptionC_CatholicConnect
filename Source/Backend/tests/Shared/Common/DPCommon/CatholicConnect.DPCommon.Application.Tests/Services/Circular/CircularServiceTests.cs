namespace CatholicConnect.DPCommon.Application.Tests.Services.Circular
{
    /// <summary>
    /// Tests for <see cref="CircularService"/>: every outcome of the list, the read, the options, the supersede options, the circular file and attachment reads, the report, the
    /// add, the update, the status change, the acknowledgment, the delete and the file uploads and removals with their exact status code and message; the portal fixed by the
    /// controller (a token of the other portal is refused with Forbidden before any data is read), the right read on that portal's Circulars feature and passed as canManage;
    /// the report for a Diocese portal manager only, the acknowledgment for a Parish portal Read/Write user only; uploads written only to an editable circular (the circular
    /// file a PDF, an attachment a PDF, PNG or JPEG, the replaced file deleted); the form rules (the sanitized content, the Parish portal's parishes and acknowledgment); the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class CircularServiceTests
    {
        private const CircularPortal Portal = CircularPortal.Parish;

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private readonly FakeCircularRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private CircularService Service(UserContextData? user = null)
        {
            return new CircularService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<CircularService>.Instance);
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
            _repository.Item = new CircularDetailResult { Item = new CircularResult { Id = 4, IsEditable = true } };
        }

        private static CircularDTO Form()
        {
            return new CircularDTO
            {
                Title = "Lenten Regulations",
                IssueDate = "2026-02-01",
                IssuedById = 1,
                CategoryId = 1,
                ShortDescription = "The Lenten regulations.",
                Content = "<p>Body</p><script>alert(1)</script>",
                IsAcknowledgmentRequired = true,
                AcknowledgmentDueDate = "2026-02-15",
                Status = 1,
                PublishAt = DateTimeOffset.UtcNow,
                AllParishes = false,
                ParishIds = [4, 5]
            };
        }

        [Fact]
        public async Task GetListAsync_ReadWrite_ReturnsThePageAndPassesCanManage()
        {
            _repository.Page = new PagedResult<CircularListResult> { Items = [new CircularListResult { Id = 3, AcknowledgmentStatus = CircularLimits.AcknowledgmentOverdue }], TotalCount = 1 };
            var query = new CircularQueryDTO { PendingAcknowledgment = true, Year = 2026 };

            var result = await Service().GetListAsync(Portal, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(Portal, _repository.ReceivedPortal);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task GetListAsync_ReadOnlyNoUserThrowsOrNullQuery_ReturnsTheirAnswer()
        {
            _repository.AccessRight = 2;
            await Service().GetListAsync(Portal, new CircularQueryDTO());
            Assert.False(_repository.ReceivedCanManage);
            var anonymous = await Service(TestUsers.Anonymous()).GetListAsync(Portal, new CircularQueryDTO());
            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (anonymous.StatusCode, anonymous.StatusMessage));
            _repository.Throws = true;
            var failed = await Service().GetListAsync(Portal, new CircularQueryDTO());
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(Portal, null!));
        }

        [Fact]
        public async Task GetByIdAsync_VisibleOrNot_ReturnsTheCircularOrNotFound()
        {
            var missing = await Service().GetByIdAsync(Portal, 4);
            _repository.Item = new CircularDetailResult { Files = [new CircularFileResult { Id = 9, Kind = 2 }], Acknowledgment = new CircularParishAcknowledgmentResult { AcknowledgedAt = "2026-02-02T10:00:00Z" } };
            var found = await Service().GetByIdAsync(Portal, 4);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (found.StatusCode, found.StatusMessage));
            Assert.IsType<CircularParishAcknowledgmentResult>(Assert.IsType<CircularDetailResult>(found.ResultData).Acknowledgment);
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetByIdAsync(Portal, 4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetByIdAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_ListsNoUserOrThrows_ReturnsTheirAnswer()
        {
            var result = await Service(DioceseUser()).GetOptionsAsync(CircularPortal.Diocese);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetOptionsAsync(Portal)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetOptionsAsync(Portal)).StatusCode);
        }

        [Fact]
        public async Task GetSupersedeOptionsAsync_PassesTheQueryAndTheRight()
        {
            _repository.SupersedeOptions = [new CircularSupersedeOptionResult { Id = 2, CircularNumber = "2026/001" }];
            _repository.AccessRight = 2;
            var query = new CircularSupersedeQueryDTO { Search = "2026", ExcludeId = 4 };

            var result = await Service().GetSupersedeOptionsAsync(Portal, query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.SupersedeOptions, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.False(_repository.ReceivedCanManage);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetSupersedeOptionsAsync(Portal, query)).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetSupersedeOptionsAsync(Portal, null!));
        }

        [Fact]
        public async Task GetCircularFileAsync_StoredAndVisible_ReturnsThePdfWithItsName()
        {
            _files.Files["Circulars/c.pdf"] = _pdf;
            _repository.StoredFile = new CircularStoredFileResult { StoredName = "c.pdf", OriginalName = "Lent.pdf", ContentType = "application/pdf" };
            var named = await Service().GetCircularFileAsync(Portal, 4);
            var key = Assert.IsType<CircularFileKeyDTO>(_repository.ReceivedArgument);
            _repository.StoredFile = new CircularStoredFileResult { StoredName = "c.pdf", OriginalName = " ", ContentType = "application/pdf" };
            var unnamed = await Service().GetCircularFileAsync(Portal, 4);

            Assert.Equal(ErrorCodes.Success, named.StatusCode);
            Assert.Equal("Lent.pdf", Assert.IsType<FileDownloadResult>(named.ResultData).FileName);
            Assert.Equal("c.pdf", Assert.IsType<FileDownloadResult>(unnamed.ResultData).FileName);
            Assert.Equal((4, CircularFileKind.CircularFile), (key.CircularId, key.Kind));
            Assert.Null(key.FileId);
        }

        [Fact]
        public async Task GetAttachmentAsync_ImageInlineAndMissingFileNotFound()
        {
            _files.Files["Circulars/a.png"] = _png;
            _repository.StoredFile = new CircularStoredFileResult { StoredName = "a.png", OriginalName = "a.png", ContentType = "image/png" };
            var image = await Service().GetAttachmentAsync(Portal, 4, 9);
            var key = Assert.IsType<CircularFileKeyDTO>(_repository.ReceivedArgument);
            _repository.StoredFile = new CircularStoredFileResult { StoredName = "gone.pdf", ContentType = "application/pdf" };
            var missing = await Service().GetAttachmentAsync(Portal, 4, 9);
            _repository.StoredFile = null;
            var hidden = await Service().GetAttachmentAsync(Portal, 4, 9);

            Assert.Equal(string.Empty, Assert.IsType<FileDownloadResult>(image.ResultData).FileName);
            Assert.Equal((4, CircularFileKind.Attachment, 9), (key.CircularId, key.Kind, key.FileId ?? 0));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, hidden.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetAttachmentAsync(Portal, 4, 9)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetAttachmentAsync(Portal, 4, 9)).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetCircularFileAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task GetAcknowledgmentReportAsync_DioceseManager_ReturnsTheReport()
        {
            _repository.Report = new CircularAcknowledgmentReportResult { Summary = new CircularAcknowledgmentSummaryResult { Total = 3, Acknowledged = 1, Pending = 1, Overdue = 1 } };
            var query = new CircularAcknowledgmentQueryDTO { CircularId = 4, Status = 3 };

            var result = await Service(DioceseUser()).GetAcknowledgmentReportAsync(CircularPortal.Diocese, query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Report, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task GetAcknowledgmentReportAsync_ReadOnlyParishPortalMissingNoUserOrThrows_ReturnsTheirAnswer()
        {
            var query = new CircularAcknowledgmentQueryDTO { CircularId = 4 };
            var missing = await Service(DioceseUser()).GetAcknowledgmentReportAsync(CircularPortal.Diocese, query);
            var parish = await Service().GetAcknowledgmentReportAsync(CircularPortal.Parish, query);
            _repository.AccessRight = 2;
            _repository.Calls.Clear();
            var readOnly = await Service(DioceseUser()).GetAcknowledgmentReportAsync(CircularPortal.Diocese, query);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (parish.StatusCode, parish.StatusMessage));
            Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (readOnly.StatusCode, readOnly.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetAcknowledgmentReportAsync(CircularPortal.Diocese, query)).StatusCode);
            _repository.AccessRight = 1;
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service(DioceseUser()).GetAcknowledgmentReportAsync(CircularPortal.Diocese, query)).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAcknowledgmentReportAsync(CircularPortal.Diocese, null!));
        }

        [Fact]
        public async Task AddAsync_Created_ReturnsTheIdSanitizesTheContentAndKeepsTheDioceseAudience()
        {
            _repository.Outcome = new CircularSaveResult { Result = 31 };
            var input = Form();

            var result = await Service(DioceseUser()).AddAsync(CircularPortal.Diocese, input);

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(31, result.ResultData);
            Assert.Equal([4, 5], input.ParishIds);
            Assert.True(input.IsAcknowledgmentRequired);
            Assert.Equal("2026-02-15", input.AcknowledgmentDueDate);
            Assert.DoesNotContain("script", input.Content, StringComparison.OrdinalIgnoreCase);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task AddAsync_ParishPortal_ClearsTheParishesAndTheAcknowledgment()
        {
            var input = Form();
            input.AllParishes = true;
            _repository.Outcome = new CircularSaveResult { Result = 31 };

            await Service().AddAsync(Portal, input);

            Assert.False(input.AllParishes);
            Assert.Empty(input.ParishIds);
            Assert.False(input.IsAcknowledgmentRequired);
            Assert.Null(input.AcknowledgmentDueDate);
        }

        [Theory]
        [InlineData(CircularSaveStatus.IssuerInvalid, ErrorCodes.UnprocessableEntity, "The Selected Issuer Is Not Valid.")]
        [InlineData(CircularSaveStatus.LanguageInvalid, ErrorCodes.UnprocessableEntity, "The Selected Language Is Not Valid.")]
        [InlineData(CircularSaveStatus.SupersedesInvalid, ErrorCodes.UnprocessableEntity, "The Selected Circular Cannot Be Superseded By This Circular.")]
        [InlineData(CircularSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid)]
        [InlineData(CircularSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid)]
        [InlineData(CircularSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid)]
        [InlineData(CircularSaveStatus.FileRequired, ErrorCodes.UnprocessableEntity, "Upload The Circular File Before Publishing.")]
        [InlineData(CircularSaveStatus.NumberUsed, ErrorCodes.Conflict, "This Circular Number Is Already Used.")]
        [InlineData(CircularSaveStatus.NotFound, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        public async Task AddAsync_Refused_ReturnsTheMappedAnswer(CircularSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CircularSaveResult { Result = (int)status };

            var result = await Service(DioceseUser()).AddAsync(CircularPortal.Diocese, Form());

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

        [Theory]
        [InlineData(CircularSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CircularSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CircularSaveStatus.NumberUsed, ErrorCodes.Conflict, DPCommonMessages.CircularNumberUsed)]
        [InlineData(CircularSaveStatus.FileRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularFileRequiredToPublish)]
        [InlineData(CircularSaveStatus.SupersedesInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularSupersedesInvalid)]
        public async Task UpdateAsync_Outcome_ReturnsTheMappedAnswer(CircularSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CircularSaveResult { Result = (int)status };
            var input = new CircularUpdateDTO { Id = 8, Content = "<p>x</p>" };

            var result = await Service().UpdateAsync(Portal, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateAsync(Portal, new CircularUpdateDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateAsync(Portal, new CircularUpdateDTO())).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(Portal, null!));
        }

        [Theory]
        [InlineData(CircularSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CircularSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CircularSaveStatus.FileRequired, ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularFileRequiredToPublish)]
        [InlineData(CircularSaveStatus.StatusChangeInvalid, ErrorCodes.UnprocessableEntity, "Only A Published Circular Can Be Withdrawn And Only A Withdrawn Circular Can Be Republished.")]
        public async Task SetStatusAsync_Outcome_ReturnsTheMappedAnswer(CircularSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CircularSaveResult { Result = (int)status };
            var input = new CircularStatusDTO { Id = 8, Status = 3 };

            var result = await Service().SetStatusAsync(Portal, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task SetStatusAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).SetStatusAsync(Portal, new CircularStatusDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SetStatusAsync(Portal, new CircularStatusDTO { Id = 8, Status = 2 })).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SetStatusAsync(Portal, null!));
        }

        [Theory]
        [InlineData(CircularSaveStatus.Done, ErrorCodes.Success, "Acknowledged Successfully.")]
        [InlineData(CircularSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CircularSaveStatus.AlreadyAcknowledged, ErrorCodes.Conflict, "This Circular Is Already Acknowledged.")]
        [InlineData(CircularSaveStatus.NotAcknowledgeable, ErrorCodes.UnprocessableEntity, "This Circular Cannot Be Acknowledged.")]
        public async Task AcknowledgeAsync_ParishReadWrite_ReturnsTheMappedAnswer(CircularSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CircularSaveResult { Result = (int)status };

            var result = await Service().AcknowledgeAsync(Portal, new CircularIdDTO { Id = 8 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedArgument);
            Assert.True(_repository.ReceivedCanManage);
        }

        [Fact]
        public async Task AcknowledgeAsync_ReadOnlyDiocesePortalNoUserOrThrows_ReturnsTheirAnswer()
        {
            _repository.AccessRight = 2;
            var readOnly = await Service().AcknowledgeAsync(Portal, new CircularIdDTO { Id = 8 });
            _repository.AccessRight = 1;
            var diocese = await Service(DioceseUser()).AcknowledgeAsync(CircularPortal.Diocese, new CircularIdDTO { Id = 8 });

            Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (readOnly.StatusCode, readOnly.StatusMessage));
            Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (diocese.StatusCode, diocese.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).AcknowledgeAsync(Portal, new CircularIdDTO { Id = 8 })).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().AcknowledgeAsync(Portal, new CircularIdDTO { Id = 8 })).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AcknowledgeAsync(Portal, null!));
        }

        [Fact]
        public async Task DeleteAsync_DoneNotFoundNoUserOrThrows_ReturnsTheirAnswer()
        {
            var done = await Service().DeleteAsync(Portal, 8);
            _repository.Outcome = new CircularSaveResult { Result = 0 };
            var missing = await Service().DeleteAsync(Portal, 8);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (done.StatusCode, done.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteAsync(Portal, 8)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAsync(Portal, 8)).StatusCode);
        }

        [Fact]
        public async Task UploadCircularFileAsync_Pdf_StoresItAndRemovesTheReplacedFile()
        {
            EditableItem();
            _repository.ReplaceOutcome = new CircularFileReplaceResult { Result = 12, PreviousStoredName = "old.pdf" };

            var result = await Service().UploadCircularFileAsync(Portal, new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, "Lent.pdf") });

            Assert.Equal((ErrorCodes.Created, DPCommonMessages.NewsFileUploaded), (result.StatusCode, result.StatusMessage));
            Assert.Equal(12, result.ResultData);
            var stored = Assert.IsType<CircularFileStoreDTO>(_repository.ReceivedArgument);
            Assert.Equal((CircularFileKind.CircularFile, "application/pdf", _pdf.Length, "Lent.pdf"), (stored.Kind, stored.ContentType, stored.SizeBytes, stored.OriginalName));
            Assert.True(_files.Files.ContainsKey($"Circulars/{stored.StoredName}"));
            Assert.Equal(["Circulars/old.pdf"], _files.Deleted);
        }

        [Fact]
        public async Task UploadCircularFileAsync_ImageRefusedOrSaveFails_StoresNothing()
        {
            EditableItem();
            var image = await Service().UploadCircularFileAsync(Portal, new CircularFileUploadDTO { CircularId = 4, File = File(_png, "scan.png") });
            _repository.ReplaceOutcome = new CircularFileReplaceResult { Result = 0 };
            var refused = await Service().UploadCircularFileAsync(Portal, new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, "a.pdf") });
            _repository.Throws = true;
            var failed = await Service().UploadCircularFileAsync(Portal, new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, "a.pdf") });

            Assert.Equal((ErrorCodes.BadRequest, "Circular File Must Be A PDF File."), (image.StatusCode, image.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (refused.StatusCode, refused.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadAttachmentAsync_PngAcceptedAndTheEleventhRefused()
        {
            EditableItem();
            _repository.ReplaceOutcome = new CircularFileReplaceResult { Result = 13 };
            var image = await Service().UploadAttachmentAsync(Portal, new CircularAttachmentUploadDTO { CircularId = 4, File = File(_png, "map.png") });
            var stored = Assert.IsType<CircularFileStoreDTO>(_repository.ReceivedArgument);
            _repository.ReplaceOutcome = new CircularFileReplaceResult { Result = (int)CircularSaveStatus.TooManyAttachments };
            var full = await Service().UploadAttachmentAsync(Portal, new CircularAttachmentUploadDTO { CircularId = 4, File = File(_pdf, "eleven.pdf") });
            var unknown = await Service().UploadAttachmentAsync(Portal, new CircularAttachmentUploadDTO { CircularId = 4, File = File([1, 2, 3], "x.docx") });

            Assert.Equal((ErrorCodes.Created, 13), (image.StatusCode, image.ResultData));
            Assert.Equal((CircularFileKind.Attachment, "image/png"), (stored.Kind, stored.ContentType));
            Assert.Equal((ErrorCodes.BadRequest, "A Circular Holds At Most 10 Attachments."), (full.StatusCode, full.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, "Attachment Must Be A PDF, PNG Or JPEG File."), (unknown.StatusCode, unknown.StatusMessage));
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task Uploads_NotEditableNoUserOrThrows_WriteNoFile()
        {
            _repository.Item = new CircularDetailResult { Item = new CircularResult { Id = 4, IsEditable = false } };
            var file = await Service().UploadCircularFileAsync(Portal, new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, "a.pdf") });
            var attachment = await Service().UploadAttachmentAsync(Portal, new CircularAttachmentUploadDTO { CircularId = 4, File = File(_pdf, "a.pdf") });
            var anonymous = await Service(TestUsers.Anonymous()).UploadAttachmentAsync(Portal, new CircularAttachmentUploadDTO { CircularId = 4, File = File(_pdf, "a.pdf") });
            EditableItem();
            _repository.Throws = true;
            var failed = await Service().UploadAttachmentAsync(Portal, new CircularAttachmentUploadDTO { CircularId = 4, File = File(_pdf, "a.pdf") });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (file.StatusCode, file.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, attachment.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Empty(_files.Files);
            Assert.DoesNotContain(nameof(ICircularRepository.AddFileAsync), _repository.Calls);
        }

        [Fact]
        public async Task DeleteCircularFileAsync_DoneRefusedOrMissing_ReturnsTheirAnswer()
        {
            _repository.FileOutcome = new CircularFileRemoveResult { Result = 1, StoredName = "c.pdf" };
            var done = await Service().DeleteCircularFileAsync(Portal, 4);
            var key = Assert.IsType<CircularFileKeyDTO>(_repository.ReceivedArgument);
            _repository.FileOutcome = new CircularFileRemoveResult { Result = (int)CircularSaveStatus.FileRequired };
            var published = await Service().DeleteCircularFileAsync(Portal, 4);
            _repository.FileOutcome = new CircularFileRemoveResult { Result = 0 };
            var missing = await Service().DeleteCircularFileAsync(Portal, 4);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (done.StatusCode, done.StatusMessage));
            Assert.Equal(CircularFileKind.CircularFile, key.Kind);
            Assert.Equal((ErrorCodes.UnprocessableEntity, "The File Of A Published Circular Can Be Replaced But Not Removed."), (published.StatusCode, published.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(["Circulars/c.pdf"], _files.Deleted);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteCircularFileAsync(Portal, 4)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteCircularFileAsync(Portal, 4)).StatusCode);
        }

        [Fact]
        public async Task DeleteAttachmentAsync_DoneMissingAndACleanupFailureIsIgnored()
        {
            _repository.FileOutcome = new CircularFileRemoveResult { Result = 1, StoredName = "a.png" };
            _files.DeleteThrows = true;
            var done = await Service().DeleteAttachmentAsync(Portal, 4, 9);
            var key = Assert.IsType<CircularFileKeyDTO>(_repository.ReceivedArgument);
            _repository.FileOutcome = new CircularFileRemoveResult { Result = 0 };
            var missing = await Service().DeleteAttachmentAsync(Portal, 4, 9);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (done.StatusCode, done.StatusMessage));
            Assert.Equal((CircularFileKind.Attachment, 9), (key.Kind, key.FileId ?? 0));
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAttachmentAsync(Portal, 4, 9)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteAttachmentAsync(Portal, 4, 9)).StatusCode);
        }

        [Fact]
        public async Task EveryMethod_ParishTokenOnTheDiocesePortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(TestUsers.SignedIn()), CircularPortal.Diocese);
        }

        [Fact]
        public async Task EveryMethod_DioceseTokenOnTheParishPortal_ReturnsForbiddenWithoutReadingData()
        {
            await AssertForbidden(Service(DioceseUser()), CircularPortal.Parish);
        }

        private async Task AssertForbidden(CircularService service, CircularPortal portal)
        {
            var answers = new List<ResultArgs>
            {
                await service.GetListAsync(portal, new CircularQueryDTO()),
                await service.GetByIdAsync(portal, 4),
                await service.GetOptionsAsync(portal),
                await service.GetSupersedeOptionsAsync(portal, new CircularSupersedeQueryDTO()),
                await service.GetCircularFileAsync(portal, 4),
                await service.GetAttachmentAsync(portal, 4, 9),
                await service.GetAcknowledgmentReportAsync(portal, new CircularAcknowledgmentQueryDTO { CircularId = 4 }),
                await service.AddAsync(portal, Form()),
                await service.UploadCircularFileAsync(portal, new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, "f.pdf") }),
                await service.UploadAttachmentAsync(portal, new CircularAttachmentUploadDTO { CircularId = 4, File = File(_pdf, "f.pdf") }),
                await service.AcknowledgeAsync(portal, new CircularIdDTO { Id = 4 }),
                await service.UpdateAsync(portal, new CircularUpdateDTO { Id = 4 }),
                await service.SetStatusAsync(portal, new CircularStatusDTO { Id = 4, Status = 3 }),
                await service.DeleteAsync(portal, 4),
                await service.DeleteCircularFileAsync(portal, 4),
                await service.DeleteAttachmentAsync(portal, 4, 9)
            };

            Assert.All(answers, answer => Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (answer.StatusCode, answer.StatusMessage)));
            Assert.Empty(_repository.Calls);
            Assert.Null(_repository.ReceivedPortal);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public void ApplyFormRules_NullInput_ThrowsAndADueDateWithoutTheFlagIsCleared()
        {
            Assert.Throws<ArgumentNullException>(() => CircularService.ApplyFormRules(Portal, null!));
            var input = new CircularDTO { IsAcknowledgmentRequired = false, AcknowledgmentDueDate = "2026-02-15" };
            CircularService.ApplyFormRules(CircularPortal.Diocese, input);
            Assert.Null(input.AcknowledgmentDueDate);
        }

        [Fact]
        public void MapRefusal_DoneIsAFailureAndTooManyAttachmentsIsABadRequest()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CircularService.MapRefusal(CircularSaveStatus.Done, ErrorCodes.NotFound, ErrorMessages.NoRecordFound));
            Assert.Equal((ErrorCodes.BadRequest, DPCommonMessages.CircularTooManyAttachments), CircularService.MapRefusal(CircularSaveStatus.TooManyAttachments, ErrorCodes.NotFound, ErrorMessages.NoRecordFound));
        }
    }
}
