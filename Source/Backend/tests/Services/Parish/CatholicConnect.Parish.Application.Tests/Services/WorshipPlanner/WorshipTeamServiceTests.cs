namespace CatholicConnect.Parish.Application.Tests.Services.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipTeamService"/>: every method passes the scope the controller fixed (null for the parish-level teams, a service otherwise) to
    /// the repository unchanged; the teams, the form lists and the users (with or without a sign-in role); one team found or not (NotFound without a database
    /// call for a non-positive id); the add Created with the new id, the update and delete outcomes; every refused outcome mapped by MapRefusal (404 NotFound;
    /// 409 name exists or team in use; 422 member not an active user or role not a worship role; a failed save otherwise); the unauthenticated refusal without
    /// a database call; the logged exception paths with the context's parish and user; the null inputs and the repository that takes the user and the parish
    /// from the context.
    /// </summary>
    public class WorshipTeamServiceTests
    {
        private readonly FakeWorshipTeamRepository _repository = new();
        private readonly MessageLogger<WorshipTeamService> _logger = new();

        /// <summary>Gets every refused outcome of Parish.usp_WorshipTeam_Manage with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.WorshipTeamExists },
            { WorshipPlannerSaveStatus.InUse, ErrorCodes.Conflict, ParishMessages.WorshipTeamInUse },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipTeamMemberInvalid },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipTeamRoleInvalid },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Gets the refusals the procedure gives a save of the form: not found, the name exists, a member or a role is not valid.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> SaveRefusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.WorshipTeamExists },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipTeamMemberInvalid },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipTeamRoleInvalid }
        };

        /// <summary>Gets the scopes a controller may pass: the parish-level teams (null), the 0 of a request without a service, a service.</summary>
        public static TheoryData<int?> Scopes { get; } = [null, 0, 5];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private WorshipTeamService Service(UserContextData? user = null)
        {
            return new WorshipTeamService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static WorshipTeamDTO Form()
        {
            return new WorshipTeamDTO { Name = "Choir", Members = [new WorshipTeamMemberDTO { UserId = 21, RoleId = 2, IsActive = true }] };
        }

        /// <summary>Every method passes the scope to the repository unchanged.</summary>
        /// <param name="scope">The scope.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Scopes))]
        public async Task EveryMethod_Scope_IsPassedUnchanged(int? scope)
        {
            var service = Service();

            await service.GetTeamsAsync(scope);
            await service.GetTeamAsync(scope, 4);
            await service.GetOptionsAsync(scope);
            await service.GetUsersAsync(scope, 1);
            await service.AddTeamAsync(scope, Form());
            await service.UpdateTeamAsync(scope, new WorshipTeamUpdateDTO { Id = 4, Name = "Choir" });
            await service.DeleteTeamAsync(scope, 4);

            Assert.Equal(7, _repository.Scopes.Count);
            Assert.All(_repository.Scopes, received => Assert.Equal(scope, received));
            Assert.Equal(
                [
                    nameof(IWorshipTeamRepository.GetListAsync), nameof(IWorshipTeamRepository.GetByIdAsync), nameof(IWorshipTeamRepository.GetOptionsAsync),
                    nameof(IWorshipTeamRepository.GetUsersAsync), nameof(IWorshipTeamRepository.AddAsync), nameof(IWorshipTeamRepository.UpdateAsync),
                    nameof(IWorshipTeamRepository.DeleteAsync)
                ],
                _repository.Calls);
        }

        /// <summary>The teams read answers the teams of the scope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetTeamsAsync_Scope_ReturnsSuccessWithTheTeams()
        {
            var result = await Service().GetTeamsAsync(null);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Teams, result.ResultData);
        }

        /// <summary>The read answers the team with its members, or NotFound when it is not a team of the parish in the scope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetTeamAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var team = _repository.Team;
            var found = await Service().GetTeamAsync(5, 4);
            _repository.Team = null;
            var missing = await Service().GetTeamAsync(5, 4);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(team, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        /// <summary>The options read answers the worship roles and the sign-in roles.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_Scope_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetOptionsAsync(null);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        /// <summary>The users read passes the sign-in role (or none) on and answers the users.</summary>
        /// <param name="roleId">The sign-in role, or null.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(null)]
        [InlineData(1)]
        public async Task GetUsersAsync_Role_ReturnsSuccessWithTheUsers(int? roleId)
        {
            var result = await Service().GetUsersAsync(null, roleId);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Users, result.ResultData);
            Assert.Equal(roleId, _repository.ReceivedRoleId);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the read and the delete.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetAndDelete_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetTeamAsync(null, id), await service.DeleteTeamAsync(5, id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved team answers Created with "Saved Successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddTeamAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = 41 };
            var input = Form();

            var result = await Service().AddTeamAsync(5, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([5], _repository.Scopes);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier and without a log.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddTeamAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().AddTeamAsync(null, Form());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>The refusals a save of the form meets answer 404, 409 or 422 with the team texts, for the add and the update.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(SaveRefusals))]
        public async Task Saves_BusinessRefusal_ReturnTheirStatus(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };
            var service = Service();

            ResultArgs[] results = [await service.AddTeamAsync(5, Form()), await service.UpdateTeamAsync(5, new WorshipTeamUpdateDTO { Id = 4, Name = "Choir" })];

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
        }

        /// <summary>A done update answers Success with "Updated Successfully." and passes the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateTeamAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = new WorshipTeamUpdateDTO { Id = 4, Name = "Choir" };

            var result = await Service().UpdateTeamAsync(null, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipTeamRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateTeamAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().UpdateTeamAsync(5, new WorshipTeamUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done delete answers Success with "Deleted Successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteTeamAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteTeamAsync(null, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipTeamRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A team used by a schedule item answers Conflict with the in-use message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteTeamAsync_InUse_ReturnsConflict()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)WorshipPlannerSaveStatus.InUse };

            var result = await Service().DeleteTeamAsync(5, 4);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This Team Is Used By A Schedule Item And Cannot Be Deleted.", result.StatusMessage);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteTeamAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().DeleteTeamAsync(null, 4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetTeamsAsync(null), await service.GetTeamAsync(null, 4), await service.GetOptionsAsync(5), await service.GetUsersAsync(5, null),
                await service.AddTeamAsync(null, Form()), await service.UpdateTeamAsync(5, new WorshipTeamUpdateDTO { Id = 4 }), await service.DeleteTeamAsync(null, 4)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template and the context's parish and user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetTeamsAsync(null), await service.GetTeamAsync(null, 4), await service.GetOptionsAsync(5), await service.GetUsersAsync(5, null),
                await service.AddTeamAsync(null, Form()), await service.UpdateTeamAsync(5, new WorshipTeamUpdateDTO { Id = 4 }), await service.DeleteTeamAsync(null, 4)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.GetWorshipPlannerFailed,
                    ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.SaveWorshipPlannerFailed, ParishLogMessages.SaveWorshipPlannerFailed,
                    ParishLogMessages.DeleteWorshipPlannerFailed
                ],
                _logger.Entries.Select(entry => entry.Template));
            Assert.Equal("Error while reading the worship planner of parish 12", _logger.Entries[3].Message);
            Assert.Equal("Error while saving the worship planner of parish 12 by user 7", _logger.Entries[5].Message);
            Assert.Equal("Error while deleting worship planner item 4 by user 7", _logger.Entries[6].Message);
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddTeamAsync(null, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateTeamAsync(5, null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The repository takes the user and the parish from the context: no method of its interface takes a parish, a user or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(WorshipTeamRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IWorshipTeamRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "createdBy" or "updatedBy"));
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = WorshipTeamService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(WorshipPlannerSaveStatus.Done)]
        [InlineData((WorshipPlannerSaveStatus)(-50))]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(WorshipPlannerSaveStatus status)
        {
            var (statusCode, statusMessage) = WorshipTeamService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of WorshipPlannerSaveStatus is covered by the refusal rows or is Done.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            WorshipPlannerSaveStatus[] covered = [.. Refusals.Select(row => (WorshipPlannerSaveStatus)row[0]), WorshipPlannerSaveStatus.Done];

            Assert.Equal(Enum.GetValues<WorshipPlannerSaveStatus>().Order(), covered.Order());
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("Team Name Already Exists.", ParishMessages.WorshipTeamExists);
            Assert.Equal("This Team Is Used By A Schedule Item And Cannot Be Deleted.", ParishMessages.WorshipTeamInUse);
            Assert.Equal("A Selected Member Is Not An Active User Of The Parish.", ParishMessages.WorshipTeamMemberInvalid);
            Assert.Equal("A Selected Role Is Not A Worship Role Of The Parish.", ParishMessages.WorshipTeamRoleInvalid);
        }
    }
}
