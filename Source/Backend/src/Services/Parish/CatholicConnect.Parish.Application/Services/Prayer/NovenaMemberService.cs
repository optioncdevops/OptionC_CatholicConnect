namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff list of the members of a novena (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user and logs and hides any exception; the right to read is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class NovenaMemberService(INovenaMemberRepository repository, UserContextData userContext, ILogger<NovenaMemberService> logger): INovenaMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members of a novena of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of the members on the Prayer Content tab.
        /// Request Flow: NovenaMemberController.GetNovenaMembers() -> INovenaMemberService.GetNovenaMembersAsync() -> INovenaMemberRepository.GetNovenaMembersAsync().
        /// Validation Details: NovenaMemberQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls INovenaMemberRepository.GetNovenaMembersAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ContentPersonResult.</returns>
        public async Task<ResultArgs> GetNovenaMembersAsync(NovenaMemberQueryDTO query)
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
                    result.ResultData = await repository.GetNovenaMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNovenaMembersFailed, query.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
