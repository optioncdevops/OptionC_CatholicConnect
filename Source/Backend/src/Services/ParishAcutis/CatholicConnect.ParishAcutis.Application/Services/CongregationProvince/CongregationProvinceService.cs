namespace CatholicConnect.ParishAcutis.Application.Services.CongregationProvince
{
    /// <summary>
    /// Business-logic implementation of ICongregationProvinceService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Provinces tab, maps the procedure outcomes to the catalog messages and logs failures.
    /// </summary>
    public class CongregationProvinceService(ICongregationProvinceRepository repository, UserContextData userContext, ILogger<CongregationProvinceService> logger): ICongregationProvinceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the provinces of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Provinces tab list (server-side paging, search and sort).
        /// Request Flow: CongregationProvinceController.GetProvinces() -> ICongregationProvinceService.GetProvinceListAsync() -> ICongregationProvinceRepository.GetProvinceListAsync().
        /// Validation Details: CongregationProvinceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICongregationProvinceRepository.GetProvinceListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The congregation, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetProvinceListAsync(CongregationProvinceQueryDTO query)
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
                    result.ResultData = await repository.GetProvinceListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetProvincesFailed, query.CongregationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one province.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the province form.
        /// Request Flow: CongregationProvinceController.GetProvince() -> ICongregationProvinceService.GetProvinceByIdAsync() -> ICongregationProvinceRepository.GetProvinceByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown province answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ICongregationProvinceRepository.GetProvinceByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>ResultArgs containing the province.</returns>
        public async Task<ResultArgs> GetProvinceByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var province = await repository.GetProvinceByIdAsync(id);
                    result.StatusCode = province is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = province is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = province;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetProvinceFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a province to a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the Provinces tab.
        /// Request Flow: CongregationProvinceController.SaveProvince() -> ICongregationProvinceService.AddProvinceAsync() -> ICongregationProvinceRepository.AddProvinceAsync().
        /// Validation Details: CongregationProvinceDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Created with the new id and "Saved Successfully.", NotFound for an unknown congregation, Conflict for a used name,
        /// UnprocessableEntity for a country or state that is not valid.
        /// Repository Interaction: Calls ICongregationProvinceRepository.AddProvinceAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The congregation and the values of the new province.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddProvinceAsync(CongregationProvinceDTO input)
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
                    int saved = await repository.AddProvinceAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (CongregationProvinceSaveStatus)saved switch
                    {
                        CongregationProvinceSaveStatus.CongregationNotFound => (ErrorCodes.NotFound, ParishAcutisMessages.CongregationNotFound),
                        CongregationProvinceSaveStatus.NameExists => (ErrorCodes.Conflict, ParishAcutisMessages.ProvinceNameExists),
                        CongregationProvinceSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        CongregationProvinceSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        CongregationProvinceSaveStatus.InUse or CongregationProvinceSaveStatus.NotFound or CongregationProvinceSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveProvinceFailed, input.CongregationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a province.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the Provinces tab.
        /// Request Flow: CongregationProvinceController.UpdateProvince() -> ICongregationProvinceService.UpdateProvinceAsync() -> ICongregationProvinceRepository.UpdateProvinceAsync().
        /// Validation Details: CongregationProvinceUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Success with "Updated Successfully.", NotFound, Conflict for a used name, UnprocessableEntity for a country or state that is not valid.
        /// Repository Interaction: Calls ICongregationProvinceRepository.UpdateProvinceAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateProvinceAsync(CongregationProvinceUpdateDTO input)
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
                    int saved = await repository.UpdateProvinceAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CongregationProvinceSaveStatus)saved switch
                    {
                        CongregationProvinceSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CongregationProvinceSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationProvinceSaveStatus.NameExists => (ErrorCodes.Conflict, ParishAcutisMessages.ProvinceNameExists),
                        CongregationProvinceSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        CongregationProvinceSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        CongregationProvinceSaveStatus.CongregationNotFound or CongregationProvinceSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateProvinceFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a province.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Provinces tab.
        /// Request Flow: CongregationProvinceController.DeleteProvince() -> ICongregationProvinceService.DeleteProvinceAsync() -> ICongregationProvinceRepository.DeleteProvinceAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted Successfully.", NotFound, Conflict while a diocese uses the province.
        /// Repository Interaction: Calls ICongregationProvinceRepository.DeleteProvinceAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteProvinceAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    int deleted = await repository.DeleteProvinceAsync(id);
                    (result.StatusCode, result.StatusMessage) = (CongregationProvinceSaveStatus)deleted switch
                    {
                        CongregationProvinceSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CongregationProvinceSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationProvinceSaveStatus.InUse => (ErrorCodes.Conflict, ParishAcutisMessages.ProvinceInUse),
                        CongregationProvinceSaveStatus.NameExists or CongregationProvinceSaveStatus.InvalidCountry or CongregationProvinceSaveStatus.InvalidState or CongregationProvinceSaveStatus.CongregationNotFound => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.DeleteProvinceFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
