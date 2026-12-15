namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the member reading plan of the Parish microservice (Prayer page, feature 131). The parish and the user are the token's.
    /// </summary>
    public interface IReadingPlanService
    {
        #region GET Methods

        /// <summary>
        /// Returns every reading plan that runs today with the caller's progress.
        /// </summary>
        /// <returns>A ResultArgs holding a list of ReadingPlanResult.</returns>
        Task<ResultArgs> GetPlanAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Marks a passage read, or takes the mark away again.
        /// </summary>
        /// <param name="input">The plan and the position.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> CheckItemAsync(ReadingPlanItemDTO input);

        #endregion POST Methods
    }
}
