namespace CatholicConnect.Diocese.Application.Services.PastorTransfer
{
    /// <summary>
    /// Business-logic implementation of IPastorTransferService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Pastor Transfer page, computes the time in post, maps the procedure outcome to messages and logs failures.
    /// </summary>
    public class PastorTransferService(IPastorTransferRepository repository, UserContextData userContext, ILogger<PastorTransferService> logger): IPastorTransferService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's pastors, associate pastors and assistant pastors with the parish each serves.
        /// </summary>
        /// <remarks>
        /// Purpose: The transfer list.
        /// Request Flow: PastorTransferController.GetTransferPastors() -> PastorTransferService.GetPastorListAsync() -> IPastorTransferRepository.GetPastorListAsync().
        /// Validation Details: PastorTransferQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Adds the time in post of every row as text (ConversionHelper.ToExperienceText from the date the open posting started to now); a person with no posting has an empty text.
        /// Repository Interaction: Calls IPastorTransferRepository.GetPastorListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the Type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPastorListAsync(PastorTransferQueryDTO query)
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
                    var page = await repository.GetPastorListAsync(query);
                    var now = DateTime.UtcNow;
                    foreach (var item in page.Items.Where(item => item.DateFrom is not null))
                    {
                        item.YearsInPost = ConversionHelper.ToExperienceText(item.DateFrom!.Value, now);
                    }

                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetTransferPastorsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parishes a person may be transferred to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To list of the Parish type.
        /// Request Flow: PastorTransferController.GetTransferParishes() -> PastorTransferService.GetParishListAsync() -> IPastorTransferRepository.GetParishListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure lists the live main parishes of the diocese.
        /// Repository Interaction: Calls IPastorTransferRepository.GetParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the parishes.</returns>
        public async Task<ResultArgs> GetParishListAsync()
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
                    result.ResultData = await repository.GetParishListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetTransferParishesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the clusters a person may be posted to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To lists when the Type of a row is "Cluster Parish".
        /// Request Flow: PastorTransferController.GetTransferClusters() -> PastorTransferService.GetClusterListAsync() -> IPastorTransferRepository.GetClusterListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure lists the live clusters of the diocese with their main parish.
        /// Repository Interaction: Calls IPastorTransferRepository.GetClusterListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the clusters.</returns>
        public async Task<ResultArgs> GetClusterListAsync()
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
                    result.ResultData = await repository.GetClusterListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetTransferClustersFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Transfers people between parishes, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Transfer button of the page.
        /// Request Flow: PastorTransferController.TransferPastors() -> PastorTransferService.TransferPastorsAsync() -> IPastorTransferRepository.TransferAsync().
        /// Validation Details: PastorTransferDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome of the procedure with PastorTransferStatusMap: "Transferred Successfully." with the number of people moved, "No Changes To Save." when everybody was already in place,
        /// a 422 naming the person a refused move is about, or a 409 when another change collided.
        /// Repository Interaction: Calls IPastorTransferRepository.TransferAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The moves of the transfer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> TransferPastorsAsync(PastorTransferDTO input)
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
                    var outcome = await repository.TransferAsync(input.Moves);
                    (result.StatusCode, result.StatusMessage) = PastorTransferStatusMap.Describe(outcome);
                    result.ResultData = outcome.Result >= 0 ? outcome.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.TransferPastorsFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
