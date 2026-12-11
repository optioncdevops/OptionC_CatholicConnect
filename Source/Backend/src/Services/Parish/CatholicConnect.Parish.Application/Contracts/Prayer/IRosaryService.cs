namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the Rosary guide of the Parish microservice (Prayer page, feature 131).
    /// </summary>
    public interface IRosaryService
    {
        #region GET Methods

        /// <summary>
        /// Returns the mysteries and the prayers of the Rosary.
        /// </summary>
        /// <returns>A ResultArgs holding a RosaryResult.</returns>
        Task<ResultArgs> GetRosaryAsync();

        #endregion GET Methods
    }
}
