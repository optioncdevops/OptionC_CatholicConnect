namespace CatholicConnect.Congregation.Application.Services.House
{
    /// <summary>
    /// Business-logic implementation of IHouseService for the Congregation microservice (Congregation portal: the house picker of RC6 and the house pages of RC7).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the houses; the scope is the token's (the repositories read it from UserContextData); the refusals of the Diocese house procedure are mapped by
    ///   CongregationHouseService.MapRefusal (DPCommon), so the portal answers the Diocese texts.
    /// </summary>
    public class HouseService(IHouseRepository repository, UserContextData userContext, ILogger<HouseService> logger): IHouseService
    {
        #region GET Methods

        /// <summary>
        /// Returns the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The house picker of the Users page (no presence) and the house / parish selects of the portal forms.
        /// Request Flow: HouseController.GetHouseOptions() -> HouseService.GetHouseOptionsAsync() -> IHouseRepository.GetHouseOptionsAsync().
        /// Validation Details: HouseOptionQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Without a presence every active house in scope and no parish; a presence outside the scope gives empty houses and parishes.
        /// Repository Interaction: Calls IHouseRepository.GetHouseOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a HouseOptionsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>ResultArgs containing a HouseOptionsResult.</returns>
        public async Task<ResultArgs> GetHouseOptionsAsync(HouseOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetHouseOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetHouseOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the houses in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses page of the portal.
        /// Request Flow: HouseController.GetHouses() -> HouseService.GetHouseListAsync() -> IHouseRepository.GetListAsync().
        /// Validation Details: HouseQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A Local Superior sees the own house only (the procedure).
        /// Repository Interaction: Calls IHouseRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence and active values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetHouseListAsync(HouseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalListFailed, nameof(GetHouseListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one house in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the house form of the portal.
        /// Request Flow: HouseController.GetHouse() -> HouseService.GetHouseByIdAsync() -> IHouseRepository.GetByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A house outside the scope answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IHouseRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs containing the house.</returns>
        public async Task<ResultArgs> GetHouseByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var house = await repository.GetByIdAsync(id);
                    result.StatusCode = house is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = house is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = house;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalItemFailed, nameof(GetHouseByIdAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add House form of the portal (a Provincial).
        /// Request Flow: HouseController.SaveHouse() -> HouseService.AddHouseAsync() -> IHouseRepository.AddAsync().
        /// Validation Details: CongregationHouseDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A presence outside the scope answers NotFound; the Diocese house rules apply.
        /// Repository Interaction: Calls IHouseRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        public async Task<ResultArgs> AddHouseAsync(CongregationHouseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : CongregationHouseService.MapRefusal((CongregationHouseOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(AddHouseAsync), input.PresenceId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit House form of the portal (a Local Superior: the own house).
        /// Request Flow: HouseController.UpdateHouse() -> HouseService.UpdateHouseAsync() -> IHouseRepository.UpdateAsync().
        /// Validation Details: CongregationHouseUpdateDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A house outside the scope answers NotFound; the Diocese house rules apply.
        /// Repository Interaction: Calls IHouseRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The house and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateHouseAsync(CongregationHouseUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationHouseOutcome)await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationHouseOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : CongregationHouseService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(UpdateHouseAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Houses page (a Provincial).
        /// Request Flow: HouseController.DeleteHouse() -> HouseService.DeleteHouseAsync() -> IHouseRepository.DeleteAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: Refused with current residents (the Diocese rule); a house outside the scope answers NotFound.
        /// Repository Interaction: Calls IHouseRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteHouseAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationHouseOutcome)await repository.DeleteAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationHouseOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : CongregationHouseService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(DeleteHouseAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
