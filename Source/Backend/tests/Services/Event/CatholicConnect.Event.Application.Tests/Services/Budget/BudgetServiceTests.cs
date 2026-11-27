namespace CatholicConnect.Event.Application.Tests.Services.Budget
{
    /// <summary>
    /// Tests for <see cref="BudgetService"/>: every outcome of every method to its exact status code and message, the not-found answers of the forms, the expense
    /// attachments (file saved under a server name, the previous file removed, the new file removed when the row is not changed, the download type and name), the
    /// files of deleted rows, the unauthenticated refusal and the exception path.
    /// </summary>
    public class BudgetServiceTests
    {
        private readonly FakeBudgetRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private BudgetService Service(UserContextData? user = null)
        {
            return new BudgetService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<BudgetService>.Instance);
        }

        private static FormFile File(string name)
        {
            return new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "file", name);
        }

        private static BudgetDTO Budget()
        {
            return new BudgetDTO { Name = "Food", CategoryId = 5, EstimatedAmount = 100m, FundAllotted = 80m };
        }

        private static ExpenseDTO Expense()
        {
            return new ExpenseDTO { Name = "Rice", Amount = 10m, Status = 2, PaymentDate = "2026-11-01" };
        }

        [Fact]
        public async Task GetBudgetListAsync_EventOfTheParish_ReturnsThePage()
        {
            _repository.Page = new BudgetPage { EventName = "Retreat", TotalEstimated = 100m, Items = [new BudgetResult { Id = 4 }], TotalCount = 1 };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetBudgetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetBudgetListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetBudgetListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetBudgetListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetBudgetListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetBudgetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetBudgetListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetBudgetByIdAsync_BlankForm_ReturnsTheForm()
        {
            _repository.Form = new BudgetFormResult { EventName = "Retreat", Categories = [new EventLookupResult { Id = 5 }] };

            var result = await Service().GetBudgetByIdAsync(3, 0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
            Assert.Equal((3, 0), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetBudgetByIdAsync_BudgetOfTheEvent_ReturnsTheForm()
        {
            _repository.Form = new BudgetFormResult { Budget = new BudgetDetailResult { Id = 4 } };

            var result = await Service().GetBudgetByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task GetBudgetByIdAsync_BudgetNotOfTheEvent_ReturnsNotFound()
        {
            _repository.Form = new BudgetFormResult();

            var result = await Service().GetBudgetByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetBudgetByIdAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetBudgetByIdAsync(3, 0);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetBudgetByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetBudgetByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetExpenseListAsync_Always_ReturnsThePage()
        {
            var query = new ExpenseQueryDTO { EventId = 3, BudgetId = 4 };

            var result = await Service().GetExpenseListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Expenses, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetExpenseListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetExpenseListAsync(new ExpenseQueryDTO { EventId = 3, BudgetId = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetExpenseListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetExpenseListAsync(new ExpenseQueryDTO { EventId = 3, BudgetId = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetExpenseByIdAsync_Found_ReturnsTheExpense()
        {
            _repository.Expense = new ExpenseResult { Id = 7 };

            var result = await Service().GetExpenseByIdAsync(3, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Expense, result.ResultData);
            Assert.Equal((3, 7), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetExpenseByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetExpenseByIdAsync(3, 7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetExpenseByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetExpenseByIdAsync(3, 7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("a.pdf", BudgetLimits.PdfContentType)]
        [InlineData("a.png", EventFilePaths.PngContentType)]
        [InlineData("a.jpg", EventFilePaths.JpegContentType)]
        public async Task GetExpenseAttachmentAsync_FileExists_ReturnsTheFileWithItsTypeAndOriginalName(string name, string contentType)
        {
            _repository.Attachment = new ExpenseAttachmentResult { Result = 1, FileName = name, AttachmentName = "Receipt" + Path.GetExtension(name) };
            _files.Files[$"{EventFilePaths.ExpenseFolder}/{name}"] = [7, 7];

            var result = await Service().GetExpenseAttachmentAsync(3, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal("Receipt" + Path.GetExtension(name), file.FileName);
            Assert.Equal([7, 7], file.Content);
        }

        [Fact]
        public async Task GetExpenseAttachmentAsync_NoAttachment_ReturnsNotFound()
        {
            var result = await Service().GetExpenseAttachmentAsync(3, 7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetExpenseAttachmentAsync_RowButFileMissing_ReturnsNotFound()
        {
            _repository.Attachment = new ExpenseAttachmentResult { Result = 1, FileName = "gone.pdf", AttachmentName = "Receipt.pdf" };

            var result = await Service().GetExpenseAttachmentAsync(3, 7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetExpenseAttachmentAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetExpenseAttachmentAsync(3, 7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddBudgetAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 12 };
            var input = Budget();

            var result = await Service().AddBudgetAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.BudgetNameExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        [InlineData(-26, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddBudgetAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddBudgetAsync(3, Budget());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddBudgetAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddBudgetAsync(3, Budget());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddBudgetAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddBudgetAsync(3, Budget());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddExpenseAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 20 };

            var result = await Service().AddExpenseAsync(3, 4, Expense());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(20, result.ResultData);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.ExpensePaymentDateInvalid)]
        [InlineData(-26, ErrorCodes.UnprocessableEntity, EventMessages.ExpenseOverBalance)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddExpenseAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddExpenseAsync(3, 4, Expense());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddExpenseAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddExpenseAsync(3, 4, Expense());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadExpenseAttachmentAsync_Saved_StoresTheFileAndRemovesThePreviousOne()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.pdf" };
            _files.Files[$"{EventFilePaths.ExpenseFolder}/old.pdf"] = [1];

            var result = await Service().UploadExpenseAttachmentAsync(3, 7, new ExpenseAttachmentDTO { File = File("Receipt.PDF") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            var stored = Assert.Single(_repository.Attachments);
            Assert.EndsWith(".pdf", stored.FileName, StringComparison.Ordinal);
            Assert.Equal("Receipt.PDF", stored.AttachmentName);
            Assert.True(_files.Files.ContainsKey($"{EventFilePaths.ExpenseFolder}/{stored.FileName}"));
            Assert.Equal([$"{EventFilePaths.ExpenseFolder}/old.pdf"], _files.Deleted);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        public async Task UploadExpenseAttachmentAsync_Refused_RemovesTheNewFile(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UploadExpenseAttachmentAsync(3, 7, new ExpenseAttachmentDTO { File = File("r.png") });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task UploadExpenseAttachmentAsync_PendingExpense_ReturnsConflictAndSavesNothing()
        {
            _repository.Expense = new ExpenseResult { Id = 7, Status = BudgetLimits.StatusPending };

            var result = await Service().UploadExpenseAttachmentAsync(3, 7, new ExpenseAttachmentDTO { File = File("r.png") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.ExpenseAttachmentNeedsPaid, result.StatusMessage);
            Assert.Empty(_repository.Attachments);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadExpenseAttachmentAsync_PaidExpense_StoresTheFile()
        {
            _repository.Expense = new ExpenseResult { Id = 7, Status = BudgetLimits.StatusPaid };

            var result = await Service().UploadExpenseAttachmentAsync(3, 7, new ExpenseAttachmentDTO { File = File("r.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(_repository.Attachments);
        }

        [Fact]
        public async Task UploadExpenseAttachmentAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadExpenseAttachmentAsync(3, 7, new ExpenseAttachmentDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.ExpenseAttachmentRequired, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadExpenseAttachmentAsync_SaveThrows_ReturnsInternalServerErrorAndRecordsNothing()
        {
            _files.SaveThrows = true;

            var result = await Service().UploadExpenseAttachmentAsync(3, 7, new ExpenseAttachmentDTO { File = File("r.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal([nameof(IBudgetRepository.GetExpenseByIdAsync)], _repository.CallNames);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadExpenseAttachmentAsync_RepositoryThrows_RemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadExpenseAttachmentAsync(3, 7, new ExpenseAttachmentDTO { File = File("r.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.BudgetNameExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.OperationsCategoryInvalid)]
        [InlineData(-25, ErrorCodes.UnprocessableEntity, EventMessages.BudgetAllottedBelowExpenses)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateBudgetAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateBudgetAsync(3, 4, Budget());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateBudgetAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateBudgetAsync(3, 4, Budget());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.ExpensePaymentDateInvalid)]
        [InlineData(-26, ErrorCodes.UnprocessableEntity, EventMessages.ExpenseOverBalance)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        public async Task UpdateExpenseAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateExpenseAsync(3, 7, Expense());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateExpenseAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateExpenseAsync(3, 7, Expense());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteBudgetsAsync_Deleted_RemovesTheAttachmentFiles()
        {
            _repository.DeleteOutcome = new BudgetDeleteResult { Result = 1, Files = ["a.pdf", "b.png"] };
            var input = new BudgetIdsDTO { Ids = [4, 5] };

            var result = await Service().DeleteBudgetsAsync(3, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([$"{EventFilePaths.ExpenseFolder}/a.pdf", $"{EventFilePaths.ExpenseFolder}/b.png"], _files.Deleted);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteBudgetsAsync_FileRemovalFails_StillAnswersDeleted()
        {
            _repository.DeleteOutcome = new BudgetDeleteResult { Result = 1, Files = ["a.pdf"] };
            _files.DeleteThrows = true;

            var result = await Service().DeleteBudgetsAsync(3, new BudgetIdsDTO { Ids = [4] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        public async Task DeleteBudgetsAsync_Refused_RemovesNoFile(int outcome, long statusCode, string message)
        {
            _repository.DeleteOutcome = new BudgetDeleteResult { Result = outcome, Files = ["a.pdf"] };

            var result = await Service().DeleteBudgetsAsync(3, new BudgetIdsDTO { Ids = [4] });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteBudgetsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteBudgetsAsync(3, new BudgetIdsDTO { Ids = [4] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteExpenseAsync_Deleted_RemovesTheAttachmentFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "a.pdf" };

            var result = await Service().DeleteExpenseAsync(3, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([$"{EventFilePaths.ExpenseFolder}/a.pdf"], _files.Deleted);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        public async Task DeleteExpenseAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeleteExpenseAsync(3, 7);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteExpenseAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteExpenseAsync(3, 7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteExpenseAttachmentAsync_Cleared_RemovesThePreviousFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "a.pdf" };

            var result = await Service().DeleteExpenseAttachmentAsync(3, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            var cleared = Assert.Single(_repository.Attachments);
            Assert.Null(cleared.FileName);
            Assert.Null(cleared.AttachmentName);
            Assert.Equal([$"{EventFilePaths.ExpenseFolder}/a.pdf"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteExpenseAttachmentAsync_NoAttachment_AnswersDeletedWithoutAFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1 };

            var result = await Service().DeleteExpenseAttachmentAsync(3, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.BudgetsDisabled)]
        public async Task DeleteExpenseAttachmentAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome, FileName = "a.pdf" };

            var result = await Service().DeleteExpenseAttachmentAsync(3, 7);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteExpenseAttachmentAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteExpenseAttachmentAsync(3, 7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
