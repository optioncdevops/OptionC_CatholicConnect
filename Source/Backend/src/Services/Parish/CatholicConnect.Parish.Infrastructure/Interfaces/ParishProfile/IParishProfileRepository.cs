namespace CatholicConnect.Parish.Infrastructure.Interfaces.ParishProfile
{
    /// <summary>
    /// Repository interface for the Parish profile pages of the Parish microservice (the profile, its edit, the logo, the pastors).
    /// Repository Responsibility:
    /// - Declares the Parish.usp_ParishProfile_Manage calls used by ParishProfileService; the parish is always the signed-in user's; only Result DTOs leave this layer.
    /// </summary>
    public interface IParishProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the parish of the signed-in user with its clergy, mission parishes office timings, mass schedule, ministries and staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish page and the edit form.
        /// Request Flow: IParishProfileService.GetProfileAsync() -> IParishProfileRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets in one round trip; null when the parish is gone.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The parish with the clergy and the mission parishes, or null.
        /// </remarks>
        /// <returns>The profile or null.</returns>
        Task<ParishProfileDetailResult?> GetProfileAsync();

        /// <summary>
        /// Reads the lists of the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate, Parish Priest, Pastors, clergy, Country and State selects.
        /// Request Flow: IParishProfileService.GetOptionsAsync() -> IParishProfileRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Bounded lists of the diocese returned whole.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Three (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The five lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<ParishProfileOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored logo file name of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo.
        /// Request Flow: IParishProfileService.GetLogoAsync() -> IParishProfileRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish without a logo gives null.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Four (logo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <returns>The file name or null.</returns>
        Task<string?> GetLogoFileNameAsync();

        /// <summary>
        /// Reads the current parish priest and clergy of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Our Pastors page.
        /// Request Flow: IParishProfileService.GetPastorsAsync() -> IParishProfileRepository.GetPastorsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish priest first (IsParishPriest, role name "Parish Priest"), then the clergy (pastors, associate and assistant pastors) by role and name; a bounded list.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Five (pastors) through IDapperHandler.QueryAsync.
        /// Response Details: The clergy.
        /// </remarks>
        /// <returns>The clergy.</returns>
        Task<List<ParishClergyResult>> GetPastorsAsync();

        /// <summary>
        /// Reads the cluster of the parish with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only Cluster card of the Parish page.
        /// Request Flow: IParishProfileService.GetClusterAsync() -> IParishProfileRepository.GetClusterAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets in one round trip; the parish is the signed-in user's; Cluster is null when the parish is in no cluster.
        /// Repository Interaction: Runs StoredProcedure.ParishClusterGet (script 855) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The cluster card.
        /// </remarks>
        /// <returns>The cluster card.</returns>
        Task<ParishClusterDetailResult> GetClusterAsync();

        /// <summary>
        /// Reads one page of the pastor history of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor History grid of the Parish page.
        /// Request Flow: IParishProfileService.GetPastorHistoryAsync() -> IParishProfileRepository.GetPastorHistoryAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The postings of priests to the parish (dbo.PriestHistory), paged, searched and sorted in SQL, newest first by default.
        /// Repository Interaction: Runs StoredProcedure.ParishProfilePastorHistory.
        /// Response Details: A PagedResult of PastorHistoryResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PastorHistoryResult>> GetPastorHistoryAsync(PastorHistoryQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the profile of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishProfileService.UpdateParishAsync() -> IParishProfileRepository.UpdateParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the clergy lists go as JSON arrays.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy and the stored logo name (null keeps the current one; RemoveLogo clears it);
        /// the procedure checks the vicariate, the country and state, the e-mail and the clergy and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous logo file name.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <param name="logoFileName">The name the service stored a new logo under, or null.</param>
        /// <returns>The outcome of the save.</returns>
        Task<ParishProfileSaveResult> UpdateParishAsync(ParishProfileUpdateDTO input, string? logoFileName);

        #endregion PUT Methods
    }
}
