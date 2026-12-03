namespace CatholicConnect.Parish.Application.Tests.Services.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipRoleService"/>: the roles read; the save (an add, Id 0, answers Created with the new id; a rename answers "Updated
    /// Successfully." without an id; an existing name a conflict; a role not of the parish NotFound); the delete outcomes (a role used by a team a conflict, a
    /// non-positive id NotFound without a database call); every refused outcome mapped by MapRefusal; the unauthenticated refusal without a database call; the
    /// logged exception paths with the context's parish and user; the null input and the repository that takes the user and the parish from the context.
    /// </summary>
    public class WorshipRoleServiceTests
    {
        private readonly FakeWorshipRoleRepository _repository = new();
        private readonly MessageLogger<WorshipRoleService> _logger = new();

        /// <summary>Gets every refused outcome of Parish.usp_WorshipRole_Manage with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.WorshipRoleExists },
            { WorshipPlannerSaveStatus.InUse, ErrorCodes.Conflict, ParishMessages.WorshipRoleInUse },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private WorshipRoleService Service(UserContextData? user = null)
        {
            return new WorshipRoleService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The roles read answers the roles of the parish with their usage.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetRolesAsync_Roles_ReturnsSuccessWithTheRoles()
        {
            var result = await Service().GetRolesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Roles, result.ResultData);
            Assert.Equal([nameof(IWorshipRoleRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>A new role (id 0) answers Created with "Saved successfully." and the new identifier, the first id of the table included.</summary>
        /// <param name="newId">The new identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(1)]
        [InlineData(8)]
        public async Task SaveRoleAsync_Added_ReturnsCreatedWithTheId(int newId)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = newId };
            var input = new WorshipRoleDTO { Name = "Cantor" };

            var result = await Service().SaveRoleAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(newId, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipRoleRepository.SaveAsync)], _repository.Calls);
        }

        /// <summary>A renamed role (positive id, Done) answers Success with "Updated successfully." and no identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveRoleAsync_Renamed_ReturnsUpdated()
        {
            var input = new WorshipRoleDTO { Id = 2, Name = "Lead Cantor" };

            var result = await Service().SaveRoleAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A role name that exists answers Conflict with "Role Already Exists." and no identifier, for an add and a rename.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public async Task SaveRoleAsync_Exists_ReturnsConflict(int id)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)WorshipPlannerSaveStatus.Exists };

            var result = await Service().SaveRoleAsync(new WorshipRoleDTO { Id = id, Name = "Cantor" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.WorshipRoleExists, result.StatusMessage);
            Assert.Equal("Role Already Exists.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A role that is not of the parish (or a parish that is gone) answers NotFound and no identifier, for an add and a rename.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public async Task SaveRoleAsync_NotFound_ReturnsNotFound(int id)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)WorshipPlannerSaveStatus.NotFound };

            var result = await Service().SaveRoleAsync(new WorshipRoleDTO { Id = id, Name = "Cantor" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A refused rename answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SaveRoleAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            ResultArgs[] results = [await Service().SaveRoleAsync(new WorshipRoleDTO { Id = 2, Name = "Cantor" }), await Service().SaveRoleAsync(new WorshipRoleDTO { Name = "Cantor" })];

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
        }

        /// <summary>A done delete answers Success with "Deleted successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteRoleAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteRoleAsync(2);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(2, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipRoleRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A role used by a member of a team answers Conflict with the in-use message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteRoleAsync_InUse_ReturnsConflict()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)WorshipPlannerSaveStatus.InUse };

            var result = await Service().DeleteRoleAsync(2);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This Role Is Used By A Team And Cannot Be Deleted.", result.StatusMessage);
        }

        /// <summary>A non-positive id answers NotFound without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task DeleteRoleAsync_NonPositiveId_ReturnsNotFoundWithoutReading(int id)
        {
            var result = await Service().DeleteRoleAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteRoleAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().DeleteRoleAsync(2);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetRolesAsync(), await service.SaveRoleAsync(new WorshipRoleDTO { Name = "Cantor" }), await service.DeleteRoleAsync(2)];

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

            ResultArgs[] results = [await service.GetRolesAsync(), await service.SaveRoleAsync(new WorshipRoleDTO { Name = "Cantor" }), await service.DeleteRoleAsync(2)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.SaveWorshipPlannerFailed, ParishLogMessages.DeleteWorshipPlannerFailed],
                _logger.Entries.Select(entry => entry.Template));
            Assert.Equal(
                [
                    "Error while reading the worship planner of parish 12", "Error while saving the worship planner of parish 12 by user 7",
                    "Error while deleting worship planner item 2 by user 7"
                ],
                _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The save refuses a null role, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveRoleAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveRoleAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The repository takes the user and the parish from the context: no method of its interface takes a parish, a user or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(WorshipRoleRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IWorshipRoleRepository).GetMethods().SelectMany(method => method.GetParameters()),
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
            var (statusCode, statusMessage) = WorshipRoleService.MapRefusal(status);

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
            var (statusCode, statusMessage) = WorshipRoleService.MapRefusal(status);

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
            Assert.Equal("Role Already Exists.", ParishMessages.WorshipRoleExists);
            Assert.Equal("This Role Is Used By A Team And Cannot Be Deleted.", ParishMessages.WorshipRoleInUse);
        }
    }
}
