namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationService"/>: sign-in, session, access check and password change of the one-role ParishAcutis
    /// account, with the exact status code and message of every outcome.
    /// </summary>
    public class AuthenticationServiceTests
    {
        private const string Password = "Corr3ct!Password";

        private readonly FakeAuthenticationRepository _repository = new() { AccountPassword = Password };
        private readonly FakeJwtTokenGenerator _tokens = new();
        private readonly FakeFileHandlerService _files = new();

        private AuthenticationService Service(UserContextData? user = null)
        {
            return new AuthenticationService(_repository, _tokens, _files, user ?? TestUsers.SignedIn(), NullLogger<AuthenticationService>.Instance);
        }

        private static AccountLookupResult Account(bool isActive = true, bool isLocked = false, int roleId = 1)
        {
            return new AccountLookupResult
            {
                Account = new AccountCredentialResult { UserId = 7, Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = roleId, RoleName = "Admin", IsActive = isActive, IsLocked = isLocked },
                Menu = [new MenuFeatureResult { FeatureId = 3, Title = "Diocese", RoutePath = "/dioceses", AccessRight = 1 }]
            };
        }

        [Fact]
        public async Task SignInAsync_UnknownEmail_ReturnsUnAuthorizedWithSignInFailed()
        {
            var result = await Service().SignInAsync(new SignInDTO { Email = "nobody@example.org", Password = Password });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_ReturnsTheSameMessageAsAnUnknownEmail()
        {
            _repository.Lookup = Account();

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_AccountWithoutPassword_ReturnsUnAuthorized()
        {
            _repository.Lookup = Account();
            _repository.AccountPassword = null;

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_DisabledAccount_ReturnsForbiddenWithAccountDisabled()
        {
            _repository.Lookup = Account(isActive: false);

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.AccountDisabled, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_LockedAccount_ReturnsForbiddenWithAccountLocked()
        {
            _repository.Lookup = Account(isLocked: true);

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.AccountLocked, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_DisabledAndLockedAccountWithWrongPassword_DoesNotRevealTheState()
        {
            _repository.Lookup = Account(isActive: false, isLocked: true);

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_ValidCredentials_ReturnsTokenSingleRoleAndMenuWithoutThePasswordCheck()
        {
            _repository.Lookup = Account(roleId: 5);

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = " user@example.org ", Password = Password });

            Assert.Equal(Password, _repository.SignInPassword);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal("token", data.Token);
            Assert.Equal(DateTime.UnixEpoch, data.ExpiresAt);
            Assert.IsNotType<AccountCredentialResult>(data.User);
            var role = Assert.Single(data.Roles);
            Assert.Equal(5, role.RoleId);
            Assert.Equal("Admin", role.RoleName);
            var menu = Assert.Single(data.Menu);
            Assert.Equal("Diocese", menu.Title);
            Assert.Same(data.User, _tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_ValidCredentials_RecordsTheLoginOfTheUserWithTheClientAddressAndBrowser()
        {
            _repository.Lookup = Account();
            var client = new SignInClientDTO { IpAddress = "203.0.113.9", Browser = "Mozilla/5.0 Test" };

            await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password }, client);

            var (userId, recordedClient) = Assert.Single(_repository.RecordedLogins);
            Assert.Equal(7, userId);
            Assert.Same(client, recordedClient);
        }

        [Fact]
        public async Task SignInAsync_ValidCredentialsWithoutClientInformation_RecordsTheLoginWithoutIt()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var (_, recordedClient) = Assert.Single(_repository.RecordedLogins);
            Assert.Null(recordedClient);
        }

        [Fact]
        public async Task SignInAsync_RecordingTheLoginFails_StillSignsTheUserIn()
        {
            _repository.Lookup = Account();
            _repository.RecordLoginThrows = true;

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password }, new SignInClientDTO { IpAddress = "203.0.113.9" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SignedInSuccessfully, result.StatusMessage);
            Assert.IsType<SignInResult>(result.ResultData);
            Assert.Empty(_repository.RecordedLogins);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_RecordsNoLogin()
        {
            _repository.Lookup = Account();

            await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" }, new SignInClientDTO { IpAddress = "203.0.113.9" });

            Assert.Empty(_repository.RecordedLogins);
        }

        [Fact]
        public async Task SignInAsync_DisabledAndLockedAccounts_RecordNoLogin()
        {
            _repository.Lookup = Account(isActive: false);
            await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password }, new SignInClientDTO { IpAddress = "203.0.113.9" });
            _repository.Lookup = Account(isLocked: true);
            await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password }, new SignInClientDTO { IpAddress = "203.0.113.9" });

            Assert.Empty(_repository.RecordedLogins);
        }

        [Fact]
        public async Task SignInAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSessionAsync_ActiveAccount_ReturnsTheSessionWithExactlyTheRoleOfTheAccount()
        {
            _repository.Lookup = Account(roleId: 5);

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var data = Assert.IsType<SessionResult>(result.ResultData);
            var role = Assert.Single(data.Roles);
            Assert.Equal(5, role.RoleId);
            Assert.Equal("Admin", role.RoleName);
            Assert.Equal(5, data.User.RoleId);
            Assert.Equal(7, data.User.UserId);
            Assert.IsNotType<AccountCredentialResult>(data.User);
            Assert.Single(data.Menu);
            Assert.Equal(1, _repository.AccountByIdCalls);
        }

        [Fact]
        public async Task GetSessionAsync_NoUser_ReturnsUnAuthorizedWithoutReadingTheRepository()
        {
            var result = await Service(TestUsers.Anonymous()).GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.AccountByIdCalls);
        }

        [Fact]
        public async Task GetSessionAsync_AccountNotFound_ReturnsUnAuthorized()
        {
            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        [InlineData(false, true)]
        public async Task GetSessionAsync_DisabledOrLockedAccount_ReturnsUnAuthorized(bool isActive, bool isLocked)
        {
            _repository.Lookup = Account(isActive, isLocked);

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetSessionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, false, ErrorCodes.Success)]
        [InlineData(1, true, ErrorCodes.Success)]
        [InlineData(2, false, ErrorCodes.Success)]
        [InlineData(2, true, ErrorCodes.Forbidden)]
        [InlineData(0, false, ErrorCodes.Forbidden)]
        public async Task CheckFeatureAccessAsync_Right_AllowsOrForbids(int accessRight, bool requiresWrite, int expected)
        {
            _repository.AccessRight = accessRight;

            var result = await Service().CheckFeatureAccessAsync(ParishAcutisFeature.Parish, requiresWrite);

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(expected == ErrorCodes.Success ? ErrorMessages.Success : ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal((int)ParishAcutisFeature.Parish, _repository.RequestedFeatureId);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).CheckFeatureAccessAsync(ParishAcutisFeature.Parish, false);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckFeatureAccessAsync(ParishAcutisFeature.Parish, false);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task ChangePasswordAsync_WrongCurrentPassword_ReturnsUnprocessableEntity()
        {
            _repository.Lookup = Account();

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "Wrong!Passw0rd", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CurrentPasswordIncorrect, result.StatusMessage);
            Assert.Equal(Password, _repository.AccountPassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_AccountWithoutPassword_ReturnsUnprocessableEntity()
        {
            _repository.Lookup = Account();
            _repository.AccountPassword = null;

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CurrentPasswordIncorrect, result.StatusMessage);
        }

        [Fact]
        public async Task ChangePasswordAsync_NewPasswordEqualsTheCurrentOne_ReturnsUnprocessableEntityAndStoresNothing()
        {
            _repository.Lookup = Account();

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = Password, ConfirmPassword = Password });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.NewPasswordSameAsCurrent, result.StatusMessage);
            Assert.Equal("The New Password Must Be Different From The Current Password.", result.StatusMessage);
            Assert.Null(_repository.PasswordChange);
        }

        [Fact]
        public async Task ChangePasswordAsync_NewPasswordDiffersOnlyInLetterCase_IsAccepted()
        {
            _repository.Lookup = Account();

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = Password.ToUpperInvariant(), ConfirmPassword = Password.ToUpperInvariant() });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(Password.ToUpperInvariant(), _repository.AccountPassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_WrongCurrentPasswordThatEqualsTheNewOne_IsRefusedBeforeTheDatabaseIsAsked()
        {
            _repository.Lookup = Account();

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "Wrong!Passw0rd", NewPassword = "Wrong!Passw0rd", ConfirmPassword = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.NewPasswordSameAsCurrent, result.StatusMessage);
            Assert.Null(_repository.PasswordChange);
        }

        [Fact]
        public async Task ChangePasswordAsync_CorrectCurrentPassword_PassesBothPasswordsToTheDatabaseForTheSignedInUserOnly()
        {
            _repository.Lookup = Account();
            var input = new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" };

            var result = await Service().ChangePasswordAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.PasswordChanged, result.StatusMessage);
            Assert.Same(input, _repository.PasswordChange);
            Assert.Equal("N3w!Password", _repository.AccountPassword);
            Assert.Equal(1, _repository.AccountByIdCalls);
        }

        [Fact]
        public async Task ChangePasswordAsync_NoUser_ReturnsUnAuthorizedWithoutReadingTheRepository()
        {
            var result = await Service(TestUsers.Anonymous()).ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.AccountByIdCalls);
            Assert.Null(_repository.PasswordChange);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task ChangePasswordAsync_DisabledOrLockedAccount_ReturnsUnAuthorizedAndStoresNothing(bool isActive, bool isLocked)
        {
            _repository.Lookup = Account(isActive, isLocked);

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Null(_repository.PasswordChange);
        }

        [Fact]
        public async Task ChangePasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        private static UserProfileResult Profile(string? photo = null)
        {
            return new UserProfileResult { FirstName = "First", LastName = "Last", Email = "user@example.org", RoleName = "Admin", CellPhone = "5551234567", PhotoFileName = photo };
        }

        [Fact]
        public async Task GetProfileAsync_ActiveAccount_ReturnsTheProfileOfTheSignedInUser()
        {
            _repository.Lookup = Account();
            _repository.Profile = Profile();

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
            Assert.Equal(1, _repository.ProfileCalls);
        }

        [Fact]
        public async Task GetProfileAsync_NoUser_ReturnsUnAuthorizedWithoutReadingTheProfile()
        {
            _repository.Profile = Profile();

            var result = await Service(TestUsers.Anonymous()).GetProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.ProfileCalls);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public async Task GetProfileAsync_InactiveOrLockedAccount_ReturnsUnAuthorized(bool inactive, bool locked)
        {
            _repository.Lookup = Account(isActive: !inactive, isLocked: locked);
            _repository.Profile = Profile();

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.ProfileCalls);
        }

        [Fact]
        public async Task GetProfileAsync_NoProfileRow_ReturnsNotFound()
        {
            _repository.Lookup = Account();

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetProfileAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Lookup = Account();
            _repository.Throws = true;

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void UserProfileResult_Json_ShowsHasPhotoAndNeverTheFileName()
        {
            string json = System.Text.Json.JsonSerializer.Serialize(Profile("photo.png"));

            Assert.Contains("\"HasPhoto\":true", json, StringComparison.Ordinal);
            Assert.DoesNotContain("PhotoFileName", json, StringComparison.Ordinal);
            Assert.DoesNotContain("photo.png", json, StringComparison.Ordinal);
            Assert.DoesNotContain("assword", json, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("photo.png", "image/png")]
        [InlineData("photo.jpg", "image/jpeg")]
        public async Task GetMyPhotoAsync_PhotoStored_ReturnsTheFileWithItsContentType(string fileName, string contentType)
        {
            _repository.Lookup = Account();
            _repository.Profile = Profile(fileName);
            _files.Files[$"{UserFilePaths.PhotoFolder}/{fileName}"] = [1, 2, 3];

            var result = await Service().GetMyPhotoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(new byte[] { 1, 2, 3 }, file.Content);
        }

        [Fact]
        public async Task GetMyPhotoAsync_NoPhoto_ReturnsNotFound()
        {
            _repository.Lookup = Account();
            _repository.Profile = Profile();

            var result = await Service().GetMyPhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMyPhotoAsync_FileRecordedButMissing_ReturnsNotFound()
        {
            _repository.Lookup = Account();
            _repository.Profile = Profile("gone.png");

            var result = await Service().GetMyPhotoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMyPhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMyPhotoAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.ProfileCalls);
        }

        [Fact]
        public async Task GetMyPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Lookup = Account();
            _repository.Throws = true;

            var result = await Service().GetMyPhotoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SignInAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ChangePasswordAsync(null!));
            Assert.Equal(0, _repository.AccountByIdCalls);
            Assert.Null(_repository.PasswordChange);
        }
    }
}
