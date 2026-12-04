namespace CatholicConnect.Event.Infrastructure.Interfaces.ParticipantDirectory
{
    /// <summary>
    /// Repository interface for the Participants list of an organization in the Event microservice.
    /// Infrastructure Responsibility:
    /// - Declares the data operation of Event.usp_ParticipantDirectory_Manage; the organization comes from UserContextData; only Result DTOs leave the layer and no password is ever returned.
    /// </summary>
    public interface IParticipantDirectoryRepository
    {
        /// <summary>
        /// Reads one page of the participants who booked an event of the organization.
        /// </summary>
        /// <remarks>
        /// Purpose: The Participants list.
        /// Request Flow: IParticipantDirectoryService.GetParticipantListAsync() -> IParticipantDirectoryRepository.GetParticipantListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Paging, search and sort are applied in SQL; the total count comes in the same call.
        /// Repository Interaction: Runs StoredProcedure.ParticipantDirectoryManage with ActionId DefaultNumber.One.
        /// Response Details: A PagedResult of ParticipantDirectoryResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParticipantDirectoryResult>> GetParticipantListAsync(ParticipantDirectoryQueryDTO query);
    }
}
