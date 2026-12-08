namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationAssignment
{
    /// <summary>
    /// Tests for <see cref="CongregationAssignmentService"/>: every outcome of the list, the get, the target options, the add, the update, the end and the delete with its
    /// exact status code and message, kind 2 Institution passed to the procedure (phase IN1) with its refusals (-8, -96), the job role options, the refusal of a request
    /// without a user or a diocese, and the exception path.
    /// </summary>
    public class CongregationAssignmentServiceTests
    {
        private readonly FakeCongregationAssignmentRepository _repository = new();

        private readonly FakeCongregationPortalGuard _guard = new();

        private CongregationAssignmentService Service(UserContextData? user = null)
        {
            return new CongregationAssignmentService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationAssignmentService>.Instance, _guard);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static CongregationAssignmentDTO NewAssignment(CongregationAssignmentKind kind = CongregationAssignmentKind.Residence)
        {
            return new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = (byte)kind, HouseId = 9, RoleId = 1, StartDate = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        }

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationAssignmentService service)
        {
            return
            [
                await service.GetListAsync(CongregationType.Men, new CongregationAssignmentQueryDTO { PresenceId = 3 }),
                await service.GetByIdAsync(CongregationType.Men, 5),
                await service.GetTargetOptionsAsync(CongregationType.Men, new CongregationAssignmentTargetQueryDTO { PresenceId = 3, AssignmentKind = 1 }),
                await service.GetJobRoleOptionsAsync(CongregationType.Men, new CongregationAssignmentJobRoleQueryDTO { PresenceId = 3, InstitutionId = 2 }),
                await service.AddAsync(CongregationType.Men, NewAssignment()),
                await service.UpdateAsync(CongregationType.Men, new CongregationAssignmentUpdateDTO { Id = 5, AssignmentKind = 4 }),
                await service.EndAsync(CongregationType.Men, new CongregationAssignmentEndDTO { Id = 5, EndDate = DateTime.UtcNow.Date }),
                await service.DeleteAsync(CongregationType.Men, 5)
            ];
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var results = await CallEveryMethodAsync(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetTargetOptionsAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetJobRoleOptionsAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().EndAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessAndPassesTheTypeAndQuery()
        {
            _repository.Page = new PagedResult<CongregationAssignmentListResult> { Items = [new CongregationAssignmentListResult { Id = 5 }], TotalCount = 1 };
            var query = new CongregationAssignmentQueryDTO { MemberId = 4, Status = 2 };

            var result = await Service().GetListAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetByIdAsync_Found_ReturnsTheAssignment()
        {
            _repository.Detail = new CongregationAssignmentDetailResult { Id = 5 };

            var result = await Service().GetByIdAsync(CongregationType.Men, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(CongregationType.Men, 5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetTargetOptionsAsync_ReturnsTheOptions()
        {
            _repository.Options = new CongregationAssignmentOptionsResult { Targets = [new CongregationAssignmentTargetResult { Id = 9, Name = "House" }] };
            var query = new CongregationAssignmentTargetQueryDTO { PresenceId = 3, AssignmentKind = 1 };

            var result = await Service().GetTargetOptionsAsync(CongregationType.Men, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(CongregationType.Men)]
        [InlineData(CongregationType.Women)]
        public async Task AddAsync_NewIdentifier_ReturnsCreated(CongregationType type)
        {
            _repository.Outcome = 71;

            var result = await Service().AddAsync(type, NewAssignment());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(71, result.ResultData);
            Assert.Equal(type, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetJobRoleOptionsAsync_ReturnsTheJobRolesAndPassesTheTypeAndQuery()
        {
            _repository.JobRoles = [new CongregationLookupOptionResult { Id = 11, Name = "Principal" }];
            var query = new CongregationAssignmentJobRoleQueryDTO { PresenceId = 3, InstitutionId = 2 };

            var result = await Service().GetJobRoleOptionsAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.JobRoles, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task AddAsync_Institution_IsPassedToTheProcedure()
        {
            _repository.Outcome = 72;
            var input = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = (byte)CongregationAssignmentKind.Institution, InstitutionId = 2, InstitutionJobRoleId = 11, StartDate = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

            var result = await Service().AddAsync(CongregationType.Men, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(72, result.ResultData);
            Assert.Equal(1, _repository.Calls);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateAsync_Institution_IsPassedToTheProcedure()
        {
            var result = await Service().UpdateAsync(CongregationType.Women, new CongregationAssignmentUpdateDTO { Id = 5, AssignmentKind = (byte)CongregationAssignmentKind.Institution, InstitutionId = 2, InstitutionJobRoleId = 11 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(1, _repository.Calls);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DPCommonMessages.AssignmentPlaceInvalid)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DPCommonMessages.AssignmentRoleInvalid)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.AssignmentDatesInvalid)]
        [InlineData(-9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(-98, ErrorCodes.Conflict, DPCommonMessages.ResidenceExists)]
        [InlineData(-8, ErrorCodes.UnprocessableEntity, DPCommonMessages.AssignmentJobRoleInvalid)]
        [InlineData(-96, ErrorCodes.Conflict, DPCommonMessages.AssignmentStaffExists)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Men, NewAssignment());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-98, ErrorCodes.Conflict, DPCommonMessages.ResidenceExists)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.AssignmentDatesInvalid)]
        [InlineData(-8, ErrorCodes.UnprocessableEntity, DPCommonMessages.AssignmentJobRoleInvalid)]
        [InlineData(-96, ErrorCodes.Conflict, DPCommonMessages.AssignmentStaffExists)]
        public async Task UpdateAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new CongregationAssignmentUpdateDTO { Id = 5, AssignmentKind = 4 };

            var result = await Service().UpdateAsync(CongregationType.Men, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, DPCommonMessages.AssignmentEnded)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.EndDateBeforeStart)]
        [InlineData(-97, ErrorCodes.Conflict, DPCommonMessages.AssignmentAlreadyEnded)]
        public async Task EndAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new CongregationAssignmentEndDTO { Id = 5, EndDate = DateTime.UtcNow.Date };

            var result = await Service().EndAsync(CongregationType.Women, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteAsync(CongregationType.Men, 5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationAssignmentService.MapRefusal(CongregationAssignmentOutcome.Done));
        }

        /// <summary>The read-only switch (RC8, RC20): every write of a presence managed in the portal answers 409 with the catalog message and never reaches the repository.</summary>
        /// <param name="method">The write method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("AddAsync")]
        [InlineData("UpdateAsync")]
        [InlineData("EndAsync")]
        [InlineData("DeleteAsync")]
        public async Task Write_PortalManaged_ReturnsConflictWithoutRepositoryCall(string method)
        {
            _guard.Managed = true;
            var service = Service();
            var (result, kind, id) = method switch
            {
                "AddAsync" => (await service.AddAsync(CongregationType.Men, new CongregationAssignmentDTO { MemberId = 5 }), CongregationPortalItemKind.Member, 5),
                "UpdateAsync" => (await service.UpdateAsync(CongregationType.Men, new CongregationAssignmentUpdateDTO { Id = 4 }), CongregationPortalItemKind.Assignment, 4),
                "EndAsync" => (await service.EndAsync(CongregationType.Men, new CongregationAssignmentEndDTO { Id = 4 }), CongregationPortalItemKind.Assignment, 4),
                "DeleteAsync" => (await service.DeleteAsync(CongregationType.Men, 4), CongregationPortalItemKind.Assignment, 4),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DPCommonMessages.PortalManagesRecords, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(kind, _guard.ReceivedKind);
            Assert.Equal(id, _guard.ReceivedId);
        }
    }
}
