namespace CatholicConnect.Diocese.Infrastructure.Interfaces.LegacyDiocese
{
    /// <summary>
    /// Repository interface for the link of the signed-in user's diocese to the legacy school system (owner decision O15).
    /// Repository Responsibility:
    /// - Declares the stored procedure call used by LegacyDioceseService; the diocese is always UserContextData.DioceseId of the token.
    /// </summary>
    public interface ILegacyDioceseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the legacy link of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell the guard of the legacy forwarder as which legacy diocese and user a call is made.
        /// Request Flow: ILegacyDioceseService.GetForwardAccessAsync() -> ILegacyDioceseRepository.GetLegacyLinkAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The diocese is UserContextData.DioceseId, never a value from the request.
        /// Repository Interaction: Runs StoredProcedure.LegacyLinkGet.
        /// Response Details: The link, or null when the diocese is not linked, closed or deleted.
        /// </remarks>
        /// <returns>The link or null.</returns>
        Task<LegacyDioceseLinkResult?> GetLegacyLinkAsync();

        #endregion GET Methods
    }
}
