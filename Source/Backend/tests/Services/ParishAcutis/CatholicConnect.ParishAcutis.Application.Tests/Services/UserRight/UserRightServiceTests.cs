namespace CatholicConnect.ParishAcutis.Application.Tests.Services.UserRight
{
    /// <summary>
    /// Tests for <see cref="UserRightService"/>: every outcome of the role list, read and save operations with its exact status code and
    /// message, the unauthenticated refusal and the exception path.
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
            return new UserRightDTO { PortalId = (int)UserRightPortal.Acutis, RoleId = 37, Rights = [new UserRightItemDTO { FeatureId = 5, AccessRight = 2 }] };
        }

        [Fact]
        public async Task GetRightRoleListAsync_Roles_ReturnsSuccessWithTheList()
        {
            _repository.Roles = [new UserRightOptionResult { Id = 37, Name = "Member Service" }];
            var query = new UserRightPortalDTO { PortalId = 1 };

            var result = await Service().GetRightRoleListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Roles, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightRoleListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetRightRoleListAsync(new UserRightPortalDTO { PortalId = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightRoleListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRightRoleListAsync(new UserRightPortalDTO { PortalId = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRightsAsync_ParishPortalSystemRole_ReturnsTheTreeForTheCommonPlace()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Staff" };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 3, RoleId = 7 });

            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.Equal(3, tree.PortalId);
            Assert.Equal(7, tree.RoleId);
            Assert.Equal("Staff", tree.RoleName);
        }

        [Fact]
        public async Task SaveRightsAsync_ParishAdminWouldBeLowered_ReturnsConflict()
        {
            _repository.Outcome = Outcome(UserRightStatus.ParishAdminFloor);

            var result = await Service().SaveRightsAsync(new UserRightDTO { PortalId = (int)UserRightPortal.Parish, RoleId = 1, Rights = [new UserRightItemDTO { FeatureId = 16, AccessRight = 2 }] });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightParishAdminFloor, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_ParishPortalDone_PassesTheBodyToTheRepository()
        {
            var input = new UserRightDTO { PortalId = (int)UserRightPortal.Parish, RoleId = 7, Rights = [new UserRightItemDTO { FeatureId = 16, AccessRight = 1 }] };

            var result = await Service().SaveRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightsAsync_AcutisRole_ReturnsTheTree()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Member Service", Features = [new UserRightFeatureResult { FeatureId = 5, Title = "User Details", Kind = 1, CanGrant = true, AccessRight = 2 }] };
            var query = new UserRightScopeDTO { PortalId = 1, RoleId = 37 };

            var result = await Service().GetRightsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.Equal(1, tree.PortalId);
            Assert.Equal(37, tree.RoleId);
            Assert.Equal("Member Service", tree.RoleName);
            Assert.Same(_repository.Read.Features, tree.Features);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightsAsync_DiocesePortalSystemRole_ReturnsTheTreeForTheCommonPlace()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Admin" };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 2, RoleId = 1 });

            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.Equal(2, tree.PortalId);
            Assert.Equal("Admin", tree.RoleName);
        }

        [Fact]
        public async Task GetRightsAsync_RoleOfAnotherPortal_ReturnsUnprocessableEntity()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.InvalidRole };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 1, RoleId = 4 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightRoleInvalid, result.StatusMessage);
            Assert.Equal("The Selected Role Does Not Belong To This Portal.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetRightsAsync_UnexpectedOutcome_ReturnsInternalServerError()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.OwnAccess };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 1, RoleId = 37 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRightsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRightsAsync(new UserRightScopeDTO { PortalId = 1, RoleId = 37 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 1, RoleId = 37 });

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
            Assert.Equal("Updated Successfully.", result.StatusMessage);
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
        public async Task SaveRightsAsync_RoleOfAnotherPortal_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidRole);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightRoleInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_FeatureIsAHeader_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidFeature);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightFeatureInvalid, result.StatusMessage);
            Assert.Equal("One Or More Features Are Not Valid For This Portal.", result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_AccessRightNotValid_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidAccess);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightAccessInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_OwnUserRightsAccessWouldBeRemoved_ReturnsConflict()
        {
            _repository.Outcome = Outcome(UserRightStatus.OwnAccess);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightOwnAccess, result.StatusMessage);
            Assert.Equal("You Cannot Remove Your Own Access To User Rights.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_AcutisAdminWouldBeLowered_ReturnsConflict()
        {
            _repository.Outcome = Outcome(UserRightStatus.AdminFloor);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightAdminFloor, result.StatusMessage);
            Assert.Equal("The Acutis Admin Role Must Keep Read/Write Access To User Rights.", result.StatusMessage);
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
                ParishAcutisMessages.RightRoleInvalid, ParishAcutisMessages.RightFeatureInvalid, ParishAcutisMessages.RightAccessInvalid,
                ParishAcutisMessages.RightOwnAccess, ParishAcutisMessages.RightAdminFloor, ParishAcutisMessages.RightPortalInvalid,
                ParishAcutisMessages.RightFeatureRequired, ParishAcutisMessages.RightsRequired, ParishAcutisMessages.RightsTooMany,
                ParishAcutisMessages.RightsDuplicate, ParishAcutisMessages.RightsItemMissing, ParishAcutisMessages.NewPasswordSameAsCurrent,
                ParishAcutisMessages.RightParishAdminFloor
            ];

            foreach (string message in messages)
            {
                Assert.EndsWith(".", message);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(!char.IsLetter(word[0]) || char.IsUpper(word[0]), message));
            }
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRightRoleListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRightsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveRightsAsync(null!));
        }
    }
}
