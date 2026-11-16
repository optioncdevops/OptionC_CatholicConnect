namespace CatholicConnect.Diocese.Infrastructure.Repositories.Activity
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IActivityRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Activity_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class ActivityRepository(IDapperHandler dapperHandler, UserContextData userContext): IActivityRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the activities of one ministry or program.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Activities tab.
        /// Request Flow: IActivityService.GetActivityListAsync() -> IActivityRepository.GetActivityListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the owner kind, the owner and the paging, search and sort values; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ActivitySummaryResult (empty when the owner is not a live one of the diocese and kind).
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="query">The owner and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ActivitySummaryResult>> GetActivityListAsync(ActivityOwnerKind kind, ActivityQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.OwnerId, query.OwnerId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ActivityManage, parameters, async grid => new PagedResult<ActivitySummaryResult>
            {
                Items = [.. await grid.ReadAsync<ActivitySummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one activity with its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the activity form.
        /// Request Flow: IActivityService.GetActivityByIdAsync() -> IActivityRepository.GetActivityByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the owner kind and UserContextData.DioceseId, so an activity of another diocese or owner kind is not found.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Four (get) through IDapperHandler.QueryMultipleAsync (the activity, then its organizers).
        /// Response Details: The activity with its organizers, or null.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The activity or null.</returns>
        public async Task<ActivityResult?> GetActivityByIdAsync(ActivityOwnerKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var activity = await dapperHandler.QueryMultipleAsync(StoredProcedure.ActivityManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<ActivityResult>();
                var organizers = await grid.ReadAsync<ActivityOrganizerResult>();
                row?.Organizers = [.. organizers];
                return row;
            }, CommandType.StoredProcedure);
            return activity;
        }

        /// <summary>
        /// Reads the owner and the people that may head an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Headed By list and the date limits of the activity form.
        /// Request Flow: IActivityService.GetActivityOptionsAsync() -> IActivityRepository.GetActivityOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the owner kind, the owner, the search prefix and the number of rows.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The owner (null when not found) and the people.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="query">The owner, the search prefix and the number of rows.</param>
        /// <returns>The owner and the people.</returns>
        public async Task<ActivityOptionsResult> GetActivityOptionsAsync(ActivityOwnerKind kind, ActivityPersonQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.OwnerId, query.OwnerId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ActivityManage, parameters, async grid => new ActivityOptionsResult
            {
                Owner = await grid.ReadFirstOrDefaultAsync<ActivityOwnerResult>(),
                People = [.. await grid.ReadAsync<ActivityPersonResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity with its organizers, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IActivityService.AddActivityAsync() -> IActivityRepository.AddActivityAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the data.
        /// Business Logic: Passes the organizers as one JSON array, UserContextData.DioceseId and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or a negative code.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="input">The values of the new activity.</param>
        /// <returns>The new id or a negative code.</returns>
        public async Task<int> AddActivityAsync(ActivityOwnerKind kind, ActivityDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = ActivityParameters.ForSave(kind, input, (int)DefaultNumber.One, userContext.DioceseId);
            parameters.Add(Params.Common.OwnerId, input.OwnerId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ActivityManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity and replaces its organizers, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IActivityService.UpdateActivityAsync() -> IActivityRepository.UpdateActivityAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the owner kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the owner is the row's own.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The outcome code.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        public async Task<ActivitySaveStatus> UpdateActivityAsync(ActivityOwnerKind kind, ActivityUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = ActivityParameters.ForSave(kind, input, (int)DefaultNumber.Two, userContext.DioceseId);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ActivityManage, parameters, CommandType.StoredProcedure);
            return (ActivitySaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an activity (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Activities tab.
        /// Request Flow: IActivityService.DeleteActivityAsync() -> IActivityRepository.DeleteActivityAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the owner kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or OwnerInactive.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ActivitySaveStatus> DeleteActivityAsync(ActivityOwnerKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ActivityManage, parameters, CommandType.StoredProcedure);
            return (ActivitySaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
