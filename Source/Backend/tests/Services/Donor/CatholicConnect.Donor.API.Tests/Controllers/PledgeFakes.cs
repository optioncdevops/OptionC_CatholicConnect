namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of CommitmentController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeCommitmentService: RecordingFake, ICommitmentService
    {
        /// <summary>Records GetMineAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMineAsync(CommitmentQueryDTO query)
        {
            return Record(nameof(GetMineAsync), query);
        }

        /// <summary>Records GetEventPickerAsync and answers the configured ResultArgs.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventPickerAsync()
        {
            return Record(nameof(GetEventPickerAsync));
        }

        /// <summary>Records GetPledgeFormAsync and answers the configured ResultArgs.</summary>
        /// <param name="eventId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPledgeFormAsync(int eventId)
        {
            return Record(nameof(GetPledgeFormAsync), eventId);
        }

        /// <summary>Records SavePledgesAsync and answers the configured ResultArgs.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePledgesAsync(PledgeSaveDTO input)
        {
            return Record(nameof(SavePledgesAsync), input);
        }

        /// <summary>Records DeleteMineAsync and answers the configured ResultArgs.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMineAsync(CommitmentDeleteDTO input)
        {
            return Record(nameof(DeleteMineAsync), input);
        }
    }

    /// <summary>
    /// Records the calls of PledgeController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePledgeService: RecordingFake, IPledgeService
    {
        /// <summary>Records GetListAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(PledgeQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetStatusAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStatusAsync(PledgeStatusQueryDTO query)
        {
            return Record(nameof(GetStatusAsync), query);
        }

        /// <summary>Records GetConfirmationAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConfirmationAsync(PledgeConfirmationQueryDTO query)
        {
            return Record(nameof(GetConfirmationAsync), query);
        }

        /// <summary>Records ConfirmAsync and answers the configured ResultArgs.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConfirmAsync(PledgeConfirmDTO input)
        {
            return Record(nameof(ConfirmAsync), input);
        }
    }
}
