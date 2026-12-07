namespace CatholicConnect.Seminary.Application.Tests.Services.Staff
{
    /// <summary>
    /// Hand-written fake of IStaffRepository: answers the configured outcome and rows, or throws, and records the calls.
    /// </summary>
    public sealed class FakeStaffRepository: IStaffRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the staff member GetByIdAsync answers.</summary>
        public StaffResult? Staff { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Answers an empty page, or throws.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<StaffListResult>> GetListAsync(StaffQueryDTO query)
        {
            Calls.Add(nameof(GetListAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new PagedResult<StaffListResult>());
        }

        /// <summary>Answers Staff.</summary>
        /// <param name="id">The staff member (ignored).</param>
        /// <returns>The configured staff member.</returns>
        public Task<StaffResult?> GetByIdAsync(int id)
        {
            Calls.Add(nameof(GetByIdAsync));
            return Task.FromResult(Staff);
        }

        /// <summary>Answers no rows.</summary>
        /// <returns>No rows.</returns>
        public Task<List<UserRightResult>> GetRightsAsync()
        {
            Calls.Add(nameof(GetRightsAsync));
            return Task.FromResult(new List<UserRightResult>());
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The staff member and the value (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SetActiveAsync(StaffActiveDTO input)
        {
            Calls.Add(nameof(SetActiveAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Gets or sets the stored photo name GetPhotoNameAsync answers.</summary>
        public string? PhotoName { get; set; }

        /// <summary>Gets or sets the result SetPhotoAsync answers.</summary>
        public StaffPhotoSetResult PhotoSet { get; set; } = new() { Result = 1 };

        /// <summary>Gets the file names passed to SetPhotoAsync.</summary>
        public List<string?> PhotoNames { get; } = [];

        /// <summary>Answers the three roles of the procedure and a prefix, a country and a state.</summary>
        /// <returns>The lists.</returns>
        public Task<StaffOptionsResult> GetOptionsAsync()
        {
            Calls.Add(nameof(GetOptionsAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new StaffOptionsResult
            {
                Roles = [new() { Id = 1, Name = "Admin" }, new() { Id = 2, Name = "Formator" }, new() { Id = 3, Name = "Faculty" }],
                Prefixes = [new() { Id = 1, Name = "Fr." }],
                Countries = [new() { Id = 1, Name = "United States" }],
                States = [new() { Id = 5, CountryId = 1, Name = "Ohio" }],
            });
        }

        /// <summary>Answers PhotoName.</summary>
        /// <param name="id">The staff member (ignored).</param>
        /// <returns>The stored file name, or null.</returns>
        public Task<string?> GetPhotoNameAsync(int id)
        {
            Calls.Add(nameof(GetPhotoNameAsync));
            return Task.FromResult(PhotoName);
        }

        /// <summary>Records the file name and answers PhotoSet, or throws.</summary>
        /// <param name="id">The staff member (ignored).</param>
        /// <param name="fileName">The new file name, or null.</param>
        /// <returns>The configured result.</returns>
        public Task<StaffPhotoSetResult> SetPhotoAsync(int id, string? fileName)
        {
            Calls.Add(nameof(SetPhotoAsync));
            PhotoNames.Add(fileName);
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(PhotoSet);
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The staff member (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddAsync(StaffDTO input)
        {
            Calls.Add(nameof(AddAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The staff member (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateAsync(StaffUpdateDTO input)
        {
            Calls.Add(nameof(UpdateAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The staff member (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> EndAccessAsync(int id)
        {
            Calls.Add(nameof(EndAccessAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The rows (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveRightsAsync(UserRightsDTO input)
        {
            Calls.Add(nameof(SaveRightsAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The password (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SetPasswordAsync(StaffPasswordDTO input)
        {
            Calls.Add(nameof(SetPasswordAsync));
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="StaffService"/>: no entered seminary is refused before any data is touched; the outcomes of the procedure (already staff, password needed, own group,
    /// Administrator protected, own access, not found) become their messages and status codes; an add answers Created with the new id.
    /// </summary>
    public class StaffServiceTests
    {
        private readonly FakeStaffRepository _repository = new();
        private readonly FakeSeminaryFileHandler _files = new();

        private StaffService Service(UserContextData? user = null)
        {
            return new StaffService(_repository, _files, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<StaffService>.Instance);
        }

        [Fact]
        public async Task AddAsync_NoSeminaryEntered_Answers401AndTouchesNothing()
        {
            var result = await Service(new UserContextData { UserId = 41 }).AddAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task AddAsync_Added_Answers201WithTheId()
        {
            _repository.Outcome = 88;

            var result = await Service().AddAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(88, result.ResultData);
        }

        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, SeminaryMessages.StaffExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffPasswordRequired)]
        [InlineData(-8, ErrorCodes.UnprocessableEntity, SeminaryMessages.StateNotInCountry)]
        public async Task AddAsync_RuleOutcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(new StaffDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().AddAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffOwnGroup)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffAdministratorProtected)]
        [InlineData(-7, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffAccountProtected)]
        [InlineData(-8, ErrorCodes.UnprocessableEntity, SeminaryMessages.StateNotInCountry)]
        [InlineData(-9, ErrorCodes.Conflict, SeminaryMessages.StaffEmailUsed)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task UpdateAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new StaffUpdateDTO { Id = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, SeminaryMessages.AccessEnded)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffAdministratorProtected)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffOwnAccess)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task EndAccessAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().EndAccessAsync(new StaffIdDTO { Id = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_Saved_Answers200Saved()
        {
            var result = await Service().SaveRightsAsync(new UserRightsDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SetPasswordAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SetPasswordAsync(new StaffPasswordDTO { Id = 5, Password = "Secret!12" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_OtherSeminary_Answers404()
        {
            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().GetListAsync(new StaffQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetRightsAsync_AnswersTheRows()
        {
            var result = await Service().GetRightsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<List<UserRightResult>>(result.ResultData);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-7, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffAccountProtected)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SetActiveAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SetActiveAsync(new StaffActiveDTO { Id = 5, IsActive = false });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_AnswersTheRolesAndTheDboLists()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var options = Assert.IsType<StaffOptionsResult>(result.ResultData);
            Assert.Equal([1, 2, 3], options.Roles.Select(role => role.Id));
            Assert.Single(options.Prefixes);
            Assert.Single(options.Countries);
            Assert.Single(options.States);
        }

        [Fact]
        public async Task GetOptionsAsync_NoSeminaryEntered_Answers401()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        private static FormFile Image(byte[] content, string name = "photo.png")
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        private static readonly byte[] _pngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01];

        [Fact]
        public async Task SavePhotoAsync_Png_IsStoredAndTheOldFileRemoved()
        {
            _repository.PhotoSet = new StaffPhotoSetResult { Result = 1, PreviousFileName = "old.png" };

            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, File = Image(_pngBytes) });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            string? storedName = Assert.Single(_repository.PhotoNames);
            Assert.EndsWith(".png", storedName);
            Assert.True(_files.Files.ContainsKey(FakeSeminaryFileHandler.Key(SetupLimits.StaffPhotoFolder, storedName!)));
            Assert.Contains(Path.Combine(SetupLimits.StaffPhotoFolder, "old.png"), _files.Deleted);
        }

        [Fact]
        public async Task SavePhotoAsync_NotAnImage_Answers415AndStoresNothing()
        {
            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, File = Image([0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34], "x.png") });

            Assert.Equal(ErrorCodes.UnsupportedMediaType, result.StatusCode);
            Assert.Equal(SeminaryMessages.PhotoTypeInvalid, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.PhotoNames);
        }

        [Fact]
        public async Task SavePhotoAsync_NoFile_Answers400()
        {
            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(SeminaryMessages.PhotoRequired, result.StatusMessage);
        }

        [Fact]
        public async Task SavePhotoAsync_StaffNotFound_Answers404AndRemovesTheNewFile()
        {
            _repository.PhotoSet = new StaffPhotoSetResult { Result = -6 };

            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, File = Image(_pngBytes) });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task SavePhotoAsync_RepositoryThrows_Answers500AndRemovesTheNewFile()
        {
            _repository.Throw = true;

            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, File = Image(_pngBytes) });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task GetPhotoAsync_StoredPhoto_AnswersTheFile()
        {
            _repository.PhotoName = "p.png";
            _files.Files[FakeSeminaryFileHandler.Key(SetupLimits.StaffPhotoFolder, "p.png")] = _pngBytes;

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(FileSignature.PngContentType, file.ContentType);
        }

        [Fact]
        public async Task GetPhotoAsync_NoPhoto_Answers404()
        {
            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_FileMissing_Answers404()
        {
            _repository.PhotoName = "gone.png";

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_Removed_DeletesTheFile()
        {
            _repository.PhotoSet = new StaffPhotoSetResult { Result = 1, PreviousFileName = "old.png" };

            var result = await Service().DeletePhotoAsync(new StaffIdDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Null(Assert.Single(_repository.PhotoNames));
            Assert.Contains(Path.Combine(SetupLimits.StaffPhotoFolder, "old.png"), _files.Deleted);
        }

        [Fact]
        public async Task DeletePhotoAsync_NotFound_Answers404()
        {
            _repository.PhotoSet = new StaffPhotoSetResult { Result = -6 };

            var result = await Service().DeletePhotoAsync(new StaffIdDTO { Id = 5 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }
    }
}
