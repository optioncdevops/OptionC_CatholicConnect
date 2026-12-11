namespace CatholicConnect.AIAssistant.Application.Contracts.AIRetention
{
    /// <summary>
    /// Service contract of the retention job: deletes the chat text older than the retention days and the old history rows, never the usage or the ledger. It is called by the hosted service
    /// of the API once a day, not by an endpoint. It logs counts only.
    /// </summary>
    public interface IAIRetentionService
    {
        #region POST Methods

        /// <summary>
        /// Runs the three retention steps once. A step that fails is logged and reported as null in the result; the other step still runs.
        /// </summary>
        /// <returns>ResultArgs containing the AIRetentionRunResult, with Success when every step finished and InternalServerError when one failed.</returns>
        Task<ResultArgs> RunAIRetentionAsync();

        #endregion POST Methods
    }
}
