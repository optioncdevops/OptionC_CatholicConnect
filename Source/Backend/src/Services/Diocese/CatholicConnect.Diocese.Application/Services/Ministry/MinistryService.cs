namespace CatholicConnect.Diocese.Application.Services.Ministry
{
    /// <summary>
    /// Business-logic implementation of IMinistryService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the council, commission, community and association screens (one implementation, the kind is a parameter), maps the procedure results to
    ///   messages and logs failures.
    /// </summary>
    public class MinistryService(IMinistryRepository repository, UserContextData userContext, ILogger<MinistryService> logger): IMinistryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the bodies of a kind in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The list of a ministry screen.
        /// Request Flow: Controller GET -> MinistryService.GetMinistryListAsync() -> IMinistryRepository.GetMinistryListAsync().
        /// Validation Details: MinistryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IMinistryRepository.GetMinistryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMinistryListAsync(MinistryKind kind, MinistryQueryDTO query)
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
                    result.ResultData = await repository.GetMinistryListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMinistryListFailed, MinistryKindNames.Of(kind), userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of every ministry body of the diocese, all kinds or one.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Ministries" page (server-side paging, search, sort and a kind filter).
        /// Request Flow: MinistryOverviewController.GetMinistryOverview() -> MinistryService.GetAllMinistryListAsync() -> IMinistryRepository.GetAllMinistryListAsync().
        /// Validation Details: MinistryOverviewQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the kind, paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IMinistryRepository.GetAllMinistryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAllMinistryListAsync(MinistryOverviewQueryDTO query)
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
                    result.ResultData = await repository.GetAllMinistryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetAllMinistryListFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one body of a kind with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a ministry screen.
        /// Request Flow: Controller GET -> MinistryService.GetMinistryByIdAsync() -> IMinistryRepository.GetMinistryByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A body of another diocese or another kind, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMinistryRepository.GetMinistryByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>ResultArgs containing the body.</returns>
        public async Task<ResultArgs> GetMinistryByIdAsync(MinistryKind kind, int id)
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
                    var ministry = await repository.GetMinistryByIdAsync(kind, id);
                    result.StatusCode = ministry is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = ministry is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = ministry;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMinistryFailed, MinistryKindNames.Of(kind), id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the office-bearer roles and the people a member may be chosen from.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member form of a ministry screen.
        /// Request Flow: Controller GET -> MinistryService.GetMinistryOptionsAsync() -> IMinistryRepository.GetMinistryOptionsAsync().
        /// Validation Details: MinistryPersonQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the search prefix and the row count on as given.
        /// Repository Interaction: Calls IMinistryRepository.GetMinistryOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The search prefix and the number of rows.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetMinistryOptionsAsync(MinistryKind kind, MinistryPersonQueryDTO query)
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
                    result.ResultData = await repository.GetMinistryOptionsAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetMinistryOptionsFailed, MinistryKindNames.Of(kind), userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a body with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an add form.
        /// Request Flow: Controller POST -> MinistryService.AddMinistryAsync() -> IMinistryRepository.AddMinistryAsync().
        /// Validation Details: MinistryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a duplicate name is Conflict; a member rule is UnprocessableEntity naming the member.
        /// Repository Interaction: Calls IMinistryRepository.AddMinistryAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The values of the new body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddMinistryAsync(MinistryKind kind, MinistryDTO input)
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
                    var outcome = await repository.AddMinistryAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = MinistryStatusMap.DescribeAdd(kind, outcome);
                    result.ResultData = outcome.Result > 0 ? outcome.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveMinistryFailed, MinistryKindNames.Of(kind), userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a body and, when a list is sent, its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an edit form.
        /// Request Flow: Controller PUT -> MinistryService.UpdateMinistryAsync() -> IMinistryRepository.UpdateMinistryAsync().
        /// Validation Details: MinistryUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate name is Conflict; a member rule is UnprocessableEntity naming the member.
        /// Repository Interaction: Calls IMinistryRepository.UpdateMinistryAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input)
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
                    var outcome = await repository.UpdateMinistryAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = MinistryStatusMap.DescribeUpdate(kind, outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateMinistryFailed, MinistryKindNames.Of(kind), input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a body and its members (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a ministry list.
        /// Request Flow: Controller DELETE -> MinistryService.DeleteMinistryAsync() -> IMinistryRepository.DeleteMinistryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found.".
        /// Repository Interaction: Calls IMinistryRepository.DeleteMinistryAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMinistryAsync(MinistryKind kind, int id)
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
                    var outcome = await repository.DeleteMinistryAsync(kind, id);
                    (result.StatusCode, result.StatusMessage) = MinistryStatusMap.DescribeDelete(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteMinistryFailed, MinistryKindNames.Of(kind), id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
