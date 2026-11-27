namespace CatholicConnect.Donor.Application.Tests.Services.Donor
{
    /// <summary>
    /// Tests for <see cref="DonorService"/>: every outcome of the donor procedure with its exact status and message (another organisation's
    /// donor is NotFound, a non-donor cannot be deleted or have its password set, the demote rules), the photo store and download, the lists
    /// and the exception paths.
    /// </summary>
    public class DonorServiceTests
    {
        private readonly FakeDonorRepository _repository = new();
        private readonly FakeFileHandler _files = new();
        private readonly FakeCfrSyncService _cfr = new();

        private DonorService Service()
        {
            return new DonorService(_repository, _files, _cfr, new UserContextData { UserId = 10, OrganizationId = 1104, RoleId = (int)DonorRole.Admin }, NullLogger<DonorService>.Instance);
        }

        private static DonorCreateDTO Form()
        {
            return new DonorCreateDTO { FirstName = "First", LastName = "Last", Email = "user@example.org", PhoneNumber = "5551234567", Password = "N3w!Password" };
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsIt()
        {
            var query = new DonorListQueryDTO { Search = "a" };

            var result = await Service().GetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<PagedResult<DonorListResult>>(result.ResultData).Items);
            Assert.Same(query, _repository.LastInput);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(new DonorListQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_Member_ReturnsTheProfile()
        {
            _repository.Profile = new DonorProfileResult { UserId = 5, ReferredBy = "-" };

            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(5, Assert.IsType<DonorProfileResult>(result.ResultData).UserId);
        }

        [Fact]
        public async Task GetByIdAsync_AnotherOrganizationsDonor_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(77);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetGroupsAsync_Page_ReturnsIt()
        {
            var result = await Service().GetGroupsAsync(new DonorQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<GroupListResult>>(result.ResultData);
        }

        [Fact]
        public async Task GetGroupsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetGroupsAsync(new DonorQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetGroupMembersAsync_GroupOfTheOrganization_ReturnsTheMembers()
        {
            _repository.Members = [new GroupMemberResult { Name = "Last, First", StatusName = "Joined" }];

            var result = await Service().GetGroupMembersAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<GroupMemberResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetGroupMembersAsync_GroupOfAnotherOrganization_ReturnsNotFound()
        {
            var result = await Service().GetGroupMembersAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetGroupMembersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetGroupMembersAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetRightsAsync_Page_ReturnsIt()
        {
            var result = await Service().GetRightsAsync(new DonorQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<DonorRightResult>>(result.ResultData);
        }

        [Fact]
        public async Task GetRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRightsAsync(new DonorQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetDateRangeAsync_Members_ReturnsTheRange()
        {
            _repository.DateRange = new ListDateRangeResult { DateFrom = new DateTime(2000, 12, 12, 0, 0, 0, DateTimeKind.Unspecified), DateTo = new DateTime(2024, 3, 9, 0, 0, 0, DateTimeKind.Unspecified) };

            var result = await Service().GetDateRangeAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var range = Assert.IsType<ListDateRangeResult>(result.ResultData);
            Assert.Equal(new DateTime(2000, 12, 12, 0, 0, 0, DateTimeKind.Unspecified), range.DateFrom);
            Assert.Equal(new DateTime(2024, 3, 9, 0, 0, 0, DateTimeKind.Unspecified), range.DateTo);
        }

        [Fact]
        public async Task GetDateRangeAsync_NoMember_ReturnsSuccessWithNullDates()
        {
            var result = await Service().GetDateRangeAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var range = Assert.IsType<ListDateRangeResult>(result.ResultData);
            Assert.Null(range.DateFrom);
            Assert.Null(range.DateTo);
        }

        [Fact]
        public async Task GetDateRangeAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDateRangeAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(DirectoryOutcome.Joined, ErrorCodes.Success, DonorMessages.DonorJoined)]
        [InlineData(DirectoryOutcome.Reactivated, ErrorCodes.Success, DonorMessages.DonorReactivated)]
        [InlineData(DirectoryOutcome.AlreadyMember, ErrorCodes.Conflict, DonorMessages.DonorAlreadyMember)]
        [InlineData(DirectoryOutcome.AccountUnavailable, ErrorCodes.UnprocessableEntity, DonorMessages.AccountUnavailable)]
        [InlineData(DirectoryOutcome.LookupInvalid, ErrorCodes.UnprocessableEntity, DonorMessages.LookupInvalid)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var form = Form();

            var result = await Service().CreateAsync(form);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(form, _repository.LastInput);
        }

        [Fact]
        public async Task CreateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CreateAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DirectoryOutcome.LookupInvalid, ErrorCodes.UnprocessableEntity, DonorMessages.LookupInvalid)]
        [InlineData(DirectoryOutcome.NotADonor, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateAsync(new DonorUpdateDTO { DonorId = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAsync(new DonorUpdateDTO { DonorId = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Success, DonorMessages.PasswordSet)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DirectoryOutcome.NotADonor, ErrorCodes.UnprocessableEntity, DonorMessages.PasswordNotSettable)]
        [InlineData(DirectoryOutcome.LookupInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SetPasswordAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().SetPasswordAsync(new DonorPasswordDTO { DonorId = 5, NewPassword = "N3w!Password" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SetPasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetPasswordAsync(new DonorPasswordDTO { DonorId = 5, NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Success, DonorMessages.PermissionUpdated)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DirectoryOutcome.NotPromotable, ErrorCodes.UnprocessableEntity, DonorMessages.NotPromotable)]
        [InlineData(DirectoryOutcome.NotDemotable, ErrorCodes.UnprocessableEntity, DonorMessages.NotDemotable)]
        [InlineData(DirectoryOutcome.CannotDemoteSelf, ErrorCodes.UnprocessableEntity, DonorMessages.CannotDemoteSelf)]
        [InlineData(DirectoryOutcome.EmailInUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ChangeRoleAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().ChangeRoleAsync(new DonorRoleDTO { DonorId = 5, RoleId = (int)DonorRole.Admin });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ChangeRoleAsync_PromotedToAdmin_SendsTheUserToCfr()
        {
            _repository.Outcome = (int)DirectoryOutcome.Done;

            var result = await Service().ChangeRoleAsync(new DonorRoleDTO { DonorId = 5, RoleId = (int)DonorRole.Admin });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([(1104, 5)], _cfr.SavedUsers);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, DonorRole.Donor)]
        [InlineData(DirectoryOutcome.NotFound, DonorRole.Admin)]
        [InlineData(DirectoryOutcome.NotPromotable, DonorRole.Admin)]
        public async Task ChangeRoleAsync_DemotedOrRefused_SendsNothingToCfr(DirectoryOutcome outcome, DonorRole role)
        {
            _repository.Outcome = (int)outcome;

            await Service().ChangeRoleAsync(new DonorRoleDTO { DonorId = 5, RoleId = (int)role });

            Assert.Empty(_cfr.SavedUsers);
        }

        [Fact]
        public async Task ChangeRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ChangeRoleAsync(new DonorRoleDTO { DonorId = 5, RoleId = (int)DonorRole.Admin });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveRightsAsync_Rows_ReturnsUpdated()
        {
            var input = new DonorAccessDTO { Items = [new DonorAccessItemDTO { UserId = 5, IsDmsAccess = false }] };

            var result = await Service().SaveRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
        }

        [Fact]
        public async Task SaveRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveRightsAsync(new DonorAccessDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DirectoryOutcome.NotADonor, ErrorCodes.UnprocessableEntity, DonorMessages.DonorNotDeletable)]
        [InlineData(DirectoryOutcome.Joined, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().DeleteAsync(5);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(5, _repository.LastInput);
        }

        [Fact]
        public async Task DeleteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadPhotoAsync_Saved_StoresAServerNameAndDeletesTheOldFile()
        {
            _files.Files[$"{DonorFilePaths.ProfilePhotoFolder}/old.jpg"] = [1];
            _repository.PreviousFileName = "old.jpg";

            var result = await Service().UploadPhotoAsync(new DonorPhotoDTO { DonorId = 5, File = TestFiles.Png("me.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Matches("^5_[0-9a-f]{32}\\.png$", _repository.SavedFileName);
            Assert.Equal([$"{DonorFilePaths.ProfilePhotoFolder}/old.jpg"], _files.Deleted);
        }

        [Fact]
        public async Task UploadPhotoAsync_AnotherOrganizationsDonor_ReturnsNotFoundAndDeletesTheNewFile()
        {
            _repository.Outcome = (int)DirectoryOutcome.NotFound;

            var result = await Service().UploadPhotoAsync(new DonorPhotoDTO { DonorId = 77, File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotoAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadPhotoAsync(new DonorPhotoDTO { DonorId = 5 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImageRequired, result.StatusMessage);
        }

        [Fact]
        public async Task UploadPhotoAsync_SaveThrows_ReturnsInternalServerError()
        {
            _files.SaveThrows = true;

            var result = await Service().UploadPhotoAsync(new DonorPhotoDTO { DonorId = 5, File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Null(_repository.SavedFileName);
        }

        [Fact]
        public async Task GetPhotoAsync_StoredFile_ReturnsItAsPng()
        {
            _files.Files[$"{DonorFilePaths.ProfilePhotoFolder}/5_a.png"] = [9];
            _repository.StoredFile = new StoredFileResult { FileName = "5_a.png" };

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorFilePaths.PngContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetPhotoAsync_LegacyNameWithoutFile_ReturnsNotFound()
        {
            _repository.StoredFile = new StoredFileResult { FileName = "legacy_1_1_2020.jpg" };

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPhotoAsync_NotAMember_ReturnsNotFound()
        {
            var result = await Service().GetPhotoAsync(77);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
