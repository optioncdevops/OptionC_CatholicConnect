namespace CatholicConnect.Institution.Application.Tests.Services.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffService"/> (IN10, IN25, IN29): every outcome of Institution.usp_Staff_Manage with its status and message per method, the Admin rule of Can Sign
    /// In and the Admin flag, the invitation after Can Sign In on, the request without an account and the exception path.
    /// </summary>
    public class StaffServiceTests
    {
        private readonly FakeStaffRepository _repository = new();
        private readonly FakeStaffInvitationService _invitation = new();

        private StaffService Service(int role = 1)
        {
            return new StaffService(_repository, _invitation, TestData.Token(14, role), NullLogger<StaffService>.Instance);
        }

        [Fact]
        public async Task GetStaffListAsync_Token_AnswersThePage()
        {
            var result = await Service().GetStaffListAsync(new StaffQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.IsType<PagedResult<StaffListResult>>(result.ResultData);
        }

        [Fact]
        public async Task GetStaffAsync_OtherInstitutionOrMissing_AnswersNotFound()
        {
            _repository.Detail = null;

            var result = await Service().GetStaffAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetStaffAsync_Found_AnswersTheRow()
        {
            var result = await Service().GetStaffAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        [Fact]
        public async Task SearchPeopleAsync_Token_AnswersThePage()
        {
            var result = await Service().SearchPeopleAsync(new StaffPersonQueryDTO { PersonSource = 3, Search = "Ada" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<StaffPersonResult>>(result.ResultData);
        }

        [Fact]
        public async Task AddStaffAsync_Saved_AnswersCreatedWithTheId()
        {
            _repository.Outcome = 41;

            var result = await Service(2).AddStaffAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
        }

        [Theory]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, StaffMessages.JobRoleInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, StaffMessages.PersonNotFound)]
        [InlineData(-6, ErrorCodes.Conflict, StaffMessages.AssignedByCongregation)]
        [InlineData(-7, ErrorCodes.Conflict, StaffMessages.Duplicate)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task AddStaffAsync_Refusal_AnswersTheMappedStatusWithoutData(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service(2).AddStaffAsync(new StaffDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(-2, ErrorCodes.Conflict, StaffMessages.CongregationRow)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, StaffMessages.JobRoleInvalid)]
        [InlineData(-7, ErrorCodes.Conflict, StaffMessages.Duplicate)]
        [InlineData(-8, ErrorCodes.UnprocessableEntity, StaffMessages.RoleChangeDateInvalid)]
        [InlineData(-9, ErrorCodes.Conflict, StaffMessages.Ended)]
        [InlineData(-11, ErrorCodes.Conflict, StaffMessages.LastAdmin)]
        [InlineData(-19, ErrorCodes.UnprocessableEntity, StaffMessages.DateFromFuture)]
        [InlineData(-20, ErrorCodes.Conflict, StaffMessages.EmailLocked)]
        [InlineData(-21, ErrorCodes.Conflict, StaffMessages.PersonExists)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task UpdateStaffAsync_Refusal_AnswersTheMappedStatusWithoutData(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddStaffAsync_HeadRoleTaken_NamesTheHolder()
        {
            _repository.Outcome = (int)StaffOutcome.HeadRoleTaken;
            _repository.HolderName = "Mary Joseph";

            var result = await Service(2).AddStaffAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This Role Is Already Held By Mary Joseph. End Their Role First.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public async Task UpdateStaffAsync_HeadRoleTakenWithoutName_AnswersTheGeneralText(string? holder)
        {
            _repository.Outcome = (int)StaffOutcome.HeadRoleTaken;
            _repository.HolderName = holder;

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(StaffMessages.HeadRoleTakenNoName, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateStaffAsync_HeadRoleTaken_NamesTheHolder()
        {
            _repository.Outcome = (int)StaffOutcome.HeadRoleTaken;
            _repository.HolderName = "Mary Joseph";

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This Role Is Already Held By Mary Joseph. End Their Role First.", result.StatusMessage);
        }

        [Fact]
        public async Task UpdateStaffAsync_RoleChange_AnswersTheNewRowId()
        {
            _repository.Outcome = 77;

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(77, result.ResultData);
        }

        [Fact]
        public async Task EndStaffAsync_Ended_AnswersUpdated()
        {
            var result = await Service().EndStaffAsync(new StaffEndDTO { Id = 5, DateTo = DateTime.UtcNow.Date });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(-2, ErrorCodes.Conflict, StaffMessages.CongregationRow)]
        [InlineData(-9, ErrorCodes.Conflict, StaffMessages.Ended)]
        [InlineData(-11, ErrorCodes.Conflict, StaffMessages.LastAdmin)]
        [InlineData(-14, ErrorCodes.UnprocessableEntity, StaffMessages.DateToBeforeDateFrom)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task EndStaffAsync_Refusal_AnswersTheMappedStatus(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service(2).EndStaffAsync(new StaffEndDTO { Id = 5, DateTo = DateTime.UtcNow.Date });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteStaffAsync_Deleted_AnswersDeleted()
        {
            var result = await Service().DeleteStaffAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(-2, ErrorCodes.Conflict, StaffMessages.CongregationRow)]
        [InlineData(-11, ErrorCodes.Conflict, StaffMessages.LastAdmin)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task DeleteStaffAsync_Refusal_AnswersTheMappedStatus(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service(2).DeleteStaffAsync(5);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SetStaffSignInAndAdmin_StaffRole_AnswersForbiddenWithoutCallingTheDatabase()
        {
            var on = await Service(2).SetStaffSignInAsync(new StaffSignInDTO { Id = 5, CanSignIn = true });
            var off = await Service(2).SetStaffSignInAsync(new StaffSignInDTO { Id = 5, CanSignIn = false });
            var admin = await Service(2).SetStaffAdminAsync(new StaffAdminDTO { Id = 5, IsPortalAdmin = true });

            Assert.All([on, off, admin], result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.All([on, off, admin], result => Assert.Equal(StaffMessages.AdminOnly, result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_invitation.Invited);
        }

        [Theory]
        [InlineData(InstitutionInvitationOutcome.Invited, ErrorCodes.Success, StaffMessages.SignInGiven)]
        [InlineData(InstitutionInvitationOutcome.AccessGranted, ErrorCodes.Success, StaffMessages.SignInGiven)]
        [InlineData(InstitutionInvitationOutcome.NothingToInvite, ErrorCodes.Conflict, StaffMessages.SignInNotGiven)]
        [InlineData(InstitutionInvitationOutcome.Failed, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task SetStaffSignInAsync_On_InvitesThePreparedRow(InstitutionInvitationOutcome invitation, long status, string message)
        {
            _invitation.Outcome = invitation;

            var result = await Service().SetStaffSignInAsync(new StaffSignInDTO { Id = 5, CanSignIn = true });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([7], _invitation.Invited);
        }

        [Theory]
        [InlineData(-16, ErrorCodes.Success, StaffMessages.AlreadySignedIn)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, StaffMessages.EmailMissing)]
        [InlineData(-9, ErrorCodes.Conflict, StaffMessages.Ended)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SetStaffSignInAsync_OnRefusalOrAlreadyOn_InvitesNobody(int outcome, long status, string message)
        {
            _repository.PrepareOutcome = outcome;

            var result = await Service().SetStaffSignInAsync(new StaffSignInDTO { Id = 5, CanSignIn = true });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_invitation.Invited);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, StaffMessages.SignInRemoved)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(-11, ErrorCodes.Conflict, StaffMessages.LastAdmin)]
        public async Task SetStaffSignInAsync_Off_AnswersTheOutcome(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SetStaffSignInAsync(new StaffSignInDTO { Id = 5, CanSignIn = false });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([nameof(IStaffRepository.RevokeSignInAsync)], _repository.Calls);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Forbidden, StaffMessages.AdminOnly)]
        [InlineData(-9, ErrorCodes.Conflict, StaffMessages.Ended)]
        [InlineData(-11, ErrorCodes.Conflict, StaffMessages.LastAdmin)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task SetStaffAdminAsync_Admin_AnswersTheOutcome(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SetStaffAdminAsync(new StaffAdminDTO { Id = 5, IsPortalAdmin = false });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task EveryMethod_NoAccountOrChoiceToken_AnswersUnAuthorizedWithoutReadingData()
        {
            var service = new StaffService(_repository, _invitation, new UserContextData { UserId = 52, InstitutionId = 0, PortalRole = 1 }, NullLogger<StaffService>.Instance);

            ResultArgs[] results =
            [
                await service.GetStaffListAsync(new StaffQueryDTO()),
                await service.GetStaffAsync(1),
                await service.SearchPeopleAsync(new StaffPersonQueryDTO()),
                await service.AddStaffAsync(new StaffDTO()),
                await service.UpdateStaffAsync(new StaffUpdateDTO()),
                await service.EndStaffAsync(new StaffEndDTO()),
                await service.SetStaffSignInAsync(new StaffSignInDTO()),
                await service.SetStaffAdminAsync(new StaffAdminDTO()),
                await service.DeleteStaffAsync(1)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetStaffListAsync(new StaffQueryDTO()),
                await service.GetStaffAsync(1),
                await service.SearchPeopleAsync(new StaffPersonQueryDTO()),
                await service.AddStaffAsync(new StaffDTO()),
                await service.UpdateStaffAsync(new StaffUpdateDTO()),
                await service.EndStaffAsync(new StaffEndDTO()),
                await service.SetStaffSignInAsync(new StaffSignInDTO { CanSignIn = true }),
                await service.SetStaffAdminAsync(new StaffAdminDTO()),
                await service.DeleteStaffAsync(1)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }
    }
}
