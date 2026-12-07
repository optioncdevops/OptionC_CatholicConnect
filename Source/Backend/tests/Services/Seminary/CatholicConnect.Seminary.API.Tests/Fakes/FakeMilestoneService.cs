namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of IMilestoneService for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeMilestoneService: IMilestoneService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the calls in order: the method name and its argument.</summary>
        public List<(string Method, object? Argument)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add((method, argument));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetLookupsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLookupsAsync()
        {
            return Record(nameof(GetLookupsAsync), null);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(PetitionQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The petition.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The petition.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(AddPetitionDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records SaveFactsAsync.</summary>
        /// <param name="input">The facts.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveFactsAsync(PetitionFactsDTO input)
        {
            return Record(nameof(SaveFactsAsync), input);
        }

        /// <summary>Records OpenVotingAsync.</summary>
        /// <param name="input">The petition.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> OpenVotingAsync(PetitionRefDTO input)
        {
            return Record(nameof(OpenVotingAsync), input);
        }

        /// <summary>Records VoteAsync.</summary>
        /// <param name="input">The vote.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> VoteAsync(PetitionVoteDTO input)
        {
            return Record(nameof(VoteAsync), input);
        }

        /// <summary>Records SendToSponsorAsync.</summary>
        /// <param name="input">The recommendation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendToSponsorAsync(SendToSponsorDTO input)
        {
            return Record(nameof(SendToSponsorAsync), input);
        }

        /// <summary>Records RecordDecisionAsync.</summary>
        /// <param name="input">The decision.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordDecisionAsync(PetitionDecisionDTO input)
        {
            return Record(nameof(RecordDecisionAsync), input);
        }

        /// <summary>Records RecordCeremonyAsync.</summary>
        /// <param name="input">The ceremony.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordCeremonyAsync(CeremonyDTO input)
        {
            return Record(nameof(RecordCeremonyAsync), input);
        }
    }
}
