namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the rosary gatherings of the Rosary tab (member page, feature 131).
    /// </summary>
    public interface IRosaryGatheringService
    {
        #region GET Methods

        /// <summary>
        /// Returns the rosary gatherings of the caller's parish.
        /// </summary>
        /// <returns>A ResultArgs holding a list of RosaryGatheringResult.</returns>
        Task<ResultArgs> GetRosaryGatheringsAsync();

        #endregion GET Methods
    }
}
