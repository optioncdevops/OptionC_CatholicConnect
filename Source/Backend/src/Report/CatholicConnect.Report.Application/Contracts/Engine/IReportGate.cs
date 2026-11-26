namespace CatholicConnect.Report.Application.Contracts.Engine
{
    /// <summary>
    /// Limits how many reports the host reads, builds and exports at the same time (Report:MaxConcurrentRenders). A request holds a slot from before its
    /// rows are read until its file is exported, so a burst of large exports cannot fill the memory of the host.
    /// </summary>
    public interface IReportGate
    {
        /// <summary>
        /// Waits for a free slot.
        /// </summary>
        /// <param name="cancellationToken">Stops waiting when the client goes away.</param>
        /// <returns>The slot; disposing it frees the slot.</returns>
        Task<IDisposable> EnterAsync(CancellationToken cancellationToken);
    }
}
