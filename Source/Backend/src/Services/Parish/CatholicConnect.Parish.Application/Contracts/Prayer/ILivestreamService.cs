namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the Livestream tab of the Parish microservice (Prayer page, feature 131).
    /// </summary>
    public interface ILivestreamService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Livestream tab.
        /// </summary>
        /// <returns>A ResultArgs holding a LivestreamResult.</returns>
        Task<ResultArgs> GetLivestreamAsync();

        #endregion GET Methods
    }
}
