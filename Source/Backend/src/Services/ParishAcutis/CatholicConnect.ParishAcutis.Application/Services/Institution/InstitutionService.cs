namespace CatholicConnect.ParishAcutis.Application.Services.Institution
{
    /// <summary>
    /// Business-logic implementation of IInstitutionService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the platform admin's read-only institution screens (list, details, filters, dashboard card) and logs failures; nothing is written.
    /// </summary>
    public class InstitutionService(IInstitutionRepository repository, UserContextData userContext, ILogger<InstitutionService> logger): IInstitutionService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institutions of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions list (name order by default; diocese, owner kind, type and status filters).
        /// Request Flow: InstitutionController.GetInstitutions() -> IInstitutionService.GetInstitutionListAsync() -> IInstitutionRepository.GetInstitutionListAsync().
        /// Validation Details: InstitutionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInstitutionListAsync(InstitutionQueryDTO query)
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
                    result.ResultData = await repository.GetInstitutionListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetInstitutionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one institution, read only, with its supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only details page.
        /// Request Flow: InstitutionController.GetInstitution() -> IInstitutionService.GetInstitutionByIdAsync() -> IInstitutionRepository.GetInstitutionByIdAsync().
        /// Validation Details: The request must carry a user; the id must be positive.
        /// Business Logic: An unknown institution answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs containing the details.</returns>
        public async Task<ResultArgs> GetInstitutionByIdAsync(int id)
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
                    var detail = await repository.GetInstitutionByIdAsync(id);
                    result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetInstitutionFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the filter choices of the list: dioceses, institution types, owner kinds.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the filters of the Institutions list.
        /// Request Flow: InstitutionController.GetInstitutionOptions() -> IInstitutionService.GetInstitutionOptionsAsync() -> IInstitutionRepository.GetInstitutionOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the filter choices.</returns>
        public async Task<ResultArgs> GetInstitutionOptionsAsync()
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
                    result.ResultData = await repository.GetInstitutionOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetInstitutionOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the dashboard figures of the register across every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions card of the Acutis dashboard.
        /// Request Flow: InstitutionController.GetInstitutionSummary() -> IInstitutionService.GetInstitutionSummaryAsync() -> IInstitutionRepository.GetInstitutionSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the totals, the count per owner kind and the top dioceses.</returns>
        public async Task<ResultArgs> GetInstitutionSummaryAsync()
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
                    result.ResultData = await repository.GetInstitutionSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetInstitutionSummaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
