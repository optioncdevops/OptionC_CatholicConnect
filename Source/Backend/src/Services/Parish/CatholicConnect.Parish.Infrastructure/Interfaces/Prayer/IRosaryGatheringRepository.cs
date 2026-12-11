namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the rosary gatherings of the Rosary tab (member page).
    /// </summary>
    public interface IRosaryGatheringRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the rosary gatherings of the caller's parish.
        /// </summary>
        /// <returns>The gatherings in their order.</returns>
        Task<List<RosaryGatheringResult>> GetRosaryGatheringsAsync();

        #endregion GET Methods
    }
}
