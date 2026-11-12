namespace CatholicConnect.Parish.Infrastructure.Interfaces.ChurchProfile
{
    /// <summary>
    /// Repository interface for the Diocese and Vicariate pages of the Parish microservice (read only).
    /// Repository Responsibility:
    /// - Declares the Parish.usp_ChurchProfile_Get calls used by ChurchProfileService; the parish is always the signed-in user's; only Result DTOs leave this layer.
    /// </summary>
    public interface IChurchProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the diocese of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Diocese page.
        /// Request Flow: IChurchProfileService.GetDioceseAsync() -> IChurchProfileRepository.GetDioceseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The diocese with its bishop and the parish, mission parish and vicariate counts; null when the parish is gone.
        /// Repository Interaction: Runs StoredProcedure.ChurchProfileGet with ActionId DefaultNumber.One (diocese) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The diocese, or null.
        /// </remarks>
        /// <returns>The diocese or null.</returns>
        Task<DioceseProfileResult?> GetDioceseAsync();

        /// <summary>
        /// Reads the vicariate of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate page.
        /// Request Flow: IChurchProfileService.GetVicariateAsync() -> IChurchProfileRepository.GetVicariateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The vicariate with its vicar and counts; null when the parish has no vicariate.
        /// Repository Interaction: Runs StoredProcedure.ChurchProfileGet with ActionId DefaultNumber.Two (vicariate) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The vicariate, or null.
        /// </remarks>
        /// <returns>The vicariate or null.</returns>
        Task<VicariateProfileResult?> GetVicariateAsync();

        #endregion GET Methods
    }
}
