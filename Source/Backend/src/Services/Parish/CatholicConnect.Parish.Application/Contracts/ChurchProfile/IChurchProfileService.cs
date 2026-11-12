namespace CatholicConnect.Parish.Application.Contracts.ChurchProfile
{
    /// <summary>
    /// Service contract for the Diocese and Vicariate pages of the Parish microservice (read only). Acts as the business-logic layer between
    /// ChurchProfileController and IChurchProfileRepository.
    /// Responsibility:
    /// - Declares the two reads and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IChurchProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the diocese of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Diocese page.
        /// Request Flow: ChurchProfileController.GetDiocese() -> IChurchProfileService.GetDioceseAsync() -> IChurchProfileRepository.GetDioceseAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that is gone answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IChurchProfileRepository.GetDioceseAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the diocese; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the diocese.</returns>
        Task<ResultArgs> GetDioceseAsync();

        /// <summary>
        /// Returns the vicariate of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate page.
        /// Request Flow: ChurchProfileController.GetVicariate() -> IChurchProfileService.GetVicariateAsync() -> IChurchProfileRepository.GetVicariateAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish without a vicariate answers NotFound with "The Parish Has No Vicariate." (the page shows an empty state).
        /// Repository Interaction: Calls IChurchProfileRepository.GetVicariateAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the vicariate; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the vicariate.</returns>
        Task<ResultArgs> GetVicariateAsync();

        #endregion GET Methods
    }
}
