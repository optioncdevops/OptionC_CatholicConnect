namespace CatholicConnect.Event.Infrastructure.Repositories.LiveStream
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILiveStreamRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_LiveStream_Manage through IDapperHandler; the parish, the staff user and the participant come from UserContextData; only Result DTOs leave
    ///   this layer. No Zoom API, key or signature (decision EV7).
    /// </summary>
    public class LiveStreamRepository(IDapperHandler dapperHandler, UserContextData userContext): ILiveStreamRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the live streams of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Live Streaming page.
        /// Request Flow: ILiveStreamService.GetLiveStreamListAsync() -> LiveStreamRepository.GetLiveStreamListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The header and the streams (at most 50, by start, local times) are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.LiveStreamManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A LiveStreamListResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The list, or null when the event is not of the parish.</returns>
        public async Task<LiveStreamListResult?> GetLiveStreamListAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.LiveStreamManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<LiveStreamListResult>();
                var items = grid.IsConsumed ? [] : await grid.ReadAsync<LiveStreamResult>();
                header?.Items = [.. items];
                return header;
            }, CommandType.StoredProcedure);
            return list;
        }

        /// <summary>
        /// Reads one live stream of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: ILiveStreamService.GetLiveStreamByIdAsync() -> LiveStreamRepository.GetLiveStreamByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A stream of another event, or of an event of another parish, is not found; the times are local to the event.
        /// Repository Interaction: Runs StoredProcedure.LiveStreamManage with ActionId DefaultNumber.Four (by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The live stream, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The live stream, or null.</returns>
        public async Task<LiveStreamResult?> GetLiveStreamByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<LiveStreamResult>(StoredProcedure.LiveStreamManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the live streams of the event of a Confirmed booking of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The join links of My Events in the participant portal (phase 5 item E-A.42, decision P7-12).
        /// Request Flow: ILiveStreamService.GetMyLiveStreamsAsync() -> LiveStreamRepository.GetParticipantLiveStreamsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The participant is the one of the participant token (UserContextData.UserId); a booking of another participant, or one that is not Confirmed,
        /// gives no header row and answers null.
        /// Repository Interaction: Runs StoredProcedure.LiveStreamManage with ActionId DefaultNumber.Six (participant streams) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A ParticipantLiveStreamResult, or null.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The streams, or null.</returns>
        public async Task<ParticipantLiveStreamResult?> GetParticipantLiveStreamsAsync(int bookingId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, bookingId, DbType.Int32);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.LiveStreamManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<ParticipantLiveStreamResult>();
                var items = grid.IsConsumed ? [] : await grid.ReadAsync<LiveStreamResult>();
                header?.Items = [.. items];
                return header;
            }, CommandType.StoredProcedure);
            return list;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ILiveStreamService.AddLiveStreamAsync() -> LiveStreamRepository.AddLiveStreamAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the dates and times were validated as yyyy-MM-dd and HH:mm.
        /// Business Logic: The local start and end are joined from the date and time fields; the procedure converts them to UTC with the event's time zone and checks
        /// the event, the Completed lock, the online mode, the 50-stream limit and the times; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.LiveStreamManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddLiveStreamAsync(int eventId, LiveStreamDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: LiveStreamLimits.TitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: LiveStreamLimits.DescriptionMaxLength);
            parameters.Add(Params.LiveStreaming.JoinUrl, input.JoinUrl, DbType.String, size: LiveStreamLimits.JoinUrlMaxLength);
            parameters.Add(Params.LiveStreaming.MeetingId, input.MeetingId, DbType.String, size: LiveStreamLimits.MeetingIdMaxLength);
            parameters.Add(Params.LiveStreaming.Passcode, input.Passcode, DbType.String, size: LiveStreamLimits.PasscodeMaxLength);
            parameters.Add(Params.LiveStreaming.StartsAt, ConversionHelper.ToDateTime($"{input.StartDate} {input.StartTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.LiveStreaming.EndsAt, ConversionHelper.ToDateTime($"{input.EndDate} {input.EndTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LiveStreamManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ILiveStreamService.UpdateLiveStreamAsync() -> LiveStreamRepository.UpdateLiveStreamAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the dates and times were validated as yyyy-MM-dd and HH:mm.
        /// Business Logic: As the insert, without the limit; only the row changes (no second meeting, legacy defect 18); the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.LiveStreamManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateLiveStreamAsync(int eventId, int id, LiveStreamDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: LiveStreamLimits.TitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: LiveStreamLimits.DescriptionMaxLength);
            parameters.Add(Params.LiveStreaming.JoinUrl, input.JoinUrl, DbType.String, size: LiveStreamLimits.JoinUrlMaxLength);
            parameters.Add(Params.LiveStreaming.MeetingId, input.MeetingId, DbType.String, size: LiveStreamLimits.MeetingIdMaxLength);
            parameters.Add(Params.LiveStreaming.Passcode, input.Passcode, DbType.String, size: LiveStreamLimits.PasscodeMaxLength);
            parameters.Add(Params.LiveStreaming.StartsAt, ConversionHelper.ToDateTime($"{input.StartDate} {input.StartTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            parameters.Add(Params.LiveStreaming.EndsAt, ConversionHelper.ToDateTime($"{input.EndDate} {input.EndTime}", EventLimits.DateTimeFormat), DbType.DateTime2);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LiveStreamManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a live stream.
        /// Request Flow: ILiveStreamService.DeleteLiveStreamAsync() -> LiveStreamRepository.DeleteLiveStreamAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Hard delete after the event and lock checks; no Zoom call (decision EV7).
        /// Repository Interaction: Runs StoredProcedure.LiveStreamManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an OperationsSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteLiveStreamAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LiveStreamManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
