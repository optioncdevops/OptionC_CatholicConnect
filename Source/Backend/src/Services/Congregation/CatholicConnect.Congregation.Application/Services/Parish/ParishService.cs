namespace CatholicConnect.Congregation.Application.Services.Parish
{
    /// <summary>
    /// Business-logic implementation of IParishService for the Congregation microservice (Congregation portal, RC7): the parish links and the proposals of decision RC19.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the parish links; the scope is the token's; the refusals are mapped by CongregationParishService.MapRefusal (DPCommon).
    /// </summary>
    public class ParishService(IParishRepository repository, UserContextData userContext, ILogger<ParishService> logger): IParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish links in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parishes page of the portal.
        /// Request Flow: ParishController.GetParishes() -> ParishService.GetParishListAsync() -> IParishRepository.GetListAsync().
        /// Validation Details: ParishQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Each row carries its approval (null when the diocese entered the link).
        /// Repository Interaction: Calls IParishRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishListAsync(ParishQueryDTO query)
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalListFailed, nameof(GetParishListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes a parish link of a presence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Propose Parish dialog.
        /// Request Flow: ParishController.ProposeParish() -> ParishService.ProposeParishAsync() -> IParishRepository.ProposeAsync().
        /// Validation Details: ParishProposeDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese link rules; the new link is Pending until the diocese approves it.
        /// Repository Interaction: Calls IParishRepository.ProposeAsync().
        /// Response Details: Created with "Proposed Successfully. The Diocese Will Review It." and the new id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The presence, the parish, the kind, the start and a note.</param>
        /// <returns>ResultArgs with the new id.</returns>
        public async Task<ResultArgs> ProposeParishAsync(ParishProposeDTO input)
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
                    int saved = await repository.ProposeAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, CongregationMessages.ProposedSuccessfully) : CongregationParishService.MapRefusal((CongregationParishOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(ProposeParishAsync), input.PresenceId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
