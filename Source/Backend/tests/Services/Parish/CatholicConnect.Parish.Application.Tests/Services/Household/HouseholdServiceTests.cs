namespace CatholicConnect.Parish.Application.Tests.Services.Household
{
    /// <summary>
    /// Tests for <see cref="HouseholdService"/>: every read and write outcome with its exact status code and message, the unauthenticated and Member refusals,
    /// and the exception path.
    /// </summary>
    public class HouseholdServiceTests
    {
        private readonly FakeHouseholdRepository _repository = new();
        private readonly RecordingLogger<HouseholdService> _logger = new();

        private HouseholdService Service(UserContextData? user = null)
        {
            return new HouseholdService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        private static UserContextData Member()
        {
            return new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
        }

        [Fact]
        public async Task GetHouseholdsAsync_Data_ReturnsSuccessAndTheData()
        {
            var argument = new HouseholdQueryDTO { IsActive = true };

            var result = await Service().GetHouseholdsAsync(argument);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Households, result.ResultData);
            Assert.Same(argument, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetHouseholdsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetHouseholdsAsync(new HouseholdQueryDTO { IsActive = true });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHouseholdsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetHouseholdsAsync(new HouseholdQueryDTO { IsActive = true });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetHouseholdsFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_Data_ReturnsSuccessAndTheData()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetHouseholdOptionsFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetFamilyChoicesAsync_Data_ReturnsSuccessAndTheData()
        {
            var argument = new HouseholdFamilyChoiceQueryDTO { Search = "Smith" };

            var result = await Service().GetFamilyChoicesAsync(argument);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.FamilyChoices, result.ResultData);
            Assert.Same(argument, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetFamilyChoicesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetFamilyChoicesAsync(new HouseholdFamilyChoiceQueryDTO { Search = "Smith" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetFamilyChoicesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFamilyChoicesAsync(new HouseholdFamilyChoiceQueryDTO { Search = "Smith" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetHouseholdFamilyChoicesFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetHeadCandidatesAsync_Data_ReturnsSuccessAndTheData()
        {
            var argument = new HouseholdHeadCandidateQueryDTO { HouseholdId = 5, FamilyIds = [3] };

            var result = await Service().GetHeadCandidatesAsync(argument);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Candidates, result.ResultData);
            Assert.Same(argument, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetHeadCandidatesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetHeadCandidatesAsync(new HouseholdHeadCandidateQueryDTO { HouseholdId = 5, FamilyIds = [3] });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHeadCandidatesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetHeadCandidatesAsync(new HouseholdHeadCandidateQueryDTO { HouseholdId = 5, FamilyIds = [3] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetHouseholdHeadCandidatesFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetHouseholdAsync_Found_ReturnsSuccessAndPassesTheId()
        {
            _repository.Detail = new HouseholdDetailResult { Household = new HouseholdResult { Id = 5, Code = "HH0001" } };

            var result = await Service().GetHouseholdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetHouseholdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetHouseholdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetHouseholdAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetHouseholdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHouseholdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetHouseholdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetHouseholdFailed);
        }

        [Theory]
        [InlineData(HouseholdSaveStatus.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(HouseholdSaveStatus.FamilyUnavailable, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdFamilyUnavailable)]
        [InlineData(HouseholdSaveStatus.HeadNotEligible, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadNotEligible)]
        [InlineData(HouseholdSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(HouseholdSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        [InlineData(HouseholdSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddHouseholdAsync_Outcome_ReturnsTheStatusAndMessage(HouseholdSaveStatus status, int code, string message)
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)status, Id = 5 };
            var input = new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 };

            var result = await Service().AddHouseholdAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddHouseholdAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = 99 };

            var result = await Service().AddHouseholdAsync(new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddHouseholdAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddHouseholdAsync(new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddHouseholdAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var result = await Service(Member()).AddHouseholdAsync(new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddHouseholdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddHouseholdAsync(new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.SaveHouseholdFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(HouseholdSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(HouseholdSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(HouseholdSaveStatus.Inactive, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInactive)]
        [InlineData(HouseholdSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(HouseholdSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        public async Task UpdateHouseholdAsync_Outcome_ReturnsTheStatusAndMessage(HouseholdSaveStatus status, int code, string message)
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)status, Id = 5 };
            var input = new HouseholdUpdateDTO { Id = 5, Name = "Smith Household" };

            var result = await Service().UpdateHouseholdAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateHouseholdAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = 99 };

            var result = await Service().UpdateHouseholdAsync(new HouseholdUpdateDTO { Id = 5, Name = "Smith Household" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateHouseholdAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateHouseholdAsync(new HouseholdUpdateDTO { Id = 5, Name = "Smith Household" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateHouseholdAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var result = await Service(Member()).UpdateHouseholdAsync(new HouseholdUpdateDTO { Id = 5, Name = "Smith Household" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateHouseholdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateHouseholdAsync(new HouseholdUpdateDTO { Id = 5, Name = "Smith Household" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.UpdateHouseholdFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(HouseholdSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(HouseholdSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(HouseholdSaveStatus.HasFamilies, ErrorCodes.Conflict, ParishMessages.HouseholdHasFamilies)]
        public async Task DeleteHouseholdAsync_Outcome_ReturnsTheStatusAndMessage(HouseholdSaveStatus status, int code, string message)
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)status, Id = 5 };

            var result = await Service().DeleteHouseholdAsync(5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteHouseholdAsync_UnknownOutcome_ReturnsDeleteFailed()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = 99 };

            var result = await Service().DeleteHouseholdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteHouseholdAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteHouseholdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteHouseholdAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var result = await Service(Member()).DeleteHouseholdAsync(5);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteHouseholdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteHouseholdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.DeleteHouseholdFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(HouseholdSaveStatus.Done, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(HouseholdSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(HouseholdSaveStatus.Inactive, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInactive)]
        [InlineData(HouseholdSaveStatus.FamilyUnavailable, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdFamilyUnavailable)]
        public async Task AssociateFamilyAsync_Outcome_ReturnsTheStatusAndMessage(HouseholdSaveStatus status, int code, string message)
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)status, Id = 5 };
            var input = new HouseholdFamilyDTO { HouseholdId = 5, FamilyId = 3 };

            var result = await Service().AssociateFamilyAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AssociateFamilyAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = 99 };

            var result = await Service().AssociateFamilyAsync(new HouseholdFamilyDTO { HouseholdId = 5, FamilyId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AssociateFamilyAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AssociateFamilyAsync(new HouseholdFamilyDTO { HouseholdId = 5, FamilyId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AssociateFamilyAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var result = await Service(Member()).AssociateFamilyAsync(new HouseholdFamilyDTO { HouseholdId = 5, FamilyId = 3 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AssociateFamilyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AssociateFamilyAsync(new HouseholdFamilyDTO { HouseholdId = 5, FamilyId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.AssociateHouseholdFamilyFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(HouseholdSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(HouseholdSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(HouseholdSaveStatus.HeadFamily, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadFamily)]
        [InlineData(HouseholdSaveStatus.Inactive, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task RemoveFamilyAsync_Outcome_ReturnsTheStatusAndMessage(HouseholdSaveStatus status, int code, string message)
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)status, Id = 5 };
            var input = new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = "Moved out." };

            var result = await Service().RemoveFamilyAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task RemoveFamilyAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = 99 };

            var result = await Service().RemoveFamilyAsync(new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = "Moved out." });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task RemoveFamilyAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).RemoveFamilyAsync(new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = "Moved out." });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RemoveFamilyAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var result = await Service(Member()).RemoveFamilyAsync(new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = "Moved out." });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RemoveFamilyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RemoveFamilyAsync(new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = "Moved out." });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.RemoveHouseholdFamilyFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(HouseholdSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(HouseholdSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(HouseholdSaveStatus.Inactive, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInactive)]
        [InlineData(HouseholdSaveStatus.HeadNotEligible, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadNotEligible)]
        [InlineData(HouseholdSaveStatus.AlreadyHead, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadAlreadySet)]
        public async Task ChangeHeadAsync_Outcome_ReturnsTheStatusAndMessage(HouseholdSaveStatus status, int code, string message)
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)status, Id = 5 };
            var input = new HouseholdHeadChangeDTO { HouseholdId = 5, MemberId = 8 };

            var result = await Service().ChangeHeadAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task ChangeHeadAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = 99 };

            var result = await Service().ChangeHeadAsync(new HouseholdHeadChangeDTO { HouseholdId = 5, MemberId = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task ChangeHeadAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).ChangeHeadAsync(new HouseholdHeadChangeDTO { HouseholdId = 5, MemberId = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ChangeHeadAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var result = await Service(Member()).ChangeHeadAsync(new HouseholdHeadChangeDTO { HouseholdId = 5, MemberId = 8 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ChangeHeadAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ChangeHeadAsync(new HouseholdHeadChangeDTO { HouseholdId = 5, MemberId = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.ChangeHouseholdHeadFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(HouseholdSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(HouseholdSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(HouseholdSaveStatus.HasFamilies, ErrorCodes.Conflict, ParishMessages.HouseholdHasFamiliesDeactivate)]
        public async Task SetStatusAsync_Outcome_ReturnsTheStatusAndMessage(HouseholdSaveStatus status, int code, string message)
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)status, Id = 5 };
            var input = new HouseholdStatusDTO { HouseholdId = 5, IsActive = false };

            var result = await Service().SetStatusAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SetStatusAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = 99 };

            var result = await Service().SetStatusAsync(new HouseholdStatusDTO { HouseholdId = 5, IsActive = false });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SetStatusAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).SetStatusAsync(new HouseholdStatusDTO { HouseholdId = 5, IsActive = false });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SetStatusAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var result = await Service(Member()).SetStatusAsync(new HouseholdStatusDTO { HouseholdId = 5, IsActive = false });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SetStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetStatusAsync(new HouseholdStatusDTO { HouseholdId = 5, IsActive = false });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.SetHouseholdStatusFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddHouseholdAsync_Done_ReturnsTheNewId()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)HouseholdSaveStatus.Done, Id = 41 };

            var result = await Service().AddHouseholdAsync(new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 });

            Assert.Equal(41, result.ResultData);
        }

        [Fact]
        public async Task AddHouseholdAsync_Refused_ReturnsNoId()
        {
            _repository.Outcome = new HouseholdSaveResult { Result = (int)HouseholdSaveStatus.FamilyUnavailable, Id = null };

            var result = await Service().AddHouseholdAsync(new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 });

            Assert.Null(result.ResultData);
        }
    }
}
