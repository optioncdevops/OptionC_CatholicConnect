namespace CatholicConnect.Parish.Application.Services.LiturgyCalendar
{
    /// <summary>
    /// Business-logic implementation of ILiturgyCalendarService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the liturgy calendar and logs failures; the readings are the Acutis portal's (P46; the legacy read every reading and
    ///   every saint of another database on an anonymous controller).
    /// </summary>
    public class LiturgyCalendarService(ILiturgyCalendarRepository repository, UserContextData userContext, ILogger<LiturgyCalendarService> logger): ILiturgyCalendarService
    {
        #region GET Methods

        /// <summary>
        /// Returns the readings between two dates.
        /// </summary>
        /// <remarks>
        /// Purpose: The month view of the Liturgy Calendar page.
        /// Request Flow: LiturgyCalendarController.GetLiturgyCalendar() -> LiturgyCalendarService.GetCalendarAsync() -> ILiturgyCalendarRepository.GetReadingsAsync().
        /// Validation Details: LiturgyCalendarQueryDTOValidator ran before the action (at most 62 days); the request must carry a user.
        /// Business Logic: Read only; the saints of the day are deferred.
        /// Repository Interaction: Calls ILiturgyCalendarRepository.GetReadingsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the readings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>ResultArgs containing the readings.</returns>
        public async Task<ResultArgs> GetCalendarAsync(LiturgyCalendarQueryDTO query)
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
                    result.ResultData = await repository.GetReadingsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetLiturgyCalendarFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
