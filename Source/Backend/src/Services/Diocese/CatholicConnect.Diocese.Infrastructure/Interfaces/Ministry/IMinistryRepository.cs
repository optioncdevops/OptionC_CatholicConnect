namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Ministry
{
    /// <summary>
    /// Repository interface for the ministry bodies (council, commissions, communities, associations) of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Ministry_Manage calls used by MinistryService; the kind is the caller's, the diocese and the audit user come from UserContextData.
    /// </summary>
    public interface IMinistryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the bodies of a kind in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the list of a ministry screen.
        /// Request Flow: IMinistryService.GetMinistryListAsync() -> IMinistryRepository.GetMinistryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the kind, paging, search and sort and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistrySummaryResult.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistrySummaryResult>> GetMinistryListAsync(MinistryKind kind, MinistryQueryDTO query);

        /// <summary>
        /// Returns one page of every ministry body of the diocese, all kinds or one, with the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the "Ministries" page.
        /// Request Flow: IMinistryService.GetAllMinistryListAsync() -> IMinistryRepository.GetAllMinistryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the optional kind, paging, search and sort and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MinistryListAll through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryOverviewResult.
        /// </remarks>
        /// <param name="query">The kind, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryOverviewResult>> GetAllMinistryListAsync(MinistryOverviewQueryDTO query);

        /// <summary>
        /// Reads one body of a kind with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a ministry screen.
        /// Request Flow: IMinistryService.GetMinistryByIdAsync() -> IMinistryRepository.GetMinistryByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the kind and UserContextData.DioceseId, so a body of another diocese or kind is not found.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Four (get) through IDapperHandler.QueryMultipleAsync (the body, then its members).
        /// Response Details: The body with its members, or null.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>The body or null.</returns>
        Task<MinistryResult?> GetMinistryByIdAsync(MinistryKind kind, int id);

        /// <summary>
        /// Reads the office-bearer roles and the people a member may be chosen from.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member form of a ministry screen.
        /// Request Flow: IMinistryService.GetMinistryOptionsAsync() -> IMinistryRepository.GetMinistryOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the search prefix and the number of rows; the procedure returns only active accounts of the diocese.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The roles and the people.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The search prefix and the number of rows.</param>
        /// <returns>The lists.</returns>
        Task<MinistryOptionsResult> GetMinistryOptionsAsync(MinistryKind kind, MinistryPersonQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a body with its first members, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an add form.
        /// Request Flow: IMinistryService.AddMinistryAsync() -> IMinistryRepository.AddMinistryAsync() -> SQL Server.
        /// Validation Details: None; the service and the validators checked the shape, the procedure checks the data.
        /// Business Logic: Passes the members as one JSON array, UserContextData.DioceseId and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: the new id or a negative code, and the member a code is about.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The values of the new body.</param>
        /// <returns>The outcome.</returns>
        Task<MinistryOutcomeResult> AddMinistryAsync(MinistryKind kind, MinistryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a body and, when a list is sent, its members, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an edit form.
        /// Request Flow: IMinistryService.UpdateMinistryAsync() -> IMinistryRepository.UpdateMinistryAsync() -> SQL Server.
        /// Validation Details: None; the service and the validators checked the shape, the procedure checks the data.
        /// Business Logic: Passes the members as one JSON array (NULL leaves them as they are), UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: 1, 0 or a negative code, and the member a code is about.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        Task<MinistryOutcomeResult> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a body and its members (soft delete), in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a ministry list.
        /// Request Flow: IMinistryService.DeleteMinistryAsync() -> IMinistryRepository.DeleteMinistryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: 1 or 0 (not found).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MinistryOutcomeResult> DeleteMinistryAsync(MinistryKind kind, int id);

        #endregion DELETE Methods
    }
}
