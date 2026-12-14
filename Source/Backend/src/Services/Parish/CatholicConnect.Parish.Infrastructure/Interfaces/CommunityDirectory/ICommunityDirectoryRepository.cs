namespace CatholicConnect.Parish.Infrastructure.Interfaces.CommunityDirectory
{
    /// <summary>
    /// Repository interface of the read-only Community Directory of the signed-in user's parish (menu Community Directory, feature 311).
    /// Repository Responsibility:
    /// - Declares the Parish.usp_CommunityDirectory_Get calls (summary, families, staff, ministries) used by CommunityDirectoryService; only Result DTOs leave this layer.
    /// </summary>
    public interface ICommunityDirectoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the directory of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the count tiles of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetSummaryAsync() -> ICommunityDirectoryRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Live rows only; the parish is UserContextData.ParishId (the token's).
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.One (summary) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The counts, or null when the procedure returns no row.
        /// </remarks>
        ///         /// <returns>The counts.</returns>
        Task<CommunityDirectorySummaryResult?> GetSummaryAsync();

        /// <summary>
        /// Reads one page of the families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Families list of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetFamilyListAsync() -> ICommunityDirectoryRepository.GetFamilyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Two (families) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryFamilyResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CommunityDirectoryFamilyResult>> GetFamilyListAsync(CommunityDirectoryFamilyQueryDTO query);

        /// <summary>
        /// Reads one page of the staff of the signed-in user's parish who are not archived.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Staff list of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetStaffListAsync() -> ICommunityDirectoryRepository.GetStaffListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Three (staff) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryStaffResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CommunityDirectoryStaffResult>> GetStaffListAsync(CommunityDirectoryQueryDTO query);

        /// <summary>
        /// Reads one page of the associations, councils or communities of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations, Councils and Communities lists of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetMinistryListAsync() -> ICommunityDirectoryRepository.GetMinistryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, the kind, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Four (ministries) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryMinistryResult.
        /// </remarks>
        /// <param name="query">The ministry kind, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CommunityDirectoryMinistryResult>> GetMinistryListAsync(CommunityDirectoryMinistryQueryDTO query);

        /// <summary>
        /// Reads the Parish tab: the parish, its clergy and its recurring Mass times.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish tab of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetParishAsync() -> ICommunityDirectoryRepository.GetParishAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; three result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The parish (null when not found), the clergy and the Mass times.
        /// </remarks>
        /// <returns>The Parish tab.</returns>
        Task<CommunityDirectoryParishResult> GetParishAsync();

        /// <summary>
        /// Reads the active councils of the parish with their active members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Council tab.
        /// Request Flow: ICommunityDirectoryService.GetCouncilsAsync() -> ICommunityDirectoryRepository.GetCouncilsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; the councils, then their members, put under their council.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The councils in name order, each with its members in role order.
        /// </remarks>
        /// <returns>The councils.</returns>
        Task<List<CommunityDirectoryCouncilResult>> GetCouncilsAsync();

        /// <summary>
        /// Reads the next and the last council meetings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Meetings card of the Parish Council tab.
        /// Request Flow: ICommunityDirectoryService.GetMeetingsAsync() -> ICommunityDirectoryRepository.GetMeetingsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; at most six upcoming and six past meetings.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The upcoming meetings first, then the past ones.
        /// </remarks>
        /// <returns>The meetings.</returns>
        Task<List<CommunityDirectoryMeetingResult>> GetMeetingsAsync();

        /// <summary>
        /// Reads the active schools of the parish with their active staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the School tab.
        /// Request Flow: ICommunityDirectoryService.GetSchoolsAsync() -> ICommunityDirectoryRepository.GetSchoolsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; elementary and high schools located in, sponsored by or linked to the parish, then their staff, put under their school.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Eight through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The schools in name order, each with its staff.
        /// </remarks>
        /// <returns>The schools.</returns>
        Task<List<CommunityDirectorySchoolResult>> GetSchoolsAsync();

        /// <summary>
        /// Searches the families, staff, associations, councils and communities of the parish by name.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the results of the search box of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.SearchAsync() -> ICommunityDirectoryRepository.SearchAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; a blank search finds nothing; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectorySearchResult.
        /// </remarks>
        /// <param name="query">The search text and the paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CommunityDirectorySearchResult>> SearchAsync(CommunityDirectoryQueryDTO query);

        /// <summary>
        /// Reads the first letters of the family names of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable the A to Z buttons of the Members tab that have families.
        /// Request Flow: ICommunityDirectoryService.GetLettersAsync() -> ICommunityDirectoryRepository.GetLettersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; upper-case letters A to Z in order.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Ten through IDapperHandler.QueryAsync.
        /// Response Details: The letters.
        /// </remarks>
        /// <returns>The letters.</returns>
        Task<List<string>> GetLettersAsync();

        /// <summary>
        /// Reads the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Listing card of the Members tab.
        /// Request Flow: ICommunityDirectoryService.GetMyListingAsync() -> ICommunityDirectoryRepository.GetMyListingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The family of the token's user in the token's parish; the defaults when the household never saved its choices.
        /// Repository Interaction: Runs StoredProcedure.FamilyDirectoryListingManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The choices, or null when the user belongs to no family of the parish.
        /// </remarks>
        /// <returns>The choices or null.</returns>
        Task<CommunityDirectoryListingResult?> GetMyListingAsync();

        /// <summary>
        /// Reads the "Who to contact for..." list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the "Who To Contact For" card of the Parish tab and the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.GetContactListAsync() -> ICommunityDirectoryRepository.GetContactListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The token's parish, at most 50 rows by order and topic; the signed-in user is never offered a message to themselves.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Five through IDapperHandler.QueryAsync.
        /// Response Details: The rows, possibly none.
        /// </remarks>
        /// <returns>The rows.</returns>
        Task<List<DirectoryContactListResult>> GetContactListAsync();

        /// <summary>
        /// Reads one "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a topic.
        /// Request Flow: ICommunityDirectoryService.GetContactByIdAsync() -> ICommunityDirectoryRepository.GetContactByIdAsync() -> SQL Server.
        /// Validation Details: None; the key was validated before the action ran.
        /// Business Logic: A row of another parish or a deleted row is not found.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The row, or null.
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The row or null.</returns>
        Task<DirectoryContactResult?> GetContactByIdAsync(int id);

        /// <summary>
        /// Reads the people a topic may write to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message To select of the topic form.
        /// Request Flow: ICommunityDirectoryService.GetContactOptionListAsync() -> ICommunityDirectoryRepository.GetContactOptionListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish priest, the clergy and the staff of the token's parish with an active sign-in, by name.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The people, possibly none.
        /// </remarks>
        /// <returns>The people.</returns>
        Task<List<DirectoryContactOptionResult>> GetContactOptionListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a "Who to contact for..." topic to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a new topic of the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.AddContactAsync() -> ICommunityDirectoryRepository.AddContactAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: One topic once per parish, at most 50 rows, the message person a priest or staff member of the parish who signs in (all checked by the procedure).
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new id, or -1, -2, -3.
        /// </remarks>
        /// <param name="input">The topic.</param>
        /// <returns>The procedure's result code.</returns>
        Task<int> AddContactAsync(DirectoryContactDTO input);

        /// <summary>
        /// Tells a ministry or group of the signed-in user's parish that the user is interested ("I'm Interested", script 880).
        /// </summary>
        /// <remarks>
        /// Purpose: Send the interest of the Ministries and Groups tabs of the Community Directory.
        /// Request Flow: ICommunityDirectoryService.ExpressInterestAsync() -> ICommunityDirectoryRepository.ExpressInterestAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The procedure checks that the ministry is an active ministry or group of the parish, that the user does not serve in it and has not told it
        /// before, then writes the interest and a portal message to the first leader who signs in (or the parish office) with a notification, in one transaction.
        /// Repository Interaction: Runs StoredProcedure.MinistryInterestManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new id, or 0, -1, -2.
        /// </remarks>
        /// <param name="input">The ministry and the optional note.</param>
        /// <returns>The procedure's result code.</returns>
        Task<int> ExpressInterestAsync(MinistryInterestDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the switches of the My Listing card.
        /// Request Flow: ICommunityDirectoryService.SaveMyListingAsync() -> ICommunityDirectoryRepository.SaveMyListingAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The family of the token's user in the token's parish; inserted or updated in one locked transaction.
        /// Repository Interaction: Runs StoredProcedure.FamilyDirectoryListingManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 saved, 0 the user belongs to no family of the parish.
        /// </remarks>
        /// <param name="input">The seven switches.</param>
        /// <returns>The procedure's result code.</returns>
        Task<int> SaveMyListingAsync(CommunityDirectoryListingDTO input);

        /// <summary>
        /// Updates a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an edited topic of the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.UpdateContactAsync() -> ICommunityDirectoryRepository.UpdateContactAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The row must belong to the token's parish; the topic stays unique; the message person as on an add.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1, 0 not found, -1, -3.
        /// </remarks>
        /// <param name="input">The topic and its row.</param>
        /// <returns>The procedure's result code.</returns>
        Task<int> UpdateContactAsync(DirectoryContactUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove a topic from the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.DeleteContactAsync() -> ICommunityDirectoryRepository.DeleteContactAsync() -> SQL Server.
        /// Validation Details: None; the key was validated before the action ran.
        /// Business Logic: The row must belong to the token's parish.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The procedure's result code.</returns>
        Task<int> DeleteContactAsync(int id);

        #endregion DELETE Methods
    }
}
