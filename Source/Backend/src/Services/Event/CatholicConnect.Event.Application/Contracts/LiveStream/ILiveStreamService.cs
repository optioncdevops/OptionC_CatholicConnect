namespace CatholicConnect.Event.Application.Contracts.LiveStream
{
    /// <summary>
    /// Service interface for the live streams of an event in the Event microservice (link-only, decision EV7).
    /// Service Responsibility:
    /// - Declares the business operations of the Live Streaming page and the participant join links; every method answers a ResultArgs with an explicit status code
    ///   and a catalog message; the parish, the staff user and the participant are the ones of the token.
    /// </summary>
    public interface ILiveStreamService
    {
        #region GET Methods

        /// <summary>
        /// Returns the live streams of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Live Streaming page.
        /// Request Flow: LiveStreamController.GetLiveStreams() -> ILiveStreamService.GetLiveStreamListAsync() -> ILiveStreamRepository.GetLiveStreamListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls ILiveStreamRepository.GetLiveStreamListAsync().
        /// Response Details: Success with the list; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        Task<ResultArgs> GetLiveStreamListAsync(int eventId);

        /// <summary>
        /// Returns one live stream of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: LiveStreamController.GetLiveStreamById() -> ILiveStreamService.GetLiveStreamByIdAsync() -> ILiveStreamRepository.GetLiveStreamByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A stream of another event or parish answers NotFound.
        /// Repository Interaction: Calls ILiveStreamRepository.GetLiveStreamByIdAsync().
        /// Response Details: Success with the live stream; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>ResultArgs containing the live stream.</returns>
        Task<ResultArgs> GetLiveStreamByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns the live streams of the event of a Confirmed booking of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The join links of My Events in the participant portal.
        /// Request Flow: ParticipantBookingController.GetMyLiveStreams() -> ILiveStreamService.GetMyLiveStreamsAsync() -> ILiveStreamRepository.GetParticipantLiveStreamsAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A booking of another participant, or one that is not Confirmed, answers NotFound.
        /// Repository Interaction: Calls ILiveStreamRepository.GetParticipantLiveStreamsAsync().
        /// Response Details: Success with the streams; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>ResultArgs containing the streams.</returns>
        Task<ResultArgs> GetMyLiveStreamsAsync(int bookingId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a live stream to an online event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: LiveStreamController.SaveLiveStream() -> ILiveStreamService.AddLiveStreamAsync() -> ILiveStreamRepository.AddLiveStreamAsync().
        /// Validation Details: LiveStreamDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to Created, NotFound, Conflict or UnprocessableEntity.
        /// Repository Interaction: Calls ILiveStreamRepository.AddLiveStreamAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddLiveStreamAsync(int eventId, LiveStreamDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: LiveStreamController.UpdateLiveStream() -> ILiveStreamService.UpdateLiveStreamAsync() -> ILiveStreamRepository.UpdateLiveStreamAsync().
        /// Validation Details: LiveStreamDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add, without the limit.
        /// Repository Interaction: Calls ILiveStreamRepository.UpdateLiveStreamAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateLiveStreamAsync(int eventId, int id, LiveStreamDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a live stream.
        /// Request Flow: LiveStreamController.DeleteLiveStream() -> ILiveStreamService.DeleteLiveStreamAsync() -> ILiveStreamRepository.DeleteLiveStreamAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to Success, NotFound or Conflict.
        /// Repository Interaction: Calls ILiveStreamRepository.DeleteLiveStreamAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteLiveStreamAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
