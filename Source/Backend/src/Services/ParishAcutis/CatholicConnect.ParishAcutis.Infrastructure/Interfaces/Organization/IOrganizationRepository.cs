namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Organization
{
    /// <summary>
    /// Data access of the Donor and Event organisations, which live in optionccom_ed (ParishAcutis.usp_Organization_Manage through IEdDapperHandler).
    /// </summary>
    public interface IOrganizationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organizations list.
        /// Request Flow: IOrganizationService.GetOrganizationListAsync() -> IOrganizationRepository.GetOrganizationListAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Five (get list) through IEdDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OrganizationListResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<OrganizationListResult>> GetOrganizationListAsync(OrganizationQueryDTO query);

        /// <summary>
        /// Reads one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the organisation form.
        /// Request Flow: IOrganizationService.GetOrganizationByIdAsync() -> IOrganizationRepository.GetOrganizationByIdAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: An unknown id gives no row.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Four (get by id) through IEdDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The organisation, or null.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The organisation or null.</returns>
        Task<OrganizationResult?> GetOrganizationByIdAsync(int organizationId);

        /// <summary>
        /// Reads the states and countries of the organisation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the State and Country selects with the lists of optionccom_ed (the values the procedure checks).
        /// Request Flow: IOrganizationService.GetOrganizationOptionsAsync() -> IOrganizationRepository.GetOrganizationOptionsAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Eight (form options) through IEdDapperHandler.QueryMultipleAsync.
        /// Response Details: The states and the countries.
        /// </remarks>
        /// <returns>The two lists.</returns>
        Task<OrganizationOptionsResult> GetOrganizationOptionsAsync();

        /// <summary>
        /// Reads one page of the organisations whose Donor licence has not ended, with their access.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organization Access Rights list.
        /// Request Flow: IOrganizationService.GetAccessRightListAsync() -> IOrganizationRepository.GetAccessRightListAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Six (access-rights list) through IEdDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OrganizationAccessResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<OrganizationAccessResult>> GetAccessRightListAsync(OrganizationQueryDTO query);

        /// <summary>
        /// Reads the stored file name of an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the logo file to send.
        /// Request Flow: IOrganizationService.GetPublicOrganizationLogoAsync() -> IOrganizationRepository.GetLogoFileNameAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: Null when the organisation is unknown or dbo.Organizations.Logo is empty.
        /// Repository Interaction: Runs QueryText.OrganizationLogoGet through IEdDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The file name or null.</returns>
        Task<string?> GetLogoFileNameAsync(int organizationId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an organisation with its first Admin account.
        /// </summary>
        /// <remarks>
        /// Purpose: The add of the organisation form.
        /// Request Flow: IOrganizationService.AddOrganizationAsync() -> IOrganizationRepository.AddOrganizationAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: Passes the typed password to the procedure, which encrypts it in SQL Server; the procedure stores the new rows as created by -1 (legacy).
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.One (create) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome code and the new id.
        /// </remarks>
        /// <param name="input">The organisation, its e-mail and the Admin password.</param>
        /// <returns>The outcome and the organisation id.</returns>
        Task<OrganizationSaveResult> AddOrganizationAsync(OrganizationCreateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit of the organisation form.
        /// Request Flow: IOrganizationService.UpdateOrganizationAsync() -> IOrganizationRepository.UpdateOrganizationAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: A membership the update may add is created by -1 (legacy), set by the procedure.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Two (update) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome code and the organisation id.
        /// </remarks>
        /// <param name="input">The organisation identifier and its columns.</param>
        /// <returns>The outcome and the organisation id.</returns>
        Task<OrganizationSaveResult> UpdateOrganizationAsync(OrganizationUpdateDTO input);

        /// <summary>
        /// Saves the Donor and Event access of a page of organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the Organization Access Rights page.
        /// Request Flow: IOrganizationService.SaveAccessRightsAsync() -> IOrganizationRepository.SaveAccessRightsAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The rows go as the table type StoredProcedure.OrganizationAccessRightType; only organisations whose licence has not ended change.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Seven (save access rights) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the number of organisations changed.
        /// </remarks>
        /// <param name="input">The rows to save.</param>
        /// <returns>The outcome and the rows changed.</returns>
        Task<OrganizationAccessSaveResult> SaveAccessRightsAsync(OrganizationAccessDTO input);

        /// <summary>
        /// Records the stored file name of an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form.
        /// Request Flow: IOrganizationService.SaveOrganizationLogoAsync() -> IOrganizationRepository.SetLogoAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: Writes dbo.Organizations.Logo and LastUpdatedDate (the table has no updater column); outcome 2 for an unknown organisation.
        /// Repository Interaction: Runs QueryText.OrganizationLogoSet through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the replaced file name.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome and the replaced file name.</returns>
        Task<OrganizationLogoSaveResult> SetLogoAsync(int organizationId, string fileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Clears an organisation's logo file name.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Logo of the organisation form.
        /// Request Flow: IOrganizationService.DeleteOrganizationLogoAsync() -> IOrganizationRepository.ClearLogoAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: Sets dbo.Organizations.Logo to NULL; outcome 2 when the organisation is unknown or has no logo.
        /// Repository Interaction: Runs QueryText.OrganizationLogoClear through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the removed file name.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The outcome and the removed file name.</returns>
        Task<OrganizationLogoSaveResult> ClearLogoAsync(int organizationId);

        #endregion DELETE Methods
    }
}
