namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the member reading plan of the Parish microservice (Parish.usp_ReadingPlan_Manage). The parish and the user are the token's.
    /// </summary>
    public interface IReadingPlanRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the reading plan that runs today with the caller's progress.
        /// </summary>
        /// <returns>The plan with its passages (Id 0 when none runs).</returns>
        Task<ReadingPlanResult> GetPlanAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Marks a passage read, or takes the mark away again.
        /// </summary>
        /// <param name="input">The plan and the position.</param>
        /// <returns>The outcome in Result.</returns>
        Task<ReadingPlanSaveResult> CheckItemAsync(ReadingPlanItemDTO input);

        #endregion POST Methods
    }
}
