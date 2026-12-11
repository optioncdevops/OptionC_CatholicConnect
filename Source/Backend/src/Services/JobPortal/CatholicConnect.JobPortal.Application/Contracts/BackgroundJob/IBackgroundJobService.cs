namespace CatholicConnect.JobPortal.Application.Contracts.BackgroundJob
{
    /// <summary>
    /// One round of the Job Portal background worker (phase JP6, PHASE.md D6-12): the alert run, the notice digest mail (when switched on) and the clean-up, under
    /// the lease of one instance. Never throws, so the host never stops.
    /// </summary>
    public interface IBackgroundJobService
    {
        #region PUT Methods

        /// <summary>
        /// Runs one round for the holder (the instance).
        /// </summary>
        /// <param name="holder">The instance that takes the lease (a GUID, the process id and the machine name).</param>
        /// <param name="cancellationToken">Signalled when the host stops.</param>
        /// <returns>What the round did (logged).</returns>
        Task<BackgroundRoundResult> RunRoundAsync(string holder, CancellationToken cancellationToken);

        #endregion PUT Methods
    }
}
