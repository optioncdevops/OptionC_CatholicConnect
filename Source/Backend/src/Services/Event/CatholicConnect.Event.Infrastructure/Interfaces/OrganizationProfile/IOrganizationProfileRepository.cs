namespace CatholicConnect.Event.Infrastructure.Interfaces.OrganizationProfile
{
    /// <summary>
    /// Repository interface for the organization profile of the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_OrganizationProfile_Manage used by OrganizationProfileService.
    /// </summary>
    public interface IOrganizationProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the organization profile of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organization Profile form.
        /// Request Flow: IOrganizationProfileService.GetOrganizationProfileAsync() -> IOrganizationProfileRepository.GetOrganizationProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish without a saved profile gets one pre-filled from dbo.Parish.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (get) of Event.usp_OrganizationProfile_Manage.
        /// Response Details: The profile, or null when the parish does not exist.
        /// </remarks>
        /// <returns>The profile or null.</returns>
        Task<OrganizationProfileResult?> GetOrganizationProfileAsync();

        /// <summary>
        /// Reads the countries, the states of one country, the industries and the business types.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dependent Country and State selects.
        /// Request Flow: IOrganizationProfileService.GetOrganizationProfileOptionsAsync() -> IOrganizationProfileRepository.GetOrganizationProfileOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Small global lists returned whole.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (options) of Event.usp_OrganizationProfile_Manage.
        /// Response Details: The two lists.
        /// </remarks>
        /// <param name="query">The country whose states are listed.</param>
        /// <returns>The lists.</returns>
        Task<OrganizationProfileOptionsResult> GetOrganizationProfileOptionsAsync(OrganizationProfileOptionsQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the organization profile of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Organization Profile form.
        /// Request Flow: IOrganizationProfileService.SaveOrganizationProfileAsync() -> IOrganizationProfileRepository.SaveOrganizationProfileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure inserts or updates by the parish and checks the state against the country.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (save) of Event.usp_OrganizationProfile_Manage.
        /// Response Details: The outcome row: 1 or an OrganizationProfileSaveStatus.
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>The outcome of the save.</returns>
        Task<OrganizationProfileSaveResult> SaveOrganizationProfileAsync(OrganizationProfileDTO input);

        #endregion PUT Methods
    }
}
