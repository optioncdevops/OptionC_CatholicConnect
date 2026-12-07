namespace CatholicConnect.Event.Application.Services.ParticipantDirectory
{
    /// <summary>
    /// Business-logic implementation of IParticipantDirectoryService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the Participants page and logs failures; the organization is the signed-in user's (in the repository), never a value of the request; a
    ///   password is never logged or returned.
    /// </summary>
    public class ParticipantDirectoryService(IParticipantDirectoryRepository repository, UserContextData userContext, ILogger<ParticipantDirectoryService> logger): IParticipantDirectoryService
    {
        /// <summary>
        /// Returns one page of the participant accounts that booked an event of the organization.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Participants list.
        /// Request Flow: ParticipantDirectoryController.GetParticipants() -> ParticipantDirectoryService.GetParticipantListAsync() -> IParticipantDirectoryRepository.GetParticipantListAsync().
        /// Validation Details: ParticipantDirectoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given; an empty page is a normal answer.
        /// Repository Interaction: Calls IParticipantDirectoryRepository.GetParticipantListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParticipantListAsync(ParticipantDirectoryQueryDTO query)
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
                    result.ResultData = await repository.GetParticipantListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetParticipantListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }
    }
}
