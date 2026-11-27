namespace CatholicConnect.Diocese.Application.Contracts.Ministry
{
    /// <summary>
    /// Service contract for the ministry bodies (council, commissions, communities, associations) of the Diocese microservice. One implementation serves the four controllers; each
    /// call names its kind.
    /// Service Responsibility:
    /// - Declares the business operations the four ministry controllers call; every operation is limited to the signed-in user's diocese.
    /// </summary>
    public interface IMinistryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the bodies of a kind in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The list of a ministry screen (server-side paging, search and sort).
        /// Request Flow: Controller GET -> IMinistryService.GetMinistryListAsync() -> IMinistryRepository.GetMinistryListAsync().
        /// Validation Details: MinistryQueryDTOValidator runs before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given.
        /// Repository Interaction: Calls IMinistryRepository.GetMinistryListAsync().
        /// Response Details: Success with a PagedResult of MinistrySummaryResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMinistryListAsync(MinistryKind kind, MinistryQueryDTO query);

        /// <summary>
        /// Returns one page of every ministry body of the diocese, all kinds or one.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Ministries" page (server-side paging, search, sort and a kind filter).
        /// Request Flow: MinistryOverviewController.GetMinistryOverview() -> IMinistryService.GetAllMinistryListAsync() -> IMinistryRepository.GetAllMinistryListAsync().
        /// Validation Details: MinistryOverviewQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the kind, paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IMinistryRepository.GetAllMinistryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAllMinistryListAsync(MinistryOverviewQueryDTO query);

        /// <summary>
        /// Returns one body of a kind with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a ministry screen.
        /// Request Flow: Controller GET -> IMinistryService.GetMinistryByIdAsync() -> IMinistryRepository.GetMinistryByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A body of another diocese or another kind, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMinistryRepository.GetMinistryByIdAsync().
        /// Response Details: Success with a MinistryResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>ResultArgs containing the body.</returns>
        Task<ResultArgs> GetMinistryByIdAsync(MinistryKind kind, int id);

        /// <summary>
        /// Returns the office-bearer roles and the people a member may be chosen from.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member form of a ministry screen.
        /// Request Flow: Controller GET -> IMinistryService.GetMinistryOptionsAsync() -> IMinistryRepository.GetMinistryOptionsAsync().
        /// Validation Details: MinistryPersonQueryDTOValidator runs before the action; the request must carry a user.
        /// Business Logic: Passes the search prefix and the row count on as given.
        /// Repository Interaction: Calls IMinistryRepository.GetMinistryOptionsAsync().
        /// Response Details: Success with a MinistryOptionsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The search prefix and the number of rows.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetMinistryOptionsAsync(MinistryKind kind, MinistryPersonQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a body with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an add form.
        /// Request Flow: Controller POST -> IMinistryService.AddMinistryAsync() -> IMinistryRepository.AddMinistryAsync().
        /// Validation Details: MinistryDTOValidator runs before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a duplicate name is Conflict; a member rule is UnprocessableEntity naming the member.
        /// Repository Interaction: Calls IMinistryRepository.AddMinistryAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The values of the new body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddMinistryAsync(MinistryKind kind, MinistryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a body and, when a list is sent, its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an edit form.
        /// Request Flow: Controller PUT -> IMinistryService.UpdateMinistryAsync() -> IMinistryRepository.UpdateMinistryAsync().
        /// Validation Details: MinistryUpdateDTOValidator runs before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate name is Conflict; a member rule is UnprocessableEntity naming the member.
        /// Repository Interaction: Calls IMinistryRepository.UpdateMinistryAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a body and its members (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a ministry list.
        /// Request Flow: Controller DELETE -> IMinistryService.DeleteMinistryAsync() -> IMinistryRepository.DeleteMinistryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found.".
        /// Repository Interaction: Calls IMinistryRepository.DeleteMinistryAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMinistryAsync(MinistryKind kind, int id);

        #endregion DELETE Methods
    }
}
