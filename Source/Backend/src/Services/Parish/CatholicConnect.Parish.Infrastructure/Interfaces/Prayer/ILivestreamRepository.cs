namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the Livestream tab of the Parish microservice.
    /// </summary>
    public interface ILivestreamRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Livestream tab.
        /// </summary>
        /// <returns>The featured broadcast, the upcoming ones, the homilies and the formation videos.</returns>
        Task<LivestreamResult> GetLivestreamAsync();

        #endregion GET Methods
    }
}
