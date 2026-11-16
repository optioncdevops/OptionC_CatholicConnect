namespace CatholicConnect.Event.Infrastructure.Repositories.PhotoGallery
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPhotoGalleryRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_EventPhoto_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class PhotoGalleryRepository(IDapperHandler dapperHandler, UserContextData userContext): IPhotoGalleryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the photos of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Photo Gallery page.
        /// Request Flow: IPhotoGalleryService.GetPhotoListAsync() -> PhotoGalleryRepository.GetPhotoListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging and sort as given (newest first unless createdAt ascending is asked); the header, the page and the total count are read in one
        /// round trip; no header row (an event of another parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.EventPhotoManage with ActionId DefaultNumber.Four (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An EventContentPage of EventPhotoResult, or null.
        /// </remarks>
        /// <param name="query">The event, paging and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<EventContentPage<EventPhotoResult>?> GetPhotoListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventPhotoManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventContentPage<EventPhotoResult>>();
                var items = await grid.ReadAsync<EventPhotoResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the file name of one photo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a photo through GetPhoto.
        /// Request Flow: IPhotoGalleryService.GetPhotoAsync() -> PhotoGalleryRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A photo of another event or parish is not found.
        /// Repository Interaction: Runs StoredProcedure.EventPhotoManage with ActionId DefaultNumber.Three (get the file name) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> GetPhotoFileNameAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.EventPhotoManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a photo row to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded photo before its file is saved.
        /// Request Flow: IPhotoGalleryService.UploadPhotosAsync() -> PhotoGalleryRepository.AddPhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a missing event, a Completed event, a switched-off module and a photo beyond the limit of the event.
        /// Repository Interaction: Runs StoredProcedure.EventPhotoManage with ActionId DefaultNumber.One (add a photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new photo id, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddPhotoAsync(int eventId, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: EventLimits.StoredFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.EventPhotoManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a photo row of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete a photo (also used to remove the row of a photo whose file could not be saved); the service removes the file afterwards.
        /// Request Flow: IPhotoGalleryService.DeletePhotoAsync() / UploadPhotosAsync() -> PhotoGalleryRepository.DeletePhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a Completed event and a switched-off module and returns the file name to remove.
        /// Repository Interaction: Runs StoredProcedure.EventPhotoManage with ActionId DefaultNumber.Two (delete a photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the file name, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeletePhotoAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.EventPhotoManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
