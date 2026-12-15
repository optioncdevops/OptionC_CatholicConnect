namespace CatholicConnect.Parish.Application.Services.CommunityDirectory
{
    /// <summary>
    /// Business-logic implementation of ICommunityDirectoryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Community Directory of the signed-in user's parish (counts, families, staff, ministries, parish, councils, schools,
    ///   search) and logs failures; the writes are the signed-in user's household listing (script 866) and the "Who to contact for..." topics (script 868).
    /// </summary>
    public class CommunityDirectoryService(ICommunityDirectoryRepository repository, UserContextData userContext, ILogger<CommunityDirectoryService> logger): ICommunityDirectoryService
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the directory of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the count tiles of the Community Directory page.
        /// Request Flow: CommunityDirectoryController.GetCommunityDirectorySummary() -> ICommunityDirectoryService.GetSummaryAsync() -> ICommunityDirectoryRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The parish is the token's; zero counts (an empty CommunityDirectorySummaryResult) when the procedure returns no row.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the counts.</returns>
        public async Task<ResultArgs> GetSummaryAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSummaryAsync() ?? new CommunityDirectorySummaryResult();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectorySummaryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetFamilyListAsync(CommunityDirectoryFamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetFamilyListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetCommunityDirectoryFamilies, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetStaffListAsync(CommunityDirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetStaffListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetCommunityDirectoryStaff, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetMinistryListAsync(CommunityDirectoryMinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMinistryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, query.Kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetParishAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetParishAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetCommunityDirectoryParish, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetCouncilsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetCouncilsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetCommunityDirectoryCouncils, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetMeetingsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMeetingsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetCommunityDirectoryMeetings, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetSchoolsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSchoolsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetCommunityDirectorySchools, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> SearchAsync(CommunityDirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.SearchAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.SearchCommunityDirectory, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetLettersAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetLettersAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetCommunityDirectoryLetters, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetMyListingAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMyListingAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCommunityDirectoryListFailed, ApiActionName.Parish.GetMyDirectoryListing, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetContactListAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetContactListAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDirectoryContactFailed, ApiActionName.Parish.GetDirectoryContacts, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetContactByIdAsync(DirectoryContactKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var contact = await repository.GetContactByIdAsync(key.Id);
                result.ResultData = contact;
                (result.StatusCode, result.StatusMessage) = contact is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDirectoryContactFailed, ApiActionName.Parish.GetDirectoryContactById, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> GetContactOptionListAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetContactOptionListAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDirectoryContactFailed, ApiActionName.Parish.GetDirectoryContactOptions, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> AddContactAsync(DirectoryContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int outcome = await repository.AddContactAsync(input);
                if (outcome > 0)
                {
                    result.ResultData = outcome;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = MapContactRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDirectoryContactFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Tells a ministry or group of the signed-in user's parish that the user is interested ("I'm Interested", script 880).
        /// </summary>
        /// <remarks>
        /// Purpose: Send the interest of the Ministries and Groups tabs of the Community Directory.
        /// Request Flow: CommunityDirectoryController.ExpressMinistryInterest() -> ICommunityDirectoryService.ExpressInterestAsync() -> ICommunityDirectoryRepository.ExpressInterestAsync().
        /// Validation Details: MinistryInterestDTOValidator ran before the action; the request must carry a user of a parish.
        /// Business Logic: The procedure writes the interest and the portal message to the first leader who signs in (or the parish office) in one transaction;
        /// a second send of the same person, also two at once, and a send by a person who serves in the ministry are refused.
        /// Repository Interaction: Calls ICommunityDirectoryRepository.ExpressInterestAsync().
        /// Response Details: Created with "Thank you. The leader will be in touch through portal messages." and the new id; NotFound with "No record found." when the
        /// ministry is not an active ministry or group of the parish; Conflict with MinistryInterestExists or MinistryInterestAlreadyServing; UnAuthorized;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The ministry and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ExpressInterestAsync(MinistryInterestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.ParishId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int outcome = await repository.ExpressInterestAsync(input);
                    result.ResultData = outcome > 0 ? outcome : null;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        > 0 => (ErrorCodes.Created, ParishMessages.MinistryInterestSent),
                        0 => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        -1 => (ErrorCodes.Conflict, ParishMessages.MinistryInterestExists),
                        -2 => (ErrorCodes.Conflict, ParishMessages.MinistryInterestAlreadyServing),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ExpressMinistryInterestFailed, input.MinistryId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> SaveMyListingAsync(CommunityDirectoryListingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.SaveMyListingAsync(input);
                    result.StatusCode = saved > 0 ? ErrorCodes.Success : ErrorCodes.Forbidden;
                    result.StatusMessage = saved > 0 ? ErrorMessages.UpdatedSuccessfully : ParishMessages.CommunityDirectoryListingNoFamily;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCommunityDirectoryListingFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> UpdateContactAsync(DirectoryContactUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int outcome = await repository.UpdateContactAsync(input);
                (result.StatusCode, result.StatusMessage) = outcome == (int)DefaultNumber.One ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapContactRefusal(outcome);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDirectoryContactFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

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
        public async Task<ResultArgs> DeleteContactAsync(DirectoryContactKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                int outcome = await repository.DeleteContactAsync(key.Id);
                (result.StatusCode, result.StatusMessage) = outcome == (int)DefaultNumber.One ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDirectoryContactFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused result code of Parish.usp_DirectoryContact_Manage (actions 1 and 2) to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure's result code: 0 not found, -1 the topic exists, -2 the list has 50 topics, -3 the message person is not allowed.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapContactRefusal(int outcome)
        {
            return outcome switch
            {
                0 => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                -1 => (ErrorCodes.Conflict, ParishMessages.DirectoryContactTopicExists),
                -2 => (ErrorCodes.UnprocessableEntity, ParishMessages.DirectoryContactLimitReached),
                -3 => (ErrorCodes.UnprocessableEntity, ParishMessages.DirectoryContactMessageUserInvalid),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
