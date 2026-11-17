namespace CatholicConnect.Donor.Application.Tests.Services.Group
{
    /// <summary>
    /// Tests for <see cref="GroupService"/>: every outcome of the group procedure with its exact status and message (a group the caller does
    /// not administer is Forbidden, a group he does not belong to NotFound, the creator and the caller cannot be removed), the invitation
    /// answer (Conflict when every e-mail was already a member), the lists and the exception paths.
    /// </summary>
    public class GroupServiceTests
    {
        private readonly FakeGroupRepository _repository = new();

        private GroupService Service()
        {
            return new GroupService(_repository, new UserContextData { UserId = 21, OrganizationId = 1040, RoleId = (int)DonorRole.Donor }, NullLogger<GroupService>.Instance);
        }

        [Fact]
        public async Task GetCreatedAsync_Page_ReturnsIt()
        {
            var query = new GroupQueryDTO { Search = "Fam" };

            var result = await Service().GetCreatedAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.True(Assert.Single(Assert.IsType<PagedResult<GroupSummaryResult>>(result.ResultData).Items).IsCreator);
            Assert.Same(query, _repository.LastInput);
        }

        [Fact]
        public async Task GetReferredAsync_Page_ReturnsIt()
        {
            var result = await Service().GetReferredAsync(new GroupQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, Assert.Single(Assert.IsType<PagedResult<GroupSummaryResult>>(result.ResultData).Items).MyStatusId);
        }

        [Fact]
        public async Task GetLists_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetCreatedAsync(new GroupQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetReferredAsync(new GroupQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetByIdAsync_Member_ReturnsTheGroup()
        {
            _repository.Group = new GroupResult { GroupId = 9, Members = [new GroupMemberDetailResult { MemberId = 1, Name = "Last, First" }] };

            var result = await Service().GetByIdAsync(9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<GroupResult>(result.ResultData).Members);
        }

        [Fact]
        public async Task GetByIdAsync_GroupTheCallerIsNotIn_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(77);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetByIdAsync(9)).StatusCode);
        }

        [Fact]
        public async Task GetPendingInvitationsAsync_GroupAdmin_ReturnsTheRows()
        {
            var result = await Service().GetPendingInvitationsAsync(9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<GroupInvitationResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetPendingInvitationsAsync_GroupTheCallerDoesNotAdminister_ReturnsForbiddenWithoutRows()
        {
            _repository.Outcome = (int)GroupOutcome.NotGroupAdmin;

            var result = await Service().GetPendingInvitationsAsync(9);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.NotGroupAdmin, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateAsync_Done_ReturnsCreatedWithTheGroup()
        {
            var input = new GroupCreateDTO { GroupName = "Family", Purpose = "Christmas", IsFamilyGroup = true };

            var result = await Service().CreateAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, Assert.IsType<GroupSaveResult>(result.ResultData).GroupId);
            Assert.Same(input, _repository.LastInput);
        }

        [Fact]
        public async Task CreateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CreateAsync(new GroupCreateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task InviteAsync_SomeInvited_ReturnsSuccessWithTheCounts()
        {
            var result = await Service().InviteAsync(new GroupInviteDTO { GroupId = 9, Emails = ["a@example.org"] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(["old@example.org"], Assert.IsType<GroupInviteResult>(result.ResultData).AlreadyMembers);
        }

        [Fact]
        public async Task InviteAsync_EveryEmailAlreadyAMember_ReturnsConflict()
        {
            _repository.Invited = 0;
            _repository.Pending = 0;

            var result = await Service().InviteAsync(new GroupInviteDTO { GroupId = 9, Emails = ["old@example.org"] });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DonorMessages.GroupMemberExists, result.StatusMessage);
        }

        [Fact]
        public async Task InviteAsync_OnlyPending_ReturnsSuccess()
        {
            _repository.Invited = 0;
            _repository.Pending = 1;

            var result = await Service().InviteAsync(new GroupInviteDTO { GroupId = 9, Emails = ["new@example.org"] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task InviteAsync_GroupTheCallerDoesNotAdminister_ReturnsForbidden()
        {
            _repository.Outcome = (int)GroupOutcome.NotGroupAdmin;

            var result = await Service().InviteAsync(new GroupInviteDTO { GroupId = 9, Emails = ["a@example.org"] });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task InviteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().InviteAsync(new GroupInviteDTO())).StatusCode);
        }

        [Theory]
        [InlineData(GroupOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(GroupOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(GroupOutcome.NotGroupAdmin, ErrorCodes.Forbidden, DonorMessages.NotGroupAdmin)]
        [InlineData((GroupOutcome)99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAsync_Outcome_BecomesTheStatus(GroupOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateAsync(new GroupUpdateDTO { GroupId = 9, GroupName = "Family", Purpose = "Christmas" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(GroupOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(GroupOutcome.NotGroupAdmin, ErrorCodes.Forbidden, DonorMessages.NotGroupAdmin)]
        [InlineData(GroupOutcome.RelationTypeInvalid, ErrorCodes.UnprocessableEntity, DonorMessages.RelationTypeInvalid)]
        public async Task UpdateMembersAsync_Outcome_BecomesTheStatus(GroupOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateMembersAsync(new GroupMembersDTO { GroupId = 9, Members = [new GroupMemberUpdateItemDTO { MemberId = 1 }] });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMembersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateMembersAsync(new GroupMembersDTO())).StatusCode);
        }

        [Theory]
        [InlineData(true, DonorMessages.InvitationJoined)]
        [InlineData(false, DonorMessages.InvitationRejected)]
        public async Task RespondAsync_OwnInvitation_ReturnsTheLegacyText(bool accept, string message)
        {
            var result = await Service().RespondAsync(new GroupRespondDTO { GroupId = 9, Accept = accept });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task RespondAsync_NoOpenInvitationOfTheCaller_ReturnsNotFound()
        {
            _repository.Outcome = (int)GroupOutcome.NotFound;

            Assert.Equal(ErrorCodes.NotFound, (await Service().RespondAsync(new GroupRespondDTO { GroupId = 9, Accept = true })).StatusCode);
        }

        [Theory]
        [InlineData(GroupOutcome.Done, ErrorCodes.Success, DonorMessages.ExitedSuccessfully)]
        [InlineData(GroupOutcome.NotJoined, ErrorCodes.UnprocessableEntity, DonorMessages.NotJoinedMember)]
        public async Task ExitAsync_Outcome_BecomesTheStatus(GroupOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().ExitAsync(new GroupIdDTO { GroupId = 9 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(9, _repository.LastInput);
        }

        [Fact]
        public async Task MarkReadAsync_OwnInvitation_ReturnsSuccess()
        {
            Assert.Equal(ErrorCodes.Success, (await Service().MarkReadAsync(new GroupIdDTO { GroupId = 9 })).StatusCode);
        }

        [Theory]
        [InlineData(GroupOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(GroupOutcome.NotGroupAdmin, ErrorCodes.Forbidden, DonorMessages.NotGroupAdmin)]
        [InlineData(GroupOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteAsync_Outcome_BecomesTheStatus(GroupOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().DeleteAsync(9);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(GroupOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(GroupOutcome.NotGroupAdmin, ErrorCodes.Forbidden, DonorMessages.NotGroupAdmin)]
        [InlineData(GroupOutcome.CreatorNotRemovable, ErrorCodes.UnprocessableEntity, DonorMessages.CreatorNotRemovable)]
        [InlineData(GroupOutcome.CannotRemoveSelf, ErrorCodes.UnprocessableEntity, DonorMessages.CannotRemoveSelf)]
        public async Task RemoveMemberAsync_Outcome_BecomesTheStatus(GroupOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().RemoveMemberAsync(9, 4);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(4, _repository.LastInput);
        }

        [Fact]
        public async Task DeletePendingInvitationAsync_GroupAdmin_ReturnsSuccess()
        {
            var result = await Service().DeletePendingInvitationAsync(9, 3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(3, _repository.LastInput);
        }

        [Fact]
        public async Task Writes_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAsync(9)).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().ExitAsync(new GroupIdDTO { GroupId = 9 })).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPendingInvitationsAsync(9)).StatusCode);
        }
    }
}
