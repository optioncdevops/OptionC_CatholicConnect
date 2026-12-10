namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationApproval
{
    /// <summary>
    /// Tests for <see cref="CongregationApprovalService"/> and <see cref="CongregationPortalGuard"/> (phase RC8): every outcome of the list, the get, the counts, the
    /// switch, the approve and the decline with its exact status code and message, the type passed through, the refusal of a request without a user or a diocese, and
    /// the exception path.
    /// </summary>
    public class CongregationApprovalServiceTests
    {
        private readonly FakeCongregationApprovalRepository _repository = new();

        private CongregationApprovalService Service(UserContextData? user = null)
        {
            return new CongregationApprovalService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationApprovalService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationApprovalService service)
        {
            return
            [
                await service.GetListAsync(CongregationType.Men, new CongregationApprovalQueryDTO()),
                await service.GetAsync(CongregationType.Men, new CongregationApprovalItemDTO { ItemKind = 1, Id = 4 }),
                await service.GetPendingCountsAsync(CongregationType.Men),
                await service.GetPortalManagedAsync(CongregationType.Men, 3),
                await service.ApproveAsync(CongregationType.Men, new CongregationApprovalDecisionDTO { ItemKind = 1, Id = 4 }),
                await service.DeclineAsync(CongregationType.Men, new CongregationApprovalDecisionDTO { ItemKind = 1, Id = 4, ApprovalNote = "No." })
            ];
        }

        /// <summary>A request without a user or a diocese is refused before the repository.</summary>
        /// <param name="userId">The user.</param>
        /// <param name="dioceseId">The diocese.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_WithoutUserOrDiocese_ReturnsUnauthorized(int userId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure answers 500 on every method.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var results = await CallEveryMethodAsync(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }

        /// <summary>The list, the counts and the get answer 200 with their data and pass the type.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheirDataWithTheType()
        {
            _repository.Item = new CongregationApprovalResult { ItemKind = 1, Id = 4 };
            var service = Service();

            var list = await service.GetListAsync(CongregationType.Women, new CongregationApprovalQueryDTO());
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
            var counts = await service.GetPendingCountsAsync(CongregationType.Men);
            var item = await service.GetAsync(CongregationType.Men, new CongregationApprovalItemDTO { ItemKind = 1, Id = 4 });

            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Same(_repository.Page, list.ResultData);
            Assert.Same(_repository.Counts, counts.ResultData);
            Assert.Same(_repository.Item, item.ResultData);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, item.StatusMessage);
        }

        /// <summary>A missing item answers 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_NotFound_Returns404()
        {
            var result = await Service().GetAsync(CongregationType.Men, new CongregationApprovalItemDTO { ItemKind = 2, Id = 4 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>The switch asks for the presence kind, answers 404 for a presence of another diocese or type, and 200 with the switch otherwise.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PortalManaged_MapsThePresence()
        {
            var missing = await Service().GetPortalManagedAsync(CongregationType.Men, 3);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(CongregationPortalItemKind.Presence, _repository.ReceivedKind);

            _repository.Switch = new CongregationPortalManagedResult { PresenceId = 3, IsPortalManaged = true };
            var found = await Service().GetPortalManagedAsync(CongregationType.Men, 3);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.True(Assert.IsType<CongregationPortalManagedResult>(found.ResultData).IsPortalManaged);
        }

        /// <summary>Approve and decline answer their own message on success and pass the approve flag.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Decisions_Done_ReturnTheirMessage()
        {
            var approved = await Service().ApproveAsync(CongregationType.Men, new CongregationApprovalDecisionDTO { ItemKind = 1, Id = 4 });
            Assert.True(_repository.ReceivedApprove);
            var declined = await Service().DeclineAsync(CongregationType.Men, new CongregationApprovalDecisionDTO { ItemKind = 2, Id = 4, ApprovalNote = "No." });
            Assert.False(_repository.ReceivedApprove);

            Assert.Equal((ErrorCodes.Success, DPCommonMessages.ApprovedSuccessfully), (approved.StatusCode, approved.StatusMessage));
            Assert.Equal((ErrorCodes.Success, DPCommonMessages.DeclinedSuccessfully), (declined.StatusCode, declined.StatusMessage));
        }

        /// <summary>Each refusal of the procedure maps to its status and message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, DPCommonMessages.ApprovalNotPending)]
        [InlineData(-2, ErrorCodes.BadRequest, DPCommonMessages.ApprovalNoteRequired)]
        [InlineData(-3, ErrorCodes.Conflict, DPCommonMessages.AssignmentStaffExists)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task Decisions_Refused_MapTheOutcome(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeclineAsync(CongregationType.Men, new CongregationApprovalDecisionDTO { ItemKind = 1, Id = 4, ApprovalNote = "No." });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>The guard answers the switch of the repository for the kind and record it is asked about.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Guard_AnswersTheRepositorySwitch()
        {
            var guard = new CongregationPortalGuard(_repository);

            Assert.False(await guard.IsPortalManagedAsync(CongregationType.Men, CongregationPortalItemKind.House, 8));
            _repository.Switch = new CongregationPortalManagedResult { PresenceId = 3, IsPortalManaged = true };
            Assert.True(await guard.IsPortalManagedAsync(CongregationType.Women, CongregationPortalItemKind.Work, 9));
            Assert.Equal(CongregationPortalItemKind.Work, _repository.ReceivedKind);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        /// <summary>Null arguments throw.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ApproveAsync(CongregationType.Men, null!));
        }
    }
}
