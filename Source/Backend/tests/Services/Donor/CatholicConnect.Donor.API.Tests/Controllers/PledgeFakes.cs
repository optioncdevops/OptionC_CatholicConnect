namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of CommitmentController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeCommitmentService: RecordingFake, ICommitmentService
    {
        /// <inheritdoc/>
        public Task<ResultArgs> GetMineAsync(CommitmentQueryDTO query)
        {
            return Record(nameof(GetMineAsync), query);
        }

        /// <inheritdoc/>
        public Task<ResultArgs> GetEventPickerAsync()
        {
            return Record(nameof(GetEventPickerAsync));
        }

        /// <inheritdoc/>
        public Task<ResultArgs> GetPledgeFormAsync(int eventId)
        {
            return Record(nameof(GetPledgeFormAsync), eventId);
        }

        /// <inheritdoc/>
        public Task<ResultArgs> SavePledgesAsync(PledgeSaveDTO input)
        {
            return Record(nameof(SavePledgesAsync), input);
        }

        /// <inheritdoc/>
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
        /// <inheritdoc/>
        public Task<ResultArgs> GetListAsync(PledgeQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <inheritdoc/>
        public Task<ResultArgs> GetStatusAsync(PledgeStatusQueryDTO query)
        {
            return Record(nameof(GetStatusAsync), query);
        }

        /// <inheritdoc/>
        public Task<ResultArgs> GetConfirmationAsync(PledgeConfirmationQueryDTO query)
        {
            return Record(nameof(GetConfirmationAsync), query);
        }

        /// <inheritdoc/>
        public Task<ResultArgs> ConfirmAsync(PledgeConfirmDTO input)
        {
            return Record(nameof(ConfirmAsync), input);
        }
    }
}
