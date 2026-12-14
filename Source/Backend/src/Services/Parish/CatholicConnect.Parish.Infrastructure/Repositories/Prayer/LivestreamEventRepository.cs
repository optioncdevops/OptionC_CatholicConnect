namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILivestreamEventRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.LivestreamEventManage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class LivestreamEventRepository(IDapperHandler dapperHandler, UserContextData userContext): ILivestreamEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the livestream events of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of livestream events on the Prayer Content tab.
        /// Request Flow: ILivestreamEventService.GetLivestreamEventsAsync() -> ILivestreamEventRepository.GetLivestreamEventsAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure filters, sorts and pages in SQL and returns the total count in the same call.
        /// Repository Interaction: Runs StoredProcedure.LivestreamEventManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of LivestreamEventListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<LivestreamEventListResult>> GetLivestreamEventsAsync(LivestreamEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.LivestreamEventManage, parameters, async grid => new PagedResult<LivestreamEventListResult>
            {
                Items = [.. await grid.ReadAsync<LivestreamEventListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes livestream events of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: ILivestreamEventService.SaveLivestreamEventAsync() -> ILivestreamEventRepository.SaveLivestreamEventAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure adds when the identifier is 0, else changes the row of the caller's parish, and stamps the audit columns with the caller.
        /// Repository Interaction: Runs StoredProcedure.LivestreamEventManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> SaveLivestreamEventAsync(LivestreamEventDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: PrayerContentLimits.TitleMaxLength);
            parameters.Add(Params.LivestreamEvent.Presider, input.Presider, DbType.String, size: PrayerContentLimits.PresiderMaxLength);
            parameters.Add(Params.LivestreamEvent.StartsAt, input.StartsAt, DbType.DateTime2);
            parameters.Add(Params.LivestreamEvent.EndsAt, input.EndsAt, DbType.DateTime2);
            parameters.Add(Params.Common.WhenText, input.WhenText, DbType.String, size: PrayerContentLimits.WhenTextMaxLength);
            parameters.Add(Params.Common.Tag, input.Tag, DbType.String, size: PrayerContentLimits.TagMaxLength);
            parameters.Add(Params.LivestreamEvent.StreamUrl, input.StreamUrl, DbType.String, size: PrayerContentLimits.UrlMaxLength);
            parameters.Add(Params.LivestreamEvent.ReplayUrl, input.ReplayUrl, DbType.String, size: PrayerContentLimits.UrlMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LivestreamEventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the livestream events of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: ILivestreamEventService.DeleteLivestreamEventAsync() -> ILivestreamEventRepository.DeleteLivestreamEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure soft-deletes only a row of the caller's parish.
        /// Repository Interaction: Runs StoredProcedure.LivestreamEventManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when deleted, 0 otherwise.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> DeleteLivestreamEventAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LivestreamEventManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
