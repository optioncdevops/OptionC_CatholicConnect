namespace CatholicConnect.Event.Infrastructure.Repositories.EventFile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventFileRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_EventImage_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class EventFileRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventFileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the file name of one image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve an image through GetEventImage.
        /// Request Flow: IEventFileService.GetEventImageAsync() -> EventFileRepository.GetImageFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An image of another parish's event is not found.
        /// Repository Interaction: Runs StoredProcedure.EventImageManage with ActionId DefaultNumber.Three (get image file name) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<EventFileResult> GetImageFileNameAsync(int eventId, int imageId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.EventFile.ImageId, imageId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventFileResult>(StoredProcedure.EventImageManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reads the file name of the organizer logo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo through GetOrganizerLogo.
        /// Request Flow: IEventFileService.GetOrganizerLogoAsync() -> EventFileRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A logo of another parish's event, or none, is not found.
        /// Repository Interaction: Runs StoredProcedure.EventImageManage with ActionId DefaultNumber.Five (get logo file name) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<EventFileResult> GetLogoFileNameAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventFileResult>(StoredProcedure.EventImageManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an image row to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded cover image before its file is saved.
        /// Request Flow: IEventFileService.UploadEventImagesAsync() -> EventFileRepository.AddImageAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event, a missing event and an eleventh image; the first image becomes the cover.
        /// Repository Interaction: Runs StoredProcedure.EventImageManage with ActionId DefaultNumber.One (add image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new image id, or a negative EventSaveStatus or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name.</param>
        /// <returns>The outcome row.</returns>
        public async Task<EventFileResult> AddImageAsync(int eventId, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: EventLimits.StoredFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<EventFileResult>(StoredProcedure.EventImageManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the organizer logo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded logo before its file is saved (or restore the previous one when the save failed).
        /// Request Flow: IEventFileService.UploadOrganizerLogoAsync() -> EventFileRepository.SetLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event and a missing event and returns the previous file name.
        /// Repository Interaction: Runs StoredProcedure.EventImageManage with ActionId DefaultNumber.Four (set logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the previous file name, or a code.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to clear the logo.</param>
        /// <returns>The outcome row.</returns>
        public async Task<EventFileResult> SetLogoAsync(int eventId, string? fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: EventLimits.StoredFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<EventFileResult>(StoredProcedure.EventImageManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an image row of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete a cover image; the service removes the file afterwards.
        /// Request Flow: IEventFileService.DeleteEventImageAsync() -> EventFileRepository.DeleteImageAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event, re-points the cover and returns the file name to remove.
        /// Repository Interaction: Runs StoredProcedure.EventImageManage with ActionId DefaultNumber.Two (delete image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the file name, or a code.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<EventFileResult> DeleteImageAsync(int eventId, int imageId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.EventFile.ImageId, imageId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<EventFileResult>(StoredProcedure.EventImageManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
