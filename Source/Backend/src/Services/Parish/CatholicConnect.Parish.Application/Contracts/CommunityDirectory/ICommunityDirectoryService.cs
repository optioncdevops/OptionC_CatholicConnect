namespace CatholicConnect.Parish.Application.Contracts.CommunityDirectory
{
    /// <summary>
    /// Service contract of the read-only Community Directory of the signed-in user's parish (menu Community Directory under Parish, feature 311).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the directory counts, lists, tabs and search, the signed-in user's household listing (script 866) and the
    ///   "Who to contact for..." topics of the parish (script 868, kept by a role with Read/Write).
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

        /// <summary>
        /// Returns the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Listing card of the Members tab.
        /// Request Flow: CommunityDirectoryController.GetMyDirectoryListing() -> ICommunityDirectoryService.GetMyListingAsync() -> ICommunityDirectoryRepository.GetMyListingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The family of the token's user in the token's parish (script 866); no data when the user belongs to no family (the card is not shown).
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetMyListingAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the choices or null; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the choices or null.</returns>
        Task<ResultArgs> GetMyListingAsync();

        /// <summary>
        /// Returns the "Who to contact for..." list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the "Who To Contact For" card of the Parish tab and the Directory Contacts page.
        /// Request Flow: CommunityDirectoryController.GetDirectoryContacts() -> ICommunityDirectoryService.GetContactListAsync() -> ICommunityDirectoryRepository.GetContactListAsync().
        /// Validation Details: None (FeatureAccessFilter checked the right on feature 311).
        /// Business Logic: The token's parish (script 868); at most 50 rows by order and topic; CanMessage is false for the signed-in user's own account.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetContactListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the rows; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the rows.</returns>
        Task<ResultArgs> GetContactListAsync();

        /// <summary>
        /// Returns one "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a topic.
        /// Request Flow: CommunityDirectoryController.GetDirectoryContactById() -> ICommunityDirectoryService.GetContactByIdAsync() -> ICommunityDirectoryRepository.GetContactByIdAsync().
        /// Validation Details: DirectoryContactKeyDTOValidator ran before the action.
        /// Business Logic: A row of another parish or a deleted row is not found.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetContactByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the row; NotFound with "No record found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The identifier of the row.</param>
        /// <returns>ResultArgs containing the row.</returns>
        Task<ResultArgs> GetContactByIdAsync(DirectoryContactKeyDTO key);

        /// <summary>
        /// Returns the people a "Who to contact for..." topic may write to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message To select of the topic form.
        /// Request Flow: CommunityDirectoryController.GetDirectoryContactOptions() -> ICommunityDirectoryService.GetContactOptionListAsync() -> ICommunityDirectoryRepository.GetContactOptionListAsync().
        /// Validation Details: None (FeatureAccessFilter checked the right on feature 311).
        /// Business Logic: The parish priest, the clergy and the staff of the token's parish with an active sign-in, by name.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetContactOptionListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the people; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the people.</returns>
        Task<ResultArgs> GetContactOptionListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a "Who to contact for..." topic to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a new topic of the Directory Contacts page.
        /// Request Flow: CommunityDirectoryController.SaveDirectoryContact() -> ICommunityDirectoryService.AddContactAsync() -> ICommunityDirectoryRepository.AddContactAsync().
        /// Validation Details: DirectoryContactDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on feature 311.
        /// Business Logic: The procedure keeps the topic unique in the parish, the list at 50 rows and the message person a priest or staff member of the parish who signs in.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.AddContactAsync().
        /// Response Details: Created with "Saved successfully." and the new id; Conflict (topic exists); UnprocessableEntity (50 topics, or the message person is not allowed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The topic.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddContactAsync(DirectoryContactDTO input);

        /// <summary>
        /// Tells a ministry or group of the signed-in user's parish that the user is interested ("I'm Interested", script 880).
        /// </summary>
        /// <remarks>
        /// Purpose: Send the interest of the Ministries and Groups tabs of the Community Directory.
        /// Request Flow: CommunityDirectoryController.ExpressMinistryInterest() -> ICommunityDirectoryService.ExpressInterestAsync() -> ICommunityDirectoryRepository.ExpressInterestAsync().
        /// Validation Details: MinistryInterestDTOValidator ran before the action; FeatureAccessFilter accepted Read Only on feature 311 (ReadIsEnough).
        /// Business Logic: The leader of the ministry (or the parish office) gets a portal message and a notification; a person tells a ministry once and never one
        /// they serve in.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.ExpressInterestAsync().
        /// Response Details: Created with the thank-you message and the new id; NotFound (no such active ministry or group); Conflict (already told, or already
        /// serving); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The ministry and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ExpressInterestAsync(MinistryInterestDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the switches of the My Listing card.
        /// Request Flow: CommunityDirectoryController.SaveMyDirectoryListing() -> ICommunityDirectoryService.SaveMyListingAsync() -> ICommunityDirectoryRepository.SaveMyListingAsync().
        /// Validation Details: CommunityDirectoryListingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Any member of the family with a sign-in may change it (owner decision 2026-12-11); the family is the token's user's, never the request's.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.SaveMyListingAsync().
        /// Response Details: Success with "Updated Successfully."; Forbidden with "Only a member of a family of this parish can change its directory listing." when the
        /// user belongs to no family of the parish; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seven switches.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveMyListingAsync(CommunityDirectoryListingDTO input);

        /// <summary>
        /// Updates a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an edited topic of the Directory Contacts page.
        /// Request Flow: CommunityDirectoryController.UpdateDirectoryContact() -> ICommunityDirectoryService.UpdateContactAsync() -> ICommunityDirectoryRepository.UpdateContactAsync().
        /// Validation Details: DirectoryContactUpdateDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on feature 311.
        /// Business Logic: The row must belong to the token's parish; the topic stays unique; the message person as on an add.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.UpdateContactAsync().
        /// Response Details: Success with "Updated successfully."; NotFound; Conflict (topic exists); UnprocessableEntity (message person not allowed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The topic and its row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateContactAsync(DirectoryContactUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove a topic from the Directory Contacts page.
        /// Request Flow: CommunityDirectoryController.DeleteDirectoryContact() -> ICommunityDirectoryService.DeleteContactAsync() -> ICommunityDirectoryRepository.DeleteContactAsync().
        /// Validation Details: DirectoryContactKeyDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on feature 311.
        /// Business Logic: Soft delete; the row must belong to the token's parish.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.DeleteContactAsync().
        /// Response Details: Success with "Deleted successfully."; NotFound with "No record found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The identifier of the row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteContactAsync(DirectoryContactKeyDTO key);

        #endregion DELETE Methods
    }
}
