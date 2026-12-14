namespace CatholicConnect.Parish.Application.Tests.Services.ParishProfile
{
    /// <summary>
    /// Tests for <see cref="ParishProfileService"/>: every outcome of the profile, options, logo, pastors and update operations with its exact status code and
    /// message, the logo stored under a server name and the previous one removed, the unauthenticated refusal and the exception path.
    /// </summary>
    public class ParishProfileServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeParishProfileRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly FakeLegacySyncQueueService _sync = new();

        private ParishProfileService Service(UserContextData? user = null)
        {
            return new ParishProfileService(_repository, _files, user ?? TestUsers.SignedIn(), _sync, NullLogger<ParishProfileService>.Instance);
        }

        private static FormFile Logo(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "logo", name);
        }

        private static ParishProfileSaveResult Outcome(ParishSaveStatus status, string? previous = null)
        {
            return new ParishProfileSaveResult { Result = (int)status, PreviousLogoFileName = previous };
        }

        [Fact]
        public async Task GetProfileAsync_Found_ReturnsSuccessWithTheProfile()
        {
            _repository.Profile = new ParishProfileDetailResult { Parish = new ParishProfileResult { Id = 12, Name = "St. Mary" } };

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
        }

        /// <summary>A parishioner of role 10 gets the profile without the internal Notes; a staff role gets them.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetProfileAsync_Member_BlanksTheNotes()
        {
            _repository.Profile = new ParishProfileDetailResult { Parish = new ParishProfileResult { Id = 12, Name = "St. Mary", Notes = "Internal note" } };
            var staff = Assert.IsType<ParishProfileDetailResult>((await Service().GetProfileAsync()).ResultData);
            Assert.Equal("Internal note", staff.Parish.Notes);

            var member = new UserContextData { UserId = 8, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
            var result = await Service(member).GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var profile = Assert.IsType<ParishProfileDetailResult>(result.ResultData);
            Assert.Null(profile.Parish.Notes);
            Assert.Equal("St. Mary", profile.Parish.Name);
        }

        /// <summary>The office timings (script 863) reach every role unchanged: they are public opening hours, not internal like the Notes.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetProfileAsync_OfficeTimings_ArePassedToEveryRole()
        {
            var timing = new OfficeTimingResult { DayId = 1, DayName = "Monday", OpensAt = new TimeSpan(9, 0, 0), ClosesAt = new TimeSpan(12, 30, 0) };
            _repository.Profile = new ParishProfileDetailResult { Parish = new ParishProfileResult { Id = 12, Name = "St. Mary" }, OfficeTimings = [timing] };
            var member = new UserContextData { UserId = 8, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).GetProfileAsync();

            var profile = Assert.IsType<ParishProfileDetailResult>(result.ResultData);
            Assert.Same(timing, Assert.Single(profile.OfficeTimings));
        }

        /// <summary>The mass schedule, the ministries and the staff directory (script 865) reach every role unchanged: they are the public parts of the parish page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetProfileAsync_MassMinistriesAndStaff_ArePassedToEveryRole()
        {
            var mass = new ParishProfileMassResult { Id = 3, TypeId = 1, TypeName = "Regular", Days = "Sunday", StartsAt = new TimeSpan(7, 0, 0), PlaceName = "Church", LanguageName = "English" };
            var ministry = new ParishProfileMinistryResult { Id = 5, Name = "Legion of Mary", Kind = 1 };
            var staff = new ParishProfileStaffResult { Id = 9, Name = "Anna Joseph", Designation = "Secretary", Email = "office@example.org" };
            _repository.Profile = new ParishProfileDetailResult { Parish = new ParishProfileResult { Id = 12, Name = "St. Mary" }, MassSchedule = [mass], Ministries = [ministry], Staff = [staff] };
            var member = new UserContextData { UserId = 8, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).GetProfileAsync();

            var profile = Assert.IsType<ParishProfileDetailResult>(result.ResultData);
            Assert.Same(mass, Assert.Single(profile.MassSchedule));
            Assert.Same(ministry, Assert.Single(profile.Ministries));
            Assert.Same(staff, Assert.Single(profile.Staff));
        }

        /// <summary>The pastor message (script 868) reaches every role unchanged, a member included: the Parish page shows it without the Pastor Message right.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetProfileAsync_PastorMessage_IsPassedToEveryRole()
        {
            var message = new PastorMessageResult { Message = "Welcome to our parish.", ChangedAt = new DateTime(2026, 12, 11, 5, 0, 0, DateTimeKind.Utc) };
            _repository.Profile = new ParishProfileDetailResult { Parish = new ParishProfileResult { Id = 12, Name = "St. Mary" }, PastorMessage = message };
            var member = new UserContextData { UserId = 8, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).GetProfileAsync();

            var profile = Assert.IsType<ParishProfileDetailResult>(result.ResultData);
            Assert.Same(message, profile.PastorMessage);
        }

        [Fact]
        public async Task GetProfileAsync_ParishGone_ReturnsNotFound()
        {
            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetProfileAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetProfileAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("stored.png", "image/png")]
        [InlineData("stored.jpeg", "image/jpeg")]
        public async Task GetLogoAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.LogoFileName = storedName;
            _files.Files[$"{ParishFilePaths.LogoFolder}/{storedName}"] = _png;

            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Fact]
        public async Task GetLogoAsync_NoLogoOrMissingFile_ReturnsNotFound()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetLogoAsync()).StatusCode);
            _repository.LogoFileName = "missing.png";
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetLogoAsync()).StatusCode);
        }

        [Fact]
        public async Task GetLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetLogoAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetPastorsAsync_Clergy_ReturnsSuccess()
        {
            _repository.Pastors = [new ParishClergyResult { UserId = 10, Name = "Fr. John", RoleId = 6, RoleName = "Pastor" }];

            var result = await Service().GetPastorsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Pastors, result.ResultData);
        }

        [Fact]
        public async Task GetPastorsAsync_ParishPriestAndPastor_ReturnsBothWithTheirFlag()
        {
            _repository.Pastors =
            [
                new ParishClergyResult { UserId = 10, Name = "Fr. John", RoleId = 6, RoleName = "Parish Priest", IsParishPriest = true },
                new ParishClergyResult { UserId = 11, Name = "Fr. Paul", RoleId = 6, RoleName = "Pastor" }
            ];

            var result = await Service().GetPastorsAsync();

            var clergy = Assert.IsType<List<ParishClergyResult>>(result.ResultData);
            Assert.Equal([true, false], clergy.Select(member => member.IsParishPriest));
            Assert.Equal(["Parish Priest", "Pastor"], clergy.Select(member => member.RoleName));
        }

        [Fact]
        public async Task GetPastorsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetPastorsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetPastorsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPastorsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetClusterAsync_InACluster_ReturnsTheCard()
        {
            _repository.Cluster = new ParishClusterDetailResult
            {
                Cluster = new ParishClusterResult { Id = 2, Name = "North Cluster", MainParishId = 1, MainParishName = "St. Mary" },
                Parishes = [new ParishClusterParishResult { ParishId = 1, ParishName = "St. Mary", IsMainParish = true }, new ParishClusterParishResult { ParishId = 3, ParishName = "St. Paul" }],
                Clergy = [new ParishClusterClergyResult { UserId = 10, Name = "Fr. John", RoleId = 6, RoleName = "Parish Priest" }]
            };

            var result = await Service().GetClusterAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Cluster, result.ResultData);
        }

        [Fact]
        public async Task GetClusterAsync_InNoCluster_ReturnsSuccessWithoutACluster()
        {
            var result = await Service().GetClusterAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(Assert.IsType<ParishClusterDetailResult>(result.ResultData).Cluster);
        }

        [Fact]
        public async Task GetClusterAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetClusterAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetClusterAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetClusterAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetPastorHistoryAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            _repository.History = new PagedResult<PastorHistoryResult> { Items = [new PastorHistoryResult { Id = 3, UserId = 10, Name = "Fr. John", RoleName = "Pastor", DateFrom = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) }], TotalCount = 1, PageNumber = 1, PageSize = 10 };
            var query = new PastorHistoryQueryDTO { PageNumber = 1, PageSize = 10, SortBy = "dateFrom", SortDescending = true };

            var result = await Service().GetPastorHistoryAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.History, result.ResultData);
            Assert.Same(query, _repository.ReceivedHistoryQuery);
        }

        [Fact]
        public async Task GetPastorHistoryAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetPastorHistoryAsync(new PastorHistoryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPastorHistoryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPastorHistoryAsync(new PastorHistoryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateParishAsync_WithoutALogo_ReturnsSuccessAndKeepsTheCurrentOne()
        {
            var input = new ParishProfileUpdateDTO { Name = "St. Mary" };

            var result = await Service().UpdateParishAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedInput);
            Assert.Null(_repository.ReceivedLogoFileName);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
            Assert.Equal("EnqueueAsync:Parish:12", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task UpdateParishAsync_QueueFails_KeepsTheSuccessAnswer()
        {
            _sync.Result = false;

            var result = await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateParishAsync_WithANewLogo_StoresItUnderAServerNameAndRemovesThePrevious()
        {
            _repository.Outcome = Outcome(ParishSaveStatus.Done, "old.png");
            _files.Files[$"{ParishFilePaths.LogoFolder}/old.png"] = _png;

            var result = await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", Logo = Logo("Our Logo.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.NotNull(_repository.ReceivedLogoFileName);
            Assert.EndsWith(".png", _repository.ReceivedLogoFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("Our Logo", _repository.ReceivedLogoFileName, StringComparison.Ordinal);
            Assert.Equal([$"{ParishFilePaths.LogoFolder}/old.png"], _files.Deleted);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task UpdateParishAsync_RemoveLogo_RemovesThePreviousFile()
        {
            _repository.Outcome = Outcome(ParishSaveStatus.Done, "old.png");
            _files.Files[$"{ParishFilePaths.LogoFolder}/old.png"] = _png;

            var result = await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", RemoveLogo = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Theory]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.NotFound, "No record found.")]
        [InlineData(ParishSaveStatus.EmailExists, ErrorCodes.Conflict, "A Parish Or Mission Parish With This Email Already Exists.")]
        [InlineData(ParishSaveStatus.VicariateInvalid, ErrorCodes.UnprocessableEntity, "The Selected Deanery Is Not Valid For This Diocese.")]
        [InlineData(ParishSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, "The Selected State Does Not Belong To The Country.")]
        [InlineData(ParishSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, "State Is Required For The Selected Country.")]
        [InlineData(ParishSaveStatus.ClergyInvalid, ErrorCodes.UnprocessableEntity, "The Selected Parish Priest, Pastors, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish.")]
        [InlineData(ParishSaveStatus.ClergyInTwoLists, ErrorCodes.UnprocessableEntity, "A Priest Can Be Chosen Only Once.")]
        [InlineData(ParishSaveStatus.ParishPriestInClergy, ErrorCodes.UnprocessableEntity, "The Parish Priest Cannot Also Be A Pastor, Associate Pastor Or Assistant Pastor.")]
        public async Task UpdateParishAsync_Refused_ReturnsTheStatusAndRemovesTheNewLogo(ParishSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", Logo = Logo("logo.png") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task UpdateParishAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = new ParishProfileSaveResult { Result = -50 };

            var result = await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateParishAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", Logo = Logo("logo.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateParishAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewLogo()
        {
            _repository.Throws = true;

            var result = await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", Logo = Logo("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateParishAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.Outcome = Outcome(ParishSaveStatus.Done, "old.png");
            _files.DeleteThrows = true;

            var result = await Service().UpdateParishAsync(new ParishProfileUpdateDTO { Name = "St. Mary", RemoveLogo = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }
    }
}
