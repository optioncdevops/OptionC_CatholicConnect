namespace CatholicConnect.Event.Application.Contracts.OrganizationProfile
{
    /// <summary>
    /// Service contract for the organization profile of the Event microservice.
    /// Acts as the business-logic layer between OrganizationProfileController and IOrganizationProfileRepository.
    /// Responsibility:
    /// - Declares the get, options and save operations of the profile of the signed-in user's parish.
    /// </summary>
    public interface IOrganizationProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the organization profile of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organization Profile form.
        /// Request Flow: OrganizationProfileController.GetOrganizationProfile() -> IOrganizationProfileService.GetOrganizationProfileAsync() -> IOrganizationProfileRepository.GetOrganizationProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish without a saved profile gets one pre-filled from the parish record.
        /// Repository Interaction: Calls IOrganizationProfileRepository.GetOrganizationProfileAsync().
        /// Response Details: Success with the profile; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        Task<ResultArgs> GetOrganizationProfileAsync();

        /// <summary>
        /// Returns the countries, the states of one country, the industries and the business types.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dependent Country and State selects.
        /// Request Flow: OrganizationProfileController.GetOrganizationProfileOptions() -> IOrganizationProfileService.GetOrganizationProfileOptionsAsync() -> IOrganizationProfileRepository.GetOrganizationProfileOptionsAsync().
        /// Validation Details: OrganizationProfileOptionsQueryDTOValidator ran before the action.
        /// Business Logic: Small global lists returned whole.
        /// Repository Interaction: Calls IOrganizationProfileRepository.GetOrganizationProfileOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The country whose states are listed.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOrganizationProfileOptionsAsync(OrganizationProfileOptionsQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the organization profile of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Organization Profile form.
        /// Request Flow: OrganizationProfileController.SaveOrganizationProfile() -> IOrganizationProfileService.SaveOrganizationProfileAsync() -> IOrganizationProfileRepository.SaveOrganizationProfileAsync().
        /// Validation Details: OrganizationProfileDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome; the state must belong to the country and is required when the country has states.
        /// Repository Interaction: Calls IOrganizationProfileRepository.SaveOrganizationProfileAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveOrganizationProfileAsync(OrganizationProfileDTO input);

        #endregion PUT Methods
    }
}
