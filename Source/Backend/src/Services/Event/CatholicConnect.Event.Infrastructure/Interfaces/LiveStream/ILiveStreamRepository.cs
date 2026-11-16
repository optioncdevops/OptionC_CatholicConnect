namespace CatholicConnect.Event.Infrastructure.Interfaces.LiveStream
{
    /// <summary>
    /// Repository interface of the live streams of an event (Event.usp_LiveStream_Manage, script 101; link-only, decision EV7).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by LiveStreamService; the parish, the staff user and the participant come from UserContextData, never from the caller.
    /// </summary>
    public interface ILiveStreamRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the live streams of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Live Streaming page. Request Flow: ILiveStreamService -> ILiveStreamRepository.GetLiveStreamListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: At most 50, by start; local times. Repository Interaction: StoredProcedure.LiveStreamManage, ActionId DefaultNumber.Five.
        /// Response Details: The list, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The list, or null.</returns>
        Task<LiveStreamListResult?> GetLiveStreamListAsync(int eventId);

        /// <summary>
        /// Reads one live stream of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form. Request Flow: ILiveStreamService -> ILiveStreamRepository.GetLiveStreamByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: A stream of another event or parish is not found. Repository Interaction: StoredProcedure.LiveStreamManage, ActionId DefaultNumber.Four.
        /// Response Details: The live stream, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The live stream, or null.</returns>
        Task<LiveStreamResult?> GetLiveStreamByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads the live streams of the event of a Confirmed booking of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The join links of My Events. Request Flow: ILiveStreamService -> ILiveStreamRepository.GetParticipantLiveStreamsAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Only a Confirmed booking of the participant of the token. Repository Interaction: StoredProcedure.LiveStreamManage, ActionId DefaultNumber.Six.
        /// Response Details: The streams, or null.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The streams, or null.</returns>
        Task<ParticipantLiveStreamResult?> GetParticipantLiveStreamsAsync(int bookingId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form. Request Flow: ILiveStreamService -> ILiveStreamRepository.AddLiveStreamAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the lock, the online mode, the limit and the times. Repository Interaction: StoredProcedure.LiveStreamManage,
        /// ActionId DefaultNumber.One. Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddLiveStreamAsync(int eventId, LiveStreamDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form. Request Flow: ILiveStreamService -> ILiveStreamRepository.UpdateLiveStreamAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: As the insert, without the limit; the row only, no meeting is created. Repository Interaction: StoredProcedure.LiveStreamManage, ActionId
        /// DefaultNumber.Two. Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateLiveStreamAsync(int eventId, int id, LiveStreamDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a live stream. Request Flow: ILiveStreamService -> ILiveStreamRepository.DeleteLiveStreamAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Hard delete. Repository Interaction: StoredProcedure.LiveStreamManage, ActionId DefaultNumber.Three.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteLiveStreamAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
