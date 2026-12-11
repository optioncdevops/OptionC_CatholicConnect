namespace CatholicConnect.Parish.Application.Services.CommunityDirectory
{
    /// <summary>
    /// Business-logic implementation of ICommunityDirectoryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the read-only Community Directory of the signed-in user's parish (counts, families, staff, ministries) and logs failures; nothing is written.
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

        #endregion GET Methods
    }
}
