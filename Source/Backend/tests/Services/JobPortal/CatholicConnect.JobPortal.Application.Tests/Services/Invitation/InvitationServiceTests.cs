namespace CatholicConnect.JobPortal.Application.Tests.Services.Invitation
{
    /// <summary>
    /// Hand-written fake of IInvitationRepository: answers what a test sets and records the last input.
    /// </summary>
    public sealed class FakeInvitationRepository: IInvitationRepository
    {
        /// <summary>Gets or sets the Result code of every read.</summary>
        public int ReadResult { get; set; } = (int)TalentStatus.Done;

        /// <summary>Gets or sets the My Invitations page.</summary>
        public PagedResult<MyInvitationResult> Invitations { get; set; } = new() { Items = [new MyInvitationResult { Id = 4, JobTitle = "Organist" }], TotalCount = 1 };

        /// <summary>Gets or sets the Blocked Employers page.</summary>
        public PagedResult<BlockedEmployerResult> Blocks { get; set; } = new();

        /// <summary>Gets or sets the answer of every write.</summary>
        public TalentResult Write { get; set; } = new() { Result = (int)TalentStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The read.</returns>
        public Task<TalentReadResult<PagedResult<MyInvitationResult>>> GetMyInvitationsAsync(MyInvitationQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new TalentReadResult<PagedResult<MyInvitationResult>> { Result = ReadResult, Data = ReadResult == (int)TalentStatus.Done ? Invitations : null });
        }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The read.</returns>
        public Task<TalentReadResult<PagedResult<BlockedEmployerResult>>> GetBlockedEmployersAsync(BlockedEmployerQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new TalentReadResult<PagedResult<BlockedEmployerResult>> { Result = ReadResult, Data = ReadResult == (int)TalentStatus.Done ? Blocks : null });
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The write.</returns>
        public Task<TalentResult> DeclineInvitationAsync(InvitationDeclineDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The write.</returns>
        public Task<TalentResult> UnblockEmployerAsync(EmployerBlockDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }
    }

    /// <summary>
    /// Tests for <see cref="InvitationService"/> (PHASE.md D7-10 to D7-12): every TalentStatus code of each action becomes its status and catalog message (the
    /// two decline texts, 404 for another person's invitation, 409 once answered), and every exception path is logged as an error.
    /// </summary>
    public class InvitationServiceTests
    {
        private readonly FakeInvitationRepository _repository = new();

        private readonly RecordingLogger<InvitationService> _logger = new();

        /// <summary>Builds the service for account 8.</summary>
        /// <returns>The service.</returns>
        private InvitationService Service()
        {
            return new InvitationService(_repository, new UserContextData { UserId = 8 }, _logger);
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(TalentStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetMyInvitationsAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.ReadResult = (int)code;
            var query = new MyInvitationQueryDTO { PendingOnly = false };

            var result = await Service().GetMyInvitationsAsync(query);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(query, _repository.LastInput);
            Assert.Equal(code == TalentStatus.Done ? _repository.Invitations : null, result.ResultData);
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(TalentStatus.Invalid, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetBlockedEmployersAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.ReadResult = (int)code;

            var result = await Service().GetBlockedEmployersAsync(new BlockedEmployerQueryDTO());

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(TalentStatus.Done, false, ErrorCodes.Success, JobPortalMessages.InvitationDeclined)]
        [InlineData(TalentStatus.Done, true, ErrorCodes.Success, JobPortalMessages.InvitationDeclinedBlocked)]
        [InlineData(TalentStatus.NotFound, true, ErrorCodes.NotFound, JobPortalMessages.InvitationNotFound)]
        [InlineData(TalentStatus.NotAllowed, false, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(TalentStatus.NotChangeable, false, ErrorCodes.Conflict, JobPortalMessages.InvitationNotChangeable)]
        [InlineData(TalentStatus.AlreadyInvited, false, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task DeclineInvitationAsync_MapsEveryResult(TalentStatus code, bool block, int status, string message)
        {
            _repository.Write = new TalentResult { Result = (int)code };
            var input = new InvitationDeclineDTO { Id = 4, BlockEmployer = block };

            var result = await Service().DeclineInvitationAsync(input);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(input, _repository.LastInput);
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, JobPortalMessages.EmployerUnblocked)]
        [InlineData(TalentStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.EmployerNotFound)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(TalentStatus.NotChangeable, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task UnblockEmployerAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.Write = new TalentResult { Result = (int)code };

            var result = await Service().UnblockEmployerAsync(new EmployerBlockDTO { EmployerKind = 3, EmployerId = 99 });

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetMyInvitationsAsync(new MyInvitationQueryDTO()),
                await service.GetBlockedEmployersAsync(new BlockedEmployerQueryDTO()),
                await service.DeclineInvitationAsync(new InvitationDeclineDTO { Id = 4 }),
                await service.UnblockEmployerAsync(new EmployerBlockDTO { EmployerKind = 3, EmployerId = 99 })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
