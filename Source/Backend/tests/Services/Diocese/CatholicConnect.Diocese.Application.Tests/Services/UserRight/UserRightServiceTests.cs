namespace CatholicConnect.Diocese.Application.Tests.Services.UserRight
{
    /// <summary>
    /// Tests for <see cref="UserRightService"/>: every outcome of the role list, read and save operations with its exact status code and message, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class UserRightServiceTests
    {
        private readonly FakeUserRightRepository _repository = new();

        private UserRightService Service(UserContextData? user = null)
        {
            return new UserRightService(_repository, user ?? TestUsers.SignedIn(), NullLogger<UserRightService>.Instance);
        }

        private static UserRightSaveResult Outcome(UserRightStatus status)
        {
            return new UserRightSaveResult { Result = (int)status };
        }

        private static UserRightDTO Save()
        {
            return new UserRightDTO { RoleId = 7, Rights = [new UserRightItemDTO { FeatureId = 5, AccessRight = 2 }] };
        }

        [Fact]
        public async Task GetRightRoleListAsync_Roles_ReturnsSuccessWithTheList()
        {
            _repository.Roles = [new UserRightOptionResult { Id = 7, Name = "Staff" }];

            var result = await Service().GetRightRoleListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Roles, result.ResultData);
        }

        [Fact]
        public async Task GetRightRoleListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetRightRoleListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightRoleListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRightRoleListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRightsAsync_Role_ReturnsTheTree()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Staff", Features = [new UserRightFeatureResult { FeatureId = 5, Title = "Families", Kind = 2, ParentId = 4, CanGrant = true, AccessRight = 2 }] };
            var query = new UserRightScopeDTO { RoleId = 7 };

            var result = await Service().GetRightsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.Equal(7, tree.RoleId);
            Assert.Equal("Staff", tree.RoleName);
            Assert.Same(_repository.Read.Features, tree.Features);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightsAsync_RoleNotOfTheDiocese_ReturnsUnprocessableEntity()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.InvalidRole };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { RoleId = 4 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.RightRoleInvalid, result.StatusMessage);
            Assert.Equal("The Selected Role Is Not Available In This Diocese.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetRightsAsync_UnexpectedOutcome_ReturnsInternalServerError()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.OwnAccess };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { RoleId = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRightsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRightsAsync(new UserRightScopeDTO { RoleId = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { RoleId = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_Done_ReturnsSuccessWithTheNumberOfChangedRights()
        {
            var input = Save();

            var result = await Service().SaveRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Equal(2, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SaveRightsAsync_SameRightsAgain_ReturnsSuccessWithZeroChanged()
        {
            _repository.Outcome = new UserRightSaveResult { Result = (int)UserRightStatus.Done, Changed = 0 };

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_RoleNotOfTheDiocese_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidRole);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.RightRoleInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_FeatureIsAHeader_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidFeature);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.RightFeatureInvalid, result.StatusMessage);
            Assert.Equal("One Or More Features Are Not Valid For The Diocese Menu.", result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_AccessRightNotValid_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidAccess);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.RightAccessInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_OwnUserRightsAccessWouldBeRemoved_ReturnsConflict()
        {
            _repository.Outcome = Outcome(UserRightStatus.OwnAccess);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.RightOwnAccess, result.StatusMessage);
            Assert.Equal("You Cannot Remove Your Own Access To User Rights.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_SystemRole_ReturnsForbiddenWithTheSystemRoleMessage()
        {
            _repository.Outcome = Outcome(UserRightStatus.SystemRole);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.RightSystemRole, result.StatusMessage);
            Assert.Equal("A System Role Is Common To Every Diocese And Can Only Be Changed In The Acutis Portal.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetRightsAsync_SystemRole_ReturnsTheTreeFlaggedAsSystem()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.Done, RoleName = "Bishop", IsSystem = true };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { RoleId = 4 });

            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.True(tree.IsSystem);
            Assert.Equal("Bishop", tree.RoleName);
        }

        [Fact]
        public async Task GetRightsAsync_OutcomeSystemRole_ReturnsInternalServerError()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.SystemRole };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { RoleId = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_AdminWouldBeLowered_ReturnsConflict()
        {
            _repository.Outcome = Outcome(UserRightStatus.AdminFloor);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.RightAdminFloor, result.StatusMessage);
            Assert.Equal("The Admin Role Must Keep Read/Write Access To User Rights.", result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_UnknownOutcome_ReturnsInternalServerErrorWithSaveFailed()
        {
            _repository.Outcome = new UserRightSaveResult { Result = 99 };

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightRoleListAsync_TokenWithoutDiocese_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData { UserId = 7, DioceseId = 0, RoleId = 1 }).GetRightRoleListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightsAsync_TokenWithoutDiocese_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData { UserId = 7, DioceseId = 0, RoleId = 1 }).GetRightsAsync(new UserRightScopeDTO { RoleId = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveRightsAsync_TokenWithoutDiocese_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(new UserContextData { UserId = 7, DioceseId = 0, RoleId = 1 }).SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void Messages_AreTitleCaseSentencesEndingWithAPeriod()
        {
            string[] messages =
            [
                DioceseMessages.RightRoleInvalid, DioceseMessages.RightFeatureInvalid, DioceseMessages.RightAccessInvalid, DioceseMessages.RightOwnAccess, DioceseMessages.RightAdminFloor, DioceseMessages.RightSystemRole,
                DioceseMessages.RightFeatureRequired, DioceseMessages.RightsRequired, DioceseMessages.RightsTooMany, DioceseMessages.RightsDuplicate, DioceseMessages.RightsItemMissing
            ];

            foreach (string message in messages)
            {
                Assert.EndsWith(".", message);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(!char.IsLetter(word[0]) || char.IsUpper(word[0]), message));
            }
        }
    }
}
