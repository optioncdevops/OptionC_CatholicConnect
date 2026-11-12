namespace CatholicConnect.Parish.Application.Services.ChurchProfile
{
    /// <summary>
    /// Business-logic implementation of IChurchProfileService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Diocese and Vicariate pages and logs failures; the parish is the signed-in user's.
    /// </summary>
    public class ChurchProfileService(IChurchProfileRepository repository, UserContextData userContext, ILogger<ChurchProfileService> logger): IChurchProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the diocese of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Diocese page.
        /// Request Flow: ChurchProfileController.GetDiocese() -> ChurchProfileService.GetDioceseAsync() -> IChurchProfileRepository.GetDioceseAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that is gone answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IChurchProfileRepository.GetDioceseAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the diocese; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the diocese.</returns>
        public async Task<ResultArgs> GetDioceseAsync()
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
                    var diocese = await repository.GetDioceseAsync();
                    result.StatusCode = diocese is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = diocese is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = diocese;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDioceseFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the vicariate of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate page.
        /// Request Flow: ChurchProfileController.GetVicariate() -> ChurchProfileService.GetVicariateAsync() -> IChurchProfileRepository.GetVicariateAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish without a vicariate answers NotFound with "The Parish Has No Vicariate." (the page shows an empty state).
        /// Repository Interaction: Calls IChurchProfileRepository.GetVicariateAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the vicariate; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the vicariate.</returns>
        public async Task<ResultArgs> GetVicariateAsync()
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
                    var vicariate = await repository.GetVicariateAsync();
                    result.StatusCode = vicariate is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = vicariate is null ? ParishMessages.NoVicariate : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = vicariate;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetVicariateFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
