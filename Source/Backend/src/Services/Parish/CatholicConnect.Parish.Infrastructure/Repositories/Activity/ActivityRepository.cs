namespace CatholicConnect.Parish.Infrastructure.Repositories.Activity
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IActivityRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Activity_Manage through IDapperHandler for the parish of UserContextData and the parent kind of the controller; the organisers travel
    ///   as the table type Parish.IdType; only Result DTOs leave this layer.
    /// </summary>
    public class ActivityRepository(IDapperHandler dapperHandler, UserContextData userContext): IActivityRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the activities of one parent of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the activities grid of the church or of a council, association, community, base community or program.
        /// Request Flow: IActivityService.GetActivitiesAsync() -> IActivityRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the kind, the parent, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ActivityListResult.
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="query">The parent, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ActivityListResult>> GetListAsync(ActivityParentKind kind, ActivityQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, kind);
            parameters.Add(Params.Activity.ParentId, query.ParentId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ActivityManage, parameters, async grid => new PagedResult<ActivityListResult>
            {
                Items = [.. await grid.ReadAsync<ActivityListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one activity of the signed-in user's parish with its organisers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IActivityService.GetActivityAsync() -> IActivityRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An activity of another parish or kind is not found (no result set is returned).
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The activity with its organisers, or null.
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The activity, or null.</returns>
        public async Task<ActivityResult?> GetByIdAsync(ActivityParentKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Four, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var activity = await dapperHandler.QueryMultipleAsync(StoredProcedure.ActivityManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<ActivityResult>();
                row?.Organizers = [.. await grid.ReadAsync<LookupResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return activity;
        }

        /// <summary>
        /// Reads the parent and the Headed By choices of the activity form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parent header (name, establishment date, status) and the Headed By select.
        /// Request Flow: IActivityService.GetOptionsAsync() -> IActivityRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip; a parent not of the parish has no row and no choices.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The parent and the choices.
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="parentId">The parent (ignored for the church).</param>
        /// <returns>The parent and the choices.</returns>
        public async Task<ActivityOptionsResult> GetOptionsAsync(ActivityParentKind kind, int? parentId)
        {
            var parameters = Scope(DefaultNumber.Six, kind);
            parameters.Add(Params.Activity.ParentId, parentId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ActivityManage, parameters, async grid => new ActivityOptionsResult
            {
                Parent = await grid.ReadFirstOrDefaultAsync<ActivityParentResult>(),
                HeadedBy = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the activities of every kind of the signed-in user's parish in a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the month calendar of the Activities page.
        /// Request Flow: IActivityService.GetCalendarAsync() -> IActivityRepository.GetCalendarAsync() -> SQL Server.
        /// Validation Details: None; ActivityCalendarQueryDTOValidator limited the span.
        /// Business Logic: The activities of a deleted parent are left out by the procedure.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Seven (calendar) through IDapperHandler.QueryAsync.
        /// Response Details: The activities by start.
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The activities.</returns>
        public async Task<List<ActivityCalendarResult>> GetCalendarAsync(ActivityCalendarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven, ActivityParentKind.Church);
            parameters.Add(Params.Activity.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.Activity.ToDate, query.ToDate, DbType.Date);
            var activities = await dapperHandler.QueryAsync<ActivityCalendarResult>(StoredProcedure.ActivityManage, parameters, CommandType.StoredProcedure);
            return [.. activities];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity to a parent of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IActivityService.AddActivityAsync() -> IActivityRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the parent, its status and date, the
        /// organisers and the duplicate rule, and writes the activity and its organisers in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or an ActivitySaveStatus.
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the parent.</param>
        /// <returns>The outcome.</returns>
        public async Task<ActivitySaveResult> AddAsync(ActivityParentKind kind, ActivityDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, kind);
            parameters.Add(Params.Activity.ParentId, input.ParentId, DbType.Int32);
            using var organizers = ToIdTable(input.OrganizerIds);
            AddActivityParameters(parameters, input, organizers);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ActivitySaveResult>(StoredProcedure.ActivityManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IActivityService.UpdateActivityAsync() -> IActivityRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the parent is the row's; the organisers are replaced.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an ActivitySaveStatus.
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ActivitySaveResult> UpdateAsync(ActivityParentKind kind, ActivityUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            using var organizers = ToIdTable(input.OrganizerIds);
            AddActivityParameters(parameters, input, organizers);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ActivitySaveResult>(StoredProcedure.ActivityManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an activity of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of an activities grid.
        /// Request Flow: IActivityService.DeleteActivityAsync() -> IActivityRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; refused while the parent is inactive; scoped to the parish
        /// (the legacy delete matched every activity whose DioceseId was 0).
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an ActivitySaveStatus.
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ActivitySaveResult> DeleteAsync(ActivityParentKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Three, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ActivitySaveResult>(StoredProcedure.ActivityManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token and the parent kind.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="kind">The parent kind.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, ActivityParentKind kind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Activity.ParentKind, (byte)kind, DbType.Byte);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the organisers (the table type Parish.IdType; each id once).
        /// </summary>
        /// <param name="ids">The organiser ids.</param>
        /// <returns>The table to pass as StoredProcedure.IdType.</returns>
        public static DataTable ToIdTable(IEnumerable<int> ids)
        {
            ArgumentNullException.ThrowIfNull(ids);
            var table = new DataTable();
            table.Columns.Add(nameof(LookupResult.Id), typeof(int));
            foreach (int id in ids.Distinct())
            {
                table.Rows.Add(id);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share, with the organisers.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="organizers">The organisers as Parish.IdType rows.</param>
        public static void AddActivityParameters(DynamicParameters parameters, ActivityBaseDTO input, DataTable organizers)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(organizers);
            parameters.Add(Params.Activity.Title, input.Title, DbType.String, size: ActivityLimits.TitleMaxLength);
            parameters.Add(Params.Activity.StartsAt, input.StartsAt, DbType.DateTime2);
            parameters.Add(Params.Activity.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Activity.Scope, input.Scope, DbType.String, size: ActivityLimits.TextMaxLength);
            parameters.Add(Params.Activity.SponsoredBy, input.SponsoredBy, DbType.String, size: ActivityLimits.SponsorMaxLength);
            parameters.Add(Params.Activity.ParticipantsMen, input.ParticipantsMen, DbType.Int16);
            parameters.Add(Params.Activity.ParticipantsWomen, input.ParticipantsWomen, DbType.Int16);
            parameters.Add(Params.Activity.ParticipantsChildren, input.ParticipantsChildren, DbType.Int16);
            parameters.Add(Params.Activity.Expenses, input.Expenses, DbType.Decimal, precision: 16, scale: 2);
            parameters.Add(Params.Activity.Results, input.Results, DbType.String, size: ActivityLimits.TextMaxLength);
            parameters.Add(Params.Activity.Organizers, organizers.AsTableValuedParameter(StoredProcedure.IdType));
        }

        #endregion Helpers
    }
}
