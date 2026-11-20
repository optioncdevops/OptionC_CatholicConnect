namespace CatholicConnect.Donor.Infrastructure.Interfaces.Organization
{
    /// <summary>
    /// Repository interface of the organisations of the SuperAdmin (Donor.usp_Organization_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by OrganizationService; the signed-in user of the token is stamped as the creator.
    /// </summary>
    public interface IOrganizationRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation list.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the SuperAdmin.
        /// Request Flow: OrganizationService.GetListAsync() -> IOrganizationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.Five, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<OrganizationListResult>> GetListAsync(OrganizationQueryDTO query);

        /// <summary>
        /// Returns every field of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation form in edit mode.
        /// Request Flow: OrganizationService.GetByIdAsync() -> IOrganizationRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.Four.
        /// Response Details: The organisation, or null when unknown.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The organisation, or null.</returns>
        Task<OrganizationDetailResult?> GetByIdAsync(int organizationId);

        /// <summary>
        /// Returns the stored logo file name of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo download.
        /// Request Flow: OrganizationService.GetLogoAsync() -> IOrganizationRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.Four (column FileName).
        /// Response Details: The file name row, or null when the organisation is unknown.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The file name row, or null.</returns>
        Task<StoredFileResult?> GetLogoFileNameAsync(int organizationId);

        /// <summary>
        /// Returns one page of the organisation access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation access rights page.
        /// Request Flow: OrganizationService.GetAccessRightsAsync() -> IOrganizationRepository.GetAccessRightsAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Only organisations whose licence has not ended.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.Six, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<OrganizationBaseResult>> GetAccessRightsAsync(OrganizationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an organisation and its first Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Organization.
        /// Request Flow: OrganizationService.CreateAsync() -> IOrganizationRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The signed-in SuperAdmin is the creator; the password is encrypted in SQL Server.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome and the new organisation id.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<OrganizationSaveResult> CreateAsync(OrganizationCreateDTO input);

        /// <summary>
        /// Records the stored logo file name of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload.
        /// Request Flow: OrganizationService.UploadLogoAsync() -> IOrganizationRepository.SetLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.Eight.
        /// Response Details: The outcome and the file name it replaced.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <param name="fileName">The server-generated file name.</param>
        /// <returns>The outcome.</returns>
        Task<OrganizationLogoResult> SetLogoAsync(int organizationId, string fileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Organization.
        /// Request Flow: OrganizationService.UpdateAsync() -> IOrganizationRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The signed-in SuperAdmin is the creator of a membership the update adds.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.Two.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<OrganizationSaveResult> UpdateAsync(OrganizationUpdateDTO input);

        /// <summary>
        /// Saves the organisation access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the organisation access rights.
        /// Request Flow: OrganizationService.SaveAccessRightsAsync() -> IOrganizationRepository.SaveAccessRightsAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The rows (Donor and Event access) travel as the table type Donor.OrganizationAccessRightList.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId DefaultNumber.Seven.
        /// Response Details: The outcome and the rows changed.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The outcome.</returns>
        Task<AccessSaveResult> SaveAccessRightsAsync(OrganizationAccessDTO input);

        #endregion PUT Methods
    }
}
