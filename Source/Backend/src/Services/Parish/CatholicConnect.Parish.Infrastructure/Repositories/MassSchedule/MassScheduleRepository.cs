namespace CatholicConnect.Parish.Infrastructure.Repositories.MassSchedule
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMassScheduleRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_MassSchedule_Manage and Parish.usp_MassPlace_Manage through IDapperHandler for the parish of UserContextData (the procedures accept its
    ///   mission parishes as churches); the days and times travel as table types; only Result DTOs leave this layer.
    /// </summary>
    public class MassScheduleRepository(IDapperHandler dapperHandler, UserContextData userContext): IMassScheduleRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the signed-in parish and its live mission parishes with their schedule counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the first grid of the Mass Schedule page.
        /// Request Flow: IMassScheduleService.GetChurchesAsync() -> IMassScheduleRepository.GetChurchesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish first, then its mission parishes by name (a handful, unpaged).
        /// Repository Interaction: Runs StoredProcedure.MassScheduleManage with ActionId DefaultNumber.Five through IDapperHandler.QueryAsync.
        /// Response Details: The churches.
        /// </remarks>
        /// <returns>The churches.</returns>
        public async Task<List<MassChurchResult>> GetChurchesAsync()
        {
            var churches = await dapperHandler.QueryAsync<MassChurchResult>(StoredProcedure.MassScheduleManage, Scope(DefaultNumber.Five), CommandType.StoredProcedure);
            return [.. churches];
        }

        /// <summary>
        /// Reads the schedule of one church, one row per time.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the schedule grid and the read-only view of a church.
        /// Request Flow: IMassScheduleService.GetScheduleAsync() -> IMassScheduleRepository.GetScheduleAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A church that is not the parish or one of its mission parishes has no rows; a church holds a few dozen rows, so unpaged.
        /// Repository Interaction: Runs StoredProcedure.MassScheduleManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The rows by type, day, date and time.
        /// </remarks>
        /// <param name="churchId">The parish or one of its mission parishes.</param>
        /// <returns>The rows.</returns>
        public async Task<List<MassScheduleRowResult>> GetScheduleAsync(int churchId)
        {
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.MassSchedule.ChurchId, churchId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<MassScheduleRowResult>(StoredProcedure.MassScheduleManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads one schedule with its days and times.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the schedule dialog.
        /// Request Flow: IMassScheduleService.GetMassScheduleAsync() -> IMassScheduleRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A schedule of another parish returns no result set.
        /// Repository Interaction: Runs StoredProcedure.MassScheduleManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The schedule, or null.
        /// </remarks>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>The schedule, or null.</returns>
        public async Task<MassScheduleResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var schedule = await dapperHandler.QueryMultipleAsync(StoredProcedure.MassScheduleManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<MassScheduleResult>();
                row?.DayIds = [.. await grid.ReadAsync<byte>()];
                row?.Times = [.. await grid.ReadAsync<MassScheduleTimeResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return schedule;
        }

        /// <summary>
        /// Reads the lists of the schedule form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Type, Days, Place and Language selects.
        /// Request Flow: IMassScheduleService.GetOptionsAsync() -> IMassScheduleRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Four result sets in one round trip; the places are the parish's.
        /// Repository Interaction: Runs StoredProcedure.MassScheduleManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<MassScheduleOptionsResult> GetOptionsAsync()
        {
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MassScheduleManage, Scope(DefaultNumber.Seven), async grid => new MassScheduleOptionsResult
            {
                Types = [.. await grid.ReadAsync<LookupResult>()],
                Days = [.. await grid.ReadAsync<MassDayResult>()],
                Places = [.. await grid.ReadAsync<LookupResult>()],
                Languages = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the places of the parish with their usage.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Schedule Location grid.
        /// Request Flow: IMassScheduleService.GetPlacesAsync() -> IMassScheduleRepository.GetPlacesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live places of the parish by name, with InUse (a handful, unpaged).
        /// Repository Interaction: Runs StoredProcedure.MassPlaceManage with ActionId DefaultNumber.Five through IDapperHandler.QueryAsync.
        /// Response Details: The places.
        /// </remarks>
        /// <returns>The places.</returns>
        public async Task<List<MassPlaceResult>> GetPlacesAsync()
        {
            var places = await dapperHandler.QueryAsync<MassPlaceResult>(StoredProcedure.MassPlaceManage, Scope(DefaultNumber.Five), CommandType.StoredProcedure);
            return [.. places];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a schedule to the parish or one of its mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule dialog in add mode.
        /// Request Flow: IMassScheduleService.AddMassScheduleAsync() -> IMassScheduleRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the church, the days, the date, the times,
        /// the places, the languages and the duplicate rules, and writes the schedule, its days and times in one transaction.
        /// Repository Interaction: Runs StoredProcedure.MassScheduleManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MassScheduleSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the church and the type.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassScheduleSaveResult> AddAsync(MassScheduleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.MassSchedule.ChurchId, input.ChurchId, DbType.Int32);
            parameters.Add(Params.MassSchedule.TypeId, input.TypeId, DbType.Byte);
            using var days = ToDayTable(input.DayIds);
            using var times = ToTimeTable(input.Times);
            AddScheduleParameters(parameters, input, days, times);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MassScheduleSaveResult>(StoredProcedure.MassScheduleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds (Id 0) or renames a place of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Schedule Location dialog.
        /// Request Flow: IMassScheduleService.SavePlaceAsync() -> IMassScheduleRepository.SavePlaceAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Id 0 inserts (CreatedBy), a positive id renames (UpdatedBy); the name is unique in the parish.
        /// Repository Interaction: Runs StoredProcedure.MassPlaceManage with ActionId DefaultNumber.One or DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The place.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassScheduleSaveResult> SavePlaceAsync(MassPlaceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(input.Id > 0 ? DefaultNumber.Two : DefaultNumber.One);
            parameters.Add(Params.Common.Id, input.Id > 0 ? input.Id : null, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: MassScheduleLimits.PlaceNameMaxLength);
            parameters.Add(input.Id > 0 ? Params.Common.UpdatedBy : Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MassScheduleSaveResult>(StoredProcedure.MassPlaceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule of the parish or one of its mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule dialog in edit mode.
        /// Request Flow: IMassScheduleService.UpdateMassScheduleAsync() -> IMassScheduleRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the church and the type are the row's; the days and times are
        /// replaced.
        /// Repository Interaction: Runs StoredProcedure.MassScheduleManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassScheduleSaveResult> UpdateAsync(MassScheduleUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            using var days = ToDayTable(input.DayIds);
            using var times = ToTimeTable(input.Times);
            AddScheduleParameters(parameters, input, days, times);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MassScheduleSaveResult>(StoredProcedure.MassScheduleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a schedule of the parish or one of its mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the schedule grid.
        /// Request Flow: IMassScheduleService.DeleteMassScheduleAsync() -> IMassScheduleRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Scoped to the parish and its mission parishes (the legacy deleted by bare id on an anonymous controller).
        /// Repository Interaction: Runs StoredProcedure.MassScheduleManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassScheduleSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MassScheduleSaveResult>(StoredProcedure.MassScheduleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes (soft delete) a place of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Schedule Location grid.
        /// Request Flow: IMassScheduleService.DeletePlaceAsync() -> IMassScheduleRepository.DeletePlaceAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Refused while a live schedule uses the place (MS-4).
        /// Repository Interaction: Runs StoredProcedure.MassPlaceManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="id">The place identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassScheduleSaveResult> DeletePlaceAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MassScheduleSaveResult>(StoredProcedure.MassPlaceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the days (Parish.MassScheduleDayType; each day once).
        /// </summary>
        /// <param name="dayIds">The days.</param>
        /// <returns>The table to pass as StoredProcedure.MassScheduleDayType.</returns>
        public static DataTable ToDayTable(IEnumerable<byte> dayIds)
        {
            ArgumentNullException.ThrowIfNull(dayIds);
            var table = new DataTable();
            table.Columns.Add(nameof(MassDayResult.Id), typeof(byte));
            foreach (byte dayId in dayIds.Distinct())
            {
                table.Rows.Add(dayId);
            }

            return table;
        }

        /// <summary>
        /// Builds the table-valued parameter of the times (Parish.MassScheduleTimeType, numbered in the order given).
        /// </summary>
        /// <param name="times">The times.</param>
        /// <returns>The table to pass as StoredProcedure.MassScheduleTimeType.</returns>
        public static DataTable ToTimeTable(IEnumerable<MassScheduleTimeDTO> times)
        {
            ArgumentNullException.ThrowIfNull(times);
            var table = new DataTable();
            table.Columns.Add(nameof(MassScheduleTimeResult.RowNo), typeof(int));
            table.Columns.Add(nameof(MassScheduleTimeResult.StartsAt), typeof(TimeSpan));
            table.Columns.Add(nameof(MassScheduleTimeResult.PlaceId), typeof(int));
            table.Columns.Add(nameof(MassScheduleTimeResult.LanguageId), typeof(int));
            table.Columns.Add(nameof(MassScheduleTimeResult.Note), typeof(string));
            int rowNo = 0;
            foreach (var time in times)
            {
                table.Rows.Add(++rowNo, time.StartsAt, time.PlaceId, time.LanguageId, time.Note);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share, with the days and times.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="days">The days as Parish.MassScheduleDayType rows.</param>
        /// <param name="times">The times as Parish.MassScheduleTimeType rows.</param>
        public static void AddScheduleParameters(DynamicParameters parameters, MassScheduleBaseDTO input, DataTable days, DataTable times)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(days);
            ArgumentNullException.ThrowIfNull(times);
            parameters.Add(Params.MassSchedule.ScheduleDate, input.ScheduleDate, DbType.Date);
            parameters.Add(Params.MassSchedule.Description, input.Description, DbType.String, size: MassScheduleLimits.TextMaxLength);
            parameters.Add(Params.MassSchedule.Days, days.AsTableValuedParameter(StoredProcedure.MassScheduleDayType));
            parameters.Add(Params.MassSchedule.Times, times.AsTableValuedParameter(StoredProcedure.MassScheduleTimeType));
        }

        #endregion Helpers
    }
}
