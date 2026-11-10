namespace CatholicConnect.Diocese.Application.Contracts.Diocese
{
    /// <summary>
    /// Service contract for the diocese details screen of the Diocese microservice.
    /// Acts as the business-logic layer between DioceseController and IDioceseRepository; the diocese is always the signed-in user's own.
    /// </summary>
    public interface IDioceseService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese details form.
        /// Request Flow: DioceseController.GetDiocese() -> IDioceseService.GetDioceseAsync() -> IDioceseRepository.GetDioceseAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A missing or deleted diocese answers NotFound.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseAsync().
        /// Response Details: ResultArgs with a DioceseResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the diocese.</returns>
        Task<ResultArgs> GetDioceseAsync();

        /// <summary>
        /// Returns the lists of the diocese details form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the people, country and state lists.
        /// Request Flow: DioceseController.GetDioceseOptions() -> IDioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None besides wrapping the lists.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseOptionsAsync().
        /// Response Details: ResultArgs with a DioceseOptionsResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetDioceseOptionsAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the diocese details form.
        /// Request Flow: DioceseController.UpdateDiocese() -> IDioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync().
        /// Validation Details: DioceseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure result: a name that another diocese already has is Conflict, a person not valid for the diocese or a state outside the country is UnprocessableEntity.
        /// Repository Interaction: Calls IDioceseRepository.UpdateDioceseAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The editable columns.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateDioceseAsync(DioceseDTO input);

        #endregion PUT Methods
    }
}
