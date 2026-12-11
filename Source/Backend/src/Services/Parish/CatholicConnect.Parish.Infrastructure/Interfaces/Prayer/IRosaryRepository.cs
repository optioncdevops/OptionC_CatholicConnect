namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the Rosary guide of the Parish microservice (Parish.usp_Rosary_Get).
    /// </summary>
    public interface IRosaryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the mysteries and the prayers of the Rosary.
        /// </summary>
        /// <returns>The twenty mysteries and the prayers.</returns>
        Task<RosaryResult> GetRosaryAsync();

        #endregion GET Methods
    }
}
