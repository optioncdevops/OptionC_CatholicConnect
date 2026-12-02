namespace CatholicConnect.ParishAcutis.Application.Tests.Services.UserRight
{
    /// <summary>
    /// Tests for <see cref="UserRightService"/>: every outcome of the role list, diocese selector, read and save operations with its exact status code and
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
        public async Task GetRightDioceseListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<UserRightDioceseResult> { Items = [new UserRightDioceseResult { Id = 2, Code = "DIO/1", Name = "Alpha" }], TotalCount = 1 };
            var query = new UserRightDioceseQueryDTO { PageNumber = 2, PageSize = 5, Search = "Al" };

            var result = await Service().GetRightDioceseListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightDioceseListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRightDioceseListAsync(new UserRightDioceseQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightDioceseListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRightDioceseListAsync(new UserRightDioceseQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRightParishListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.ParishPage = new PagedResult<UserRightParishResult> { Items = [new UserRightParishResult { Id = 4, Code = "P/1", Name = "Saint Mary", DioceseName = "Alpha" }], TotalCount = 1 };
            var query = new UserRightParishQueryDTO { PageNumber = 2, PageSize = 5, Search = "Sa", DioceseId = 2 };

            var result = await Service().GetRightParishListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.ParishPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightParishListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetRightParishListAsync(new UserRightParishQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRightParishListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRightParishListAsync(new UserRightParishQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRightsAsync_ParishRole_ReturnsTheParishAndItsName()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Staff", ParishName = "Saint Mary" };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 3, RoleId = 7, ParishId = 12 });

            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.Equal(3, tree.PortalId);
            Assert.Equal(12, tree.ParishId);
            Assert.Equal("Saint Mary", tree.ParishName);
            Assert.Null(tree.DioceseId);
            Assert.Equal("Staff", tree.RoleName);
        }

        [Fact]
        public async Task GetRightsAsync_AllDioceses_ReturnsNoDioceseAndKeepsADifferingAccessAsNull()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Staff", Features = [new UserRightFeatureResult { FeatureId = 5, Title = "Announcements", Kind = 1, CanGrant = true, AccessRight = null }] };
            var query = new UserRightScopeDTO { PortalId = (int)UserRightPortal.Diocese, RoleId = 7, DioceseId = 9, ApplyToAll = true };

            var result = await Service().GetRightsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.True(tree.ApplyToAll);
            Assert.Null(tree.DioceseId);
            Assert.Null(tree.ParishId);
            Assert.Null(Assert.Single(tree.Features).AccessRight);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightsAsync_AllParishes_ReturnsNoParish()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Staff" };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = (int)UserRightPortal.Parish, RoleId = 7, ParishId = 12, ApplyToAll = true });

            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.True(tree.ApplyToAll);
            Assert.Null(tree.ParishId);
            Assert.Equal("Staff", tree.RoleName);
        }

        [Fact]
        public async Task SaveRightsAsync_AllParishes_PassesTheInputWithApplyToAllAndAnswersUpdated()
        {
            var input = new UserRightDTO { PortalId = (int)UserRightPortal.Parish, RoleId = 7, ApplyToAll = true, Rights = [new UserRightItemDTO { FeatureId = 18, AccessRight = 1 }] };

            var result = await Service().SaveRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.True(Assert.IsType<UserRightDTO>(_repository.ReceivedArgument).ApplyToAll);
        }

        [Fact]
        public async Task SaveRightsAsync_AllDiocesesWithARoleOfOneDiocese_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidRole);

            var result = await Service().SaveRightsAsync(new UserRightDTO { PortalId = (int)UserRightPortal.Diocese, RoleId = 40, ApplyToAll = true, Rights = [new UserRightItemDTO { FeatureId = 5, AccessRight = 1 }] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightRoleInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetRightsAsync_ParishNotValid_ReturnsUnprocessableEntity()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.InvalidParish };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 3, RoleId = 7, ParishId = 99 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightParishInvalid, result.StatusMessage);
            Assert.Equal("The Selected Parish Is Not Valid.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_ParishNotValid_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidParish);

            var result = await Service().SaveRightsAsync(new UserRightDTO { PortalId = (int)UserRightPortal.Parish, ParishId = 99, RoleId = 7, Rights = [new UserRightItemDTO { FeatureId = 16, AccessRight = 1 }] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightParishInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_ParishAdminWouldBeLowered_ReturnsConflict()
        {
            _repository.Outcome = Outcome(UserRightStatus.ParishAdminFloor);

            var result = await Service().SaveRightsAsync(new UserRightDTO { PortalId = (int)UserRightPortal.Parish, ParishId = 12, RoleId = 1, Rights = [new UserRightItemDTO { FeatureId = 16, AccessRight = 2 }] });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightParishAdminFloor, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_ParishDone_PassesTheParishToTheRepository()
        {
            var input = new UserRightDTO { PortalId = (int)UserRightPortal.Parish, ParishId = 12, RoleId = 7, Rights = [new UserRightItemDTO { FeatureId = 16, AccessRight = 1 }] };

            var result = await Service().SaveRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightsAsync_AcutisRole_ReturnsTheTreeWithoutADiocese()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Member Service", Features = [new UserRightFeatureResult { FeatureId = 5, Title = "User Details", Kind = 1, CanGrant = true, AccessRight = 2 }] };
            var query = new UserRightScopeDTO { PortalId = 1, RoleId = 37, DioceseId = 9 };

            var result = await Service().GetRightsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.Equal(1, tree.PortalId);
            Assert.Equal(37, tree.RoleId);
            Assert.Equal("Member Service", tree.RoleName);
            Assert.Null(tree.DioceseId);
            Assert.Same(_repository.Read.Features, tree.Features);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRightsAsync_DioceseRole_ReturnsTheDioceseAndItsName()
        {
            _repository.Read = new UserRightsReadResult { Result = 1, RoleName = "Admin", DioceseName = "Alpha" };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 2, RoleId = 1, DioceseId = 9 });

            var tree = Assert.IsType<UserRightsResult>(result.ResultData);
            Assert.Equal(9, tree.DioceseId);
            Assert.Equal("Alpha", tree.DioceseName);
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
        public async Task GetRightsAsync_DioceseNotValid_ReturnsUnprocessableEntity()
        {
            _repository.Read = new UserRightsReadResult { Result = (int)UserRightStatus.InvalidDiocese };

            var result = await Service().GetRightsAsync(new UserRightScopeDTO { PortalId = 2, RoleId = 1, DioceseId = 99 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightDioceseInvalid, result.StatusMessage);
            Assert.Equal("The Selected Diocese Is Not Valid.", result.StatusMessage);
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
        public async Task SaveRightsAsync_RoleOfAnotherPortal_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidRole);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightRoleInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveRightsAsync_DioceseNotValid_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(UserRightStatus.InvalidDiocese);

            var result = await Service().SaveRightsAsync(Save());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RightDioceseInvalid, result.StatusMessage);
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
                ParishAcutisMessages.RightRoleInvalid, ParishAcutisMessages.RightDioceseInvalid, ParishAcutisMessages.RightFeatureInvalid, ParishAcutisMessages.RightAccessInvalid,
                ParishAcutisMessages.RightOwnAccess, ParishAcutisMessages.RightAdminFloor, ParishAcutisMessages.RightPortalInvalid, ParishAcutisMessages.RightDioceseValueInvalid,
                ParishAcutisMessages.RightDioceseRequired, ParishAcutisMessages.RightFeatureRequired, ParishAcutisMessages.RightsRequired, ParishAcutisMessages.RightsTooMany,
                ParishAcutisMessages.RightsDuplicate, ParishAcutisMessages.RightsItemMissing, ParishAcutisMessages.NewPasswordSameAsCurrent,
                ParishAcutisMessages.RightParishValueInvalid, ParishAcutisMessages.RightParishRequired, ParishAcutisMessages.RightParishInvalid, ParishAcutisMessages.RightParishAdminFloor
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
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRightDioceseListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRightsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRightParishListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveRightsAsync(null!));
        }
    }
}
