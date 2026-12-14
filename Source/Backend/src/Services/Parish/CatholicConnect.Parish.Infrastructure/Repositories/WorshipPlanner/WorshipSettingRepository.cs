namespace CatholicConnect.Parish.Infrastructure.Repositories.WorshipPlanner
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IWorshipSettingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_WorshipSetting_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class WorshipSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IWorshipSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the default times and the office periods of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Worship Settings form and prefill a new service or rehearsal.
        /// Request Flow: IWorshipSettingService.GetSettingAsync() / IWorshipServiceService.GetOptionsAsync() -> IWorshipSettingRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One row of times per parish, or none before the first save; the office periods by day and time (script 887).
        /// Repository Interaction: Runs StoredProcedure.WorshipSettingManage with ActionId DefaultNumber.Two (get) through IDapperHandler.QueryMultipleAsync (two
        /// result sets).
        /// Response Details: The settings with the office periods, or null when the parish has saved neither.
        /// </remarks>
        /// <returns>The settings, or null.</returns>
        public async Task<WorshipSettingResult?> GetAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var setting = await dapperHandler.QueryMultipleAsync(StoredProcedure.WorshipSettingManage, parameters, async grid =>
            {
                var times = await grid.ReadFirstOrDefaultAsync<WorshipSettingResult>();
                var officeTimings = await grid.ReadAsync<OfficeTimingResult>();
                var result = times ?? new WorshipSettingResult();
                result.OfficeTimings = [.. officeTimings];
                return times is null && result.OfficeTimings.Count == 0 ? null : result;
            }, CommandType.StoredProcedure);
            return setting;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts or updates the default times of the signed-in user's parish and replaces its office periods.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Worship Settings form.
        /// Request Flow: IWorshipSettingService.SaveSettingAsync() -> IWorshipSettingRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy (the procedure stamps CreatedBy with it on the first save); the
        /// office periods go as Parish.ParishOfficeTimingType rows (ToOfficeTimingTable).
        /// Repository Interaction: Runs StoredProcedure.WorshipSettingManage with ActionId DefaultNumber.One (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0 when the parish is gone, -5 when an office period is not valid.
        /// </remarks>
        /// <param name="input">The twelve times and the office periods.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> SaveAsync(WorshipSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.WorshipPlanner.WeekdayMassStartsAt, input.WeekdayMassStartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.WeekdayMassEndsAt, input.WeekdayMassEndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.WeekdayRehearsalStartsAt, input.WeekdayRehearsalStartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.WeekdayRehearsalEndsAt, input.WeekdayRehearsalEndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SundayMassStartsAt, input.SundayMassStartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SundayMassEndsAt, input.SundayMassEndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SundayRehearsalStartsAt, input.SundayRehearsalStartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SundayRehearsalEndsAt, input.SundayRehearsalEndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SpecialMassStartsAt, input.SpecialMassStartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SpecialMassEndsAt, input.SpecialMassEndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SpecialRehearsalStartsAt, input.SpecialRehearsalStartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.SpecialRehearsalEndsAt, input.SpecialRehearsalEndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.OfficeTimings, ToOfficeTimingTable(input.OfficeTimings).AsTableValuedParameter(StoredProcedure.ParishOfficeTimingType));
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Builds the Parish.ParishOfficeTimingType rows of the office periods, numbered from 1 in the order given.
        /// </summary>
        /// <param name="officeTimings">The office periods (validated: a week day, both times, the closing after the opening).</param>
        /// <returns>The table to pass as StoredProcedure.ParishOfficeTimingType.</returns>
        public static DataTable ToOfficeTimingTable(IEnumerable<OfficeTimingDTO> officeTimings)
        {
            ArgumentNullException.ThrowIfNull(officeTimings);
            var table = new DataTable();
            table.Columns.Add(nameof(MassScheduleTimeResult.RowNo), typeof(int));
            table.Columns.Add(nameof(OfficeTimingDTO.DayId), typeof(byte));
            table.Columns.Add(nameof(OfficeTimingDTO.OpensAt), typeof(TimeSpan));
            table.Columns.Add(nameof(OfficeTimingDTO.ClosesAt), typeof(TimeSpan));
            int rowNo = 0;
            foreach (var timing in officeTimings)
            {
                table.Rows.Add(++rowNo, timing.DayId, timing.OpensAt, timing.ClosesAt);
            }

            return table;
        }

        #endregion Helpers
    }
}
