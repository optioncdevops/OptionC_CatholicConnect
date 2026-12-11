namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff list of the adorers of an adoration hour (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user and logs and hides any exception; the right to read is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class AdorationAdorerService(IAdorationAdorerRepository repository, UserContextData userContext, ILogger<AdorationAdorerService> logger): IAdorationAdorerService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the adorers of an adoration hour of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of the adorers on the Prayer Content tab.
        /// Request Flow: AdorationAdorerController.GetAdorationAdorers() -> IAdorationAdorerService.GetAdorationAdorersAsync() -> IAdorationAdorerRepository.GetAdorationAdorersAsync().
        /// Validation Details: AdorationAdorerQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls IAdorationAdorerRepository.GetAdorationAdorersAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ContentPersonResult.</returns>
        public async Task<ResultArgs> GetAdorationAdorersAsync(AdorationAdorerQueryDTO query)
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
                    result.ResultData = await repository.GetAdorationAdorersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAdorationAdorersFailed, query.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
