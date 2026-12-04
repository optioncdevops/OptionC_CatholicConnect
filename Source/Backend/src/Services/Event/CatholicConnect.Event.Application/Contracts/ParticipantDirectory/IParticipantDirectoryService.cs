namespace CatholicConnect.Event.Application.Contracts.ParticipantDirectory
{
    /// <summary>
    /// Service interface for the Participants list of an organization in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operation of the Participants page (the list); it answers a ResultArgs with an explicit status code and a catalog message; the organization is the
    ///   signed-in user's; no password is ever returned or logged.
    /// </summary>
    public interface IParticipantDirectoryService
    {
        /// <summary>
        /// Returns one page of the participant accounts that booked an event of the organization.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Participants list.
        /// Request Flow: ParticipantDirectoryController.GetParticipants() -> IParticipantDirectoryService.GetParticipantListAsync() -> IParticipantDirectoryRepository.GetParticipantListAsync().
        /// Validation Details: ParticipantDirectoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given.
        /// Repository Interaction: Calls IParticipantDirectoryRepository.GetParticipantListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParticipantListAsync(ParticipantDirectoryQueryDTO query);
    }
}
