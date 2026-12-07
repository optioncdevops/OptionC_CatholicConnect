namespace CatholicConnect.Seminary.Application.Tests.Services.Settings
{
    /// <summary>
    /// Hand-written fake of ISettingsRepository: answers the configured outcome for every change, or throws.
    /// </summary>
    public sealed class FakeSettingsRepository: ISettingsRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Answers empty lists, or throws.</summary>
        /// <returns>Empty lists.</returns>
        public Task<SettingsResult> GetAsync()
        {
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new SettingsResult());
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The year level (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveYearLevelAsync(YearLevelDTO input)
        {
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The grade (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveGradeAsync(GradeScaleDTO input)
        {
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The value (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveMasterValueAsync(MasterValueDTO input)
        {
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The move (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> MoveYearLevelAsync(YearLevelMoveDTO input)
        {
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The values (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveValuesAsync(SettingValuesDTO input)
        {
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The year level (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> DeleteYearLevelAsync(int id)
        {
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The grade (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> DeleteGradeAsync(int id)
        {
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The value (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> DeleteMasterValueAsync(int id)
        {
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="SettingsService"/>: no entered seminary is refused; an add answers Created "Saved Successfully.", a change Success "Updated Successfully."; the outcomes
    /// duplicate, in use, cannot move and not found become their messages and status codes.
    /// </summary>
    public class SettingsServiceTests
    {
        private readonly FakeSettingsRepository _repository = new();

        private SettingsService Service(UserContextData? user = null)
        {
            return new SettingsService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<SettingsService>.Instance);
        }

        [Fact]
        public async Task GetAsync_NoSeminaryEntered_Answers401()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetAsync_AnswersTheLists()
        {
            var result = await Service().GetAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<SettingsResult>(result.ResultData);
        }

        [Fact]
        public async Task SaveYearLevelAsync_New_Answers201Saved()
        {
            _repository.Outcome = 9;

            var result = await Service().SaveYearLevelAsync(new YearLevelDTO { Id = 0, Name = "Theology I", StageId = 3 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
        }

        [Fact]
        public async Task SaveYearLevelAsync_Changed_Answers200Updated()
        {
            _repository.Outcome = 9;

            var result = await Service().SaveYearLevelAsync(new YearLevelDTO { Id = 9, Name = "Theology I", StageId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, SeminaryMessages.ValueExists)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SaveGradeAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SaveGradeAsync(new GradeScaleDTO { Id = 4, Grade = "A" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveMasterValueAsync_Duplicate_Answers409()
        {
            _repository.Outcome = -1;

            var result = await Service().SaveMasterValueAsync(new MasterValueDTO { MasterType = 1, Value = "Philosophy" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(SeminaryMessages.ValueExists, result.StatusMessage);
        }

        [Fact]
        public async Task MoveYearLevelAsync_CannotMove_Answers422()
        {
            _repository.Outcome = -8;

            var result = await Service().MoveYearLevelAsync(new YearLevelMoveDTO { Id = 2, Step = -1 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(SeminaryMessages.CannotMove, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(-7, ErrorCodes.Conflict, SeminaryMessages.ValueInUse)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteMasterValueAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteMasterValueAsync(5);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(-7, ErrorCodes.Conflict, SeminaryMessages.ValueInUse)]
        public async Task DeleteYearLevelAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteYearLevelAsync(5);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteGradeAsync_InUse_Answers409()
        {
            _repository.Outcome = -7;

            var result = await Service().DeleteGradeAsync(5);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
        }

        [Fact]
        public async Task SaveValuesAsync_Saved_Answers200()
        {
            var result = await Service().SaveValuesAsync(new SettingValuesDTO { PhilosophyCreditMinimum = 30, TheologyCreditMinimum = 12, RetentionYears = 2 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task SaveYearLevelAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().SaveYearLevelAsync(new YearLevelDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
