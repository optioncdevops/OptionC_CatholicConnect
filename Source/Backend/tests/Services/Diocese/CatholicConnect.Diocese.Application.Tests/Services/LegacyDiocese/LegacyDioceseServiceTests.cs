namespace CatholicConnect.Diocese.Application.Tests.Services.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseService"/>: the guard in front of every call to the legacy OptionC Diocese API, with the status code
    /// and message of every outcome, in the order the rules apply.
    /// </summary>
    public class LegacyDioceseServiceTests
    {
        private readonly FakeFeatureAccessService _access = new();

        private readonly LegacyDioceseApiSetting _setting = new()
        {
            BaseUrl = "http://legacy.test",
            SigningKey = "a-development-test-key-of-at-least-32-bytes"
        };

        private readonly FakeLegacySyncService _sync = new();

        private FakeLegacyDioceseRepository? _repository;

        private LegacyDioceseService Service(UserContextData? user = null)
        {
            var context = user ?? TestUsers.SignedIn();
            _repository = new FakeLegacyDioceseRepository(context);
            _repository.Links[1] = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = 900 };
            return new LegacyDioceseService(_access, _repository, _sync, Options.Create(_setting), context, NullLogger<LegacyDioceseService>.Instance);
        }

        private static LegacyForwardDTO Call(string controller, string action)
        {
            return new LegacyForwardDTO { LegacyController = controller, LegacyAction = action };
        }

        [Fact]
        public async Task GetForwardAccessAsync_AllowedReadOfALinkedDiocese_ReturnsThePathAndTheLink()
        {
            var result = await Service().GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
            var target = Assert.IsType<LegacyForwardResult>(result.ResultData);
            Assert.Equal("/api/v1/CatholicSchool/GetList", target.LegacyPath);
            Assert.Equal("CatholicSchool/GetList", target.Endpoint);
            Assert.Equal(6, target.Link.LegacyDioceseId);
            Assert.Equal(900, target.Link.LegacySiteLoginId);
            Assert.Equal(DioceseFeature.CatholicSchools, _access.LastFeature);
            Assert.False(_access.LastRequiresWrite);
            Assert.Equal(1, _repository!.LastDioceseId);
            Assert.Equal(1, _repository.Calls);
        }

        [Theory]
        [InlineData(55, 1)]
        [InlineData(56, 7)]
        [InlineData(57, 2)]
        public async Task GetForwardAccessAsync_AnyAccountOfALinkedDiocese_GetsTheLegacyDioceseOfItsDiocese(int userId, int roleId)
        {
            var result = await Service(new UserContextData { UserId = userId, DioceseId = 1, RoleId = roleId }).GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var target = Assert.IsType<LegacyForwardResult>(result.ResultData);
            Assert.Equal(6, target.Link.LegacyDioceseId);
            Assert.Equal(900, target.Link.LegacySiteLoginId);
        }

        [Fact]
        public async Task GetForwardAccessAsync_NamesInAnotherCase_AreAllowed()
        {
            var result = await Service().GetForwardAccessAsync(Call("catholicschool", "getlist"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData("SchoolGroup", "InsertSchoolGroup", "POST", DioceseFeature.SchoolGroups)]
        [InlineData("Training", "DeleteEvent", "DELETE", DioceseFeature.Training)]
        [InlineData("DataRequest", "InsertCategory", "POST", DioceseFeature.DataRequest)]
        [InlineData("Notifications", "CancelNotification", "POST", DioceseFeature.Notification)]
        public async Task GetForwardAccessAsync_AChange_AsksForTheWriteRightOfItsFeature(string controller, string action, string method, DioceseFeature feature)
        {
            var result = await Service().GetForwardAccessAsync(Call(controller, action), new HttpMethod(method));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(feature, _access.LastFeature);
            Assert.True(_access.LastRequiresWrite);
        }

        [Fact]
        public async Task GetForwardAccessAsync_NoUser_ReturnsUnAuthorizedWithoutCheckingRights()
        {
            var result = await Service(TestUsers.Anonymous()).GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _access.Checks);
        }

        [Theory]
        [InlineData("Auth", "Login")]
        [InlineData("UserRight", "SaveUserRights")]
        [InlineData("Parish", "SaveParish")]
        [InlineData("Personnel", "GetPersonnelList")]
        [InlineData("ReligiousEdSchool", "GetList")]
        [InlineData("Reports", "GetReligiousEdEnrollmentByGradeGenderData")]
        [InlineData("Dashboard", "Saint")]
        [InlineData("CatholicSchool", "Unknown")]
        [InlineData("Scholarship", "GetStudentListPage")]
        [InlineData("DataRequest", "GetCategoryListByID")]
        [InlineData("Reports", "ExportTerraNovaUserData")]
        [InlineData("Reports", "GetNysRegentsReportPage")]
        public async Task GetForwardAccessAsync_EndpointNotAllowed_ReturnsNotFoundWithoutCheckingRights(string controller, string action)
        {
            var result = await Service().GetForwardAccessAsync(Call(controller, action), HttpMethod.Get);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyEndpointNotAvailable, result.StatusMessage);
            Assert.Equal(0, _access.Checks);
            Assert.Equal(0, _repository!.Calls);
        }

        [Fact]
        public async Task GetForwardAccessAsync_WrongMethodForAnAllowedEndpoint_ReturnsNotFound()
        {
            var result = await Service().GetForwardAccessAsync(Call("Training", "DeleteEvent"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(0, _access.Checks);
        }

        [Fact]
        public async Task GetForwardAccessAsync_RightRefused_ReturnsTheRefusalUnchanged()
        {
            _access.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Service().GetForwardAccessAsync(Call("SchoolGroup", "InsertSchoolGroup"), HttpMethod.Post);

            Assert.Same(_access.Answer, result);
            Assert.Equal(DioceseFeature.SchoolGroups, _access.LastFeature);
            Assert.Equal(0, _repository!.Calls);
        }

        [Fact]
        public async Task GetForwardAccessAsync_LegacyApiNotConfigured_ReturnsInternalServerError()
        {
            _setting.SigningKey = string.Empty;

            var result = await Service().GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(0, _repository!.Calls);
        }

        [Fact]
        public async Task GetForwardAccessAsync_LegacyApiWithoutAddress_ReturnsInternalServerError()
        {
            _setting.BaseUrl = string.Empty;

            var result = await Service().GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _repository!.Calls);
        }

        [Fact]
        public async Task GetForwardAccessAsync_DioceseNotLinked_ReturnsConflict()
        {
            var result = await Service(new UserContextData { UserId = 7, DioceseId = 2, RoleId = 1 }).GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyDioceseNotLinked, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(2, _repository!.LastDioceseId);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetForwardAccessAsync_LinkWithoutLegacyDiocese_ReturnsConflict(int legacyDioceseId)
        {
            var service = Service();
            _repository!.Links[1] = new LegacyDioceseLinkResult { LegacyDioceseId = legacyDioceseId, LegacySiteLoginId = 900 };

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyDioceseNotLinked, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_sync.Calls);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public async Task GetForwardAccessAsync_AccountWithoutLoginAndNoSyncDue_ReturnsConflictForTheAccount(int? siteLoginId)
        {
            var service = Service();
            _repository!.Links[1] = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = siteLoginId };

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyUserNotLinked, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetForwardAccessAsync_LoginInUseAndNoSyncDue_DoesNotCallTheSync()
        {
            var result = await Service().GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task GetForwardAccessAsync_UserSyncDue_ActsAsTheLoginTheSyncAnswered()
        {
            var service = Service();
            _repository!.Links[1] = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = null, UserSyncDue = true };

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var target = Assert.IsType<LegacyForwardResult>(result.ResultData);
            Assert.Equal(950, target.Link.LegacySiteLoginId);
            Assert.Equal("SyncUserAsync:7", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task GetForwardAccessAsync_UserSyncDueAndSyncFails_KeepsTheLoginInUse()
        {
            var service = Service();
            _sync.UserSiteLoginId = null;
            _repository!.Links[1] = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = 900, UserSyncDue = true };

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(900, Assert.IsType<LegacyForwardResult>(result.ResultData).Link.LegacySiteLoginId);
        }

        [Fact]
        public async Task GetForwardAccessAsync_UserSyncDueAndRefused_ReturnsConflictEvenWithAnOldLogin()
        {
            var service = Service();
            _sync.UserSiteLoginId = 0;
            _repository!.Links[1] = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = 900, UserSyncDue = true };

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyUserNotLinked, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal("SyncUserAsync:7", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task GetForwardAccessAsync_UserSyncDueAndNoLoginAtAll_ReturnsConflictForTheAccount()
        {
            var service = Service();
            _sync.UserSiteLoginId = null;
            _repository!.Links[1] = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = null, UserSyncDue = true };

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyUserNotLinked, result.StatusMessage);
            Assert.Equal("Your Account Could Not Be Linked To The School System. Please Try Again Later.", result.StatusMessage);
        }

        [Fact]
        public async Task GetForwardAccessAsync_LoginInUse_NeverDisablesOtherLoginsInTheRequest()
        {
            var result = await Service().GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.DoesNotContain("DisableRemovedUsersAsync", _sync.Calls);
        }

        [Fact]
        public async Task GetForwardAccessAsync_LinkReadThrows_ReturnsInternalServerError()
        {
            var service = Service();
            _repository!.Throws = true;

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetForwardAccessAsync_RightsCheckThrows_ReturnsInternalServerError()
        {
            var user = TestUsers.SignedIn();
            var service = new LegacyDioceseService(new ThrowingFeatureAccessService(), new FakeLegacyDioceseRepository(user), _sync, Options.Create(_setting), user, NullLogger<LegacyDioceseService>.Instance);

            var result = await service.GetForwardAccessAsync(Call("CatholicSchool", "GetList"), HttpMethod.Get);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetForwardAccessAsync_NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetForwardAccessAsync(null!, HttpMethod.Get));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetForwardAccessAsync(Call("CatholicSchool", "GetList"), null!));
        }
    }

    /// <summary>
    /// Hand-written fake of IAuthenticationService whose rights check throws, for the error path of the legacy guard.
    /// </summary>
    public sealed class ThrowingFeatureAccessService: IAuthenticationService
    {
        /// <summary>Not used.</summary>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            throw new NotSupportedException();
        }

        /// <summary>Throws, as a failing database would.</summary>
        /// <param name="feature">The feature.</param>
        /// <param name="requiresWrite">Whether write is required.</param>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> CheckFeatureAccessAsync(DioceseFeature feature, bool requiresWrite)
        {
            throw new InvalidOperationException("database down");
        }

        /// <summary>Not used.</summary>
        /// <param name="input">The sign-in.</param>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used.</summary>
        /// <param name="input">The role switch.</param>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used.</summary>
        /// <param name="input">The password change.</param>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used.</summary>
        /// <param name="input">The transfer.</param>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> ConsumeLoginTransferAsync(ConsumeLoginTransferDTO input)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used.</summary>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> SignOutAsync()
        {
            throw new NotSupportedException();
        }
    }
}
