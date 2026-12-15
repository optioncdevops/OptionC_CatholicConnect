namespace CatholicConnect.Parish.Application.Tests.Services.DocumentCenter
{
    /// <summary>
    /// Tests for the phase DC2 behaviour of <see cref="DocumentCenterService"/> and <see cref="DocumentCenterRepository"/>: the empty-state messages of the
    /// list (still 200), the saved list (save 200 or 404, unsave 200 or 404 for a bad id), My Downloads, 401 without a user, 500 logged on failure, and the
    /// repository sending ActionIds 5 to 7 and the SavedOnly filter with the token scope.
    /// </summary>
    public class DocumentCenterDc2ServiceTests
    {
        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentCenterRepository _repository = new();

        /// <summary>The fake file store.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentCenterService> _logger = new();

        /// <summary>Creates the service over the fakes for a parishioner (role 10) of parish 12.</summary>
        /// <param name="user">The signed-in user, or null for the parishioner.</param>
        /// <returns>The service.</returns>
        private DocumentCenterService Service(UserContextData? user = null)
        {
            return new DocumentCenterService(_repository, _files, new FakePdfFormFiller(), new FakePdfWatermarker(), Options.Create(new DocumentWatermarkSetting()), user ?? new UserContextData { UserId = 7, ParishId = 12, RoleId = 10 }, _logger);
        }

        /// <summary>The templates logged at error level.</summary>
        /// <returns>The templates.</returns>
        private string[] Errors()
        {
            return [.. _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>No user gives 401 without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_New_Returns401()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetMyDownloadsAsync(new MyDownloadQueryDTO()), await service.SaveDocumentAsync(new CenterDocumentSaveDTO { DocumentId = 4 }), await service.UnsaveDocumentAsync(4)];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>An empty list stays 200 and says to contact the parish office at its phone.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task List_Empty_WithPhone_Returns200AndThePhone()
        {
            _repository.Page = new CenterDocumentPageResult { TotalCount = 0, PageNumber = 1, PageSize = 10, OfficePhone = "(555) 010-2030" };

            var result = await Service().GetDocumentsAsync(new CenterDocumentQueryDTO { Search = "nothing" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("No Documents Match Your Search. Try Another Word Or Contact The Parish Office At (555) 010-2030.", result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        /// <summary>An empty list of a parish without a phone stays 200 with the plain hint.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task List_Empty_WithoutPhone_Returns200AndTheHint()
        {
            _repository.Page = new CenterDocumentPageResult { TotalCount = 0, PageNumber = 1, PageSize = 10 };

            var result = await Service().GetDocumentsAsync(new CenterDocumentQueryDTO());

            Assert.Equal((ErrorCodes.Success, ParishMessages.DocumentCenterNoMatch), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>An empty Saved view stays 200 and says no document is saved.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task List_EmptySaved_Returns200AndTheSavedMessage()
        {
            _repository.Page = new CenterDocumentPageResult { TotalCount = 0, PageNumber = 1, PageSize = 10, OfficePhone = "555" };

            var result = await Service().GetDocumentsAsync(new CenterDocumentQueryDTO { SavedOnly = true });

            Assert.Equal((ErrorCodes.Success, ParishMessages.DocumentCenterNoSaved), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>My Downloads answers 200 with the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MyDownloads_Returns200()
        {
            var result = await Service().GetMyDownloadsAsync(new MyDownloadQueryDTO());

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Downloads, result.ResultData);
        }

        /// <summary>An empty My Downloads stays 200 and carries the empty-state message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MyDownloads_Empty_Returns200AndTheEmptyMessage()
        {
            _repository.Downloads = new PagedResult<MyDownloadResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 };

            var result = await Service().GetMyDownloadsAsync(new MyDownloadQueryDTO());

            Assert.Equal((ErrorCodes.Success, ParishMessages.DocumentCenterNoDownloads), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>Saving a live document answers 200 with the catalog message; a document that is not live in the parish gives 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_Outcomes()
        {
            var saved = await Service().SaveDocumentAsync(new CenterDocumentSaveDTO { DocumentId = 4 });
            _repository.SaveResult = 0;
            var missing = await Service().SaveDocumentAsync(new CenterDocumentSaveDTO { DocumentId = 99 });

            Assert.Equal((ErrorCodes.Success, ParishMessages.DocumentSavedToList), (saved.StatusCode, saved.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(99, _repository.ReceivedDocumentId);
        }

        /// <summary>Unsaving answers 200 with the catalog message; a non-positive id gives 404 without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Unsave_Outcomes()
        {
            var bad = await Service().UnsaveDocumentAsync(0);
            Assert.Empty(_repository.Calls);
            var removed = await Service().UnsaveDocumentAsync(4);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (bad.StatusCode, bad.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ParishMessages.DocumentRemovedFromSaved), (removed.StatusCode, removed.StatusMessage));
            Assert.Equal(4, _repository.ReceivedDocumentId);
        }

        /// <summary>A failure gives 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task New_Throw_Return500()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetMyDownloadsAsync(new MyDownloadQueryDTO()), await service.SaveDocumentAsync(new CenterDocumentSaveDTO { DocumentId = 4 }), await service.UnsaveDocumentAsync(4)];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal([ParishLogMessages.GetMyDownloadsFailed, ParishLogMessages.SaveCenterDocumentFailed, ParishLogMessages.SaveCenterDocumentFailed], Errors());
        }

        /// <summary>The repository sends ActionIds 5 to 7 with the token scope, and the SavedOnly filter of the list.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheNewActionsAndValues()
        {
            var handler = new RecordingDapperHandler();
            var repository = new DocumentCenterRepository(handler, new UserContextData { UserId = 44, ParishId = 33, RoleId = 10 });

            await repository.SaveAsync(4);
            await repository.UnsaveAsync(4);
            await repository.GetMyDownloadsAsync(new MyDownloadQueryDTO { Search = "form" });
            await repository.GetListAsync(new CenterDocumentQueryDTO { SavedOnly = true });

            DefaultNumber[] actions = [DefaultNumber.Five, DefaultNumber.Six, DefaultNumber.Seven, DefaultNumber.Two];
            Assert.Equal(4, handler.Calls.Count);
            for (int index = 0; index < actions.Length; index++)
            {
                var call = handler.Calls[index];
                Assert.Equal(StoredProcedure.DocumentCenterManage, call.Sql);
                Assert.Equal((int)actions[index], call.Parameters.Get<int>(Params.Common.ActionId));
                Assert.Equal(33, call.Parameters.Get<int>(Params.Common.ParishId));
                Assert.Equal(44, call.Parameters.Get<int>(Params.Authentication.UserId));
            }

            Assert.Equal(4, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal("form", handler.Calls[2].Parameters.Get<string>(Params.Common.Search));
            Assert.True(handler.Calls[3].Parameters.Get<bool>(Params.DocumentCenter.SavedOnly));
        }
    }
}
