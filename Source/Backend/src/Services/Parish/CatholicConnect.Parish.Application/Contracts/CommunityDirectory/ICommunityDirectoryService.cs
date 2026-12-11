namespace CatholicConnect.Parish.Application.Contracts.CommunityDirectory
{
    /// <summary>
    /// Service contract of the read-only Community Directory of the signed-in user's parish (menu Community Directory under Parish, feature 311).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the directory counts, lists, tabs and search; nothing is written.
    /// </summary>
    public interface ICommunityDirectoryService
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the directory of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the count tiles of the Community Directory page.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectorySummary() -> ICommunityDirectoryService.GetSummaryAsync() -> ICommunityDirectoryRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish is the token's; zero counts when the procedure returns no row.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the counts.</returns>
        Task<ResultArgs> GetSummaryAsync();

        /// <summary>
        /// Returns one page of the families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Families list of the Community Directory page.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectoryFamilies() -> ICommunityDirectoryService.GetFamilyListAsync() -> ICommunityDirectoryRepository.GetFamilyListAsync().
        /// Validation Details: CommunityDirectoryFamilyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetFamilyListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFamilyListAsync(CommunityDirectoryFamilyQueryDTO query);

        /// <summary>
        /// Returns one page of the staff of the signed-in user's parish who are not archived.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Staff list of the Community Directory page.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectoryStaff() -> ICommunityDirectoryService.GetStaffListAsync() -> ICommunityDirectoryRepository.GetStaffListAsync().
        /// Validation Details: CommunityDirectoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetStaffListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStaffListAsync(CommunityDirectoryQueryDTO query);

        /// <summary>
        /// Returns one page of the associations, councils or communities of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations, Councils and Communities lists of the Community Directory page.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectoryMinistries() -> ICommunityDirectoryService.GetMinistryListAsync() -> ICommunityDirectoryRepository.GetMinistryListAsync().
        /// Validation Details: CommunityDirectoryMinistryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetMinistryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ministry kind, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMinistryListAsync(CommunityDirectoryMinistryQueryDTO query);

        /// <summary>
        /// Returns the Parish tab: the parish, its clergy and its recurring Mass times.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish tab of the Community Directory page.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectoryParish() -> ICommunityDirectoryService.GetParishAsync() -> ICommunityDirectoryRepository.GetParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish is the token's; nothing is written.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetParishAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the data.</returns>
        Task<ResultArgs> GetParishAsync();

        /// <summary>
        /// Returns the active councils of the parish with their active members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Council tab.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectoryCouncils() -> ICommunityDirectoryService.GetCouncilsAsync() -> ICommunityDirectoryRepository.GetCouncilsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish is the token's; nothing is written.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetCouncilsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the data.</returns>
        Task<ResultArgs> GetCouncilsAsync();

        /// <summary>
        /// Returns the next and the last council meetings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Meetings card of the Parish Council tab.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectoryMeetings() -> ICommunityDirectoryService.GetMeetingsAsync() -> ICommunityDirectoryRepository.GetMeetingsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish is the token's; nothing is written.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetMeetingsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the data.</returns>
        Task<ResultArgs> GetMeetingsAsync();

        /// <summary>
        /// Returns the active schools of the parish with their active staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the School tab.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectorySchools() -> ICommunityDirectoryService.GetSchoolsAsync() -> ICommunityDirectoryRepository.GetSchoolsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish is the token's; nothing is written.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetSchoolsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the data.</returns>
        Task<ResultArgs> GetSchoolsAsync();

        /// <summary>
        /// Searches the families, staff, associations, councils and communities of the parish by name.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the results of the search box of the Community Directory page.
        /// Request Flow: CommunityDirectoryController.SearchCommunityDirectory() -> ICommunityDirectoryService.SearchAsync() -> ICommunityDirectoryRepository.SearchAsync().
        /// Validation Details: CommunityDirectoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The parish is the token's; nothing is written. Passes the query on as given.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.SearchAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search text and the paging.</param>
        /// <returns>ResultArgs containing the data.</returns>
        Task<ResultArgs> SearchAsync(CommunityDirectoryQueryDTO query);

        /// <summary>
        /// Returns the first letters of the family names of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable the A to Z buttons of the Members tab.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectoryLetters() -> ICommunityDirectoryService.GetLettersAsync() -> ICommunityDirectoryRepository.GetLettersAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish is the token's; nothing is written.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetLettersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the data.</returns>
        Task<ResultArgs> GetLettersAsync();

        #endregion GET Methods
    }
}
