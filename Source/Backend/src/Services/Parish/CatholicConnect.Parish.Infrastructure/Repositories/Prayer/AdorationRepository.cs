namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAdorationRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Adoration_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class AdorationRepository(IDapperHandler dapperHandler, UserContextData userContext): IAdorationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads a day of adoration with its hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The adoration hours grid.
        /// Request Flow: IAdorationService.GetAdorationAsync() -> IAdorationRepository.GetAdorationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Without a date the procedure takes the next day from today that has hours.
        /// Repository Interaction: Runs StoredProcedure.AdorationManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An AdorationResult; the date is null when no day is planned.
        /// </remarks>
        /// <param name="query">The day, or none.</param>
        /// <returns>The day and its hours.</returns>
        public async Task<AdorationResult> GetAdorationAsync(AdorationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DayDate, query.Date?.Date, DbType.Date);
            var adoration = await dapperHandler.QueryMultipleAsync(StoredProcedure.AdorationManage, parameters, async grid =>
            {
                var day = await grid.ReadSingleAsync<AdorationDayRow>();
                var hours = await grid.ReadAsync<AdorationHourResult>();
                return new AdorationResult { DayDate = day.DayDate, Location = day.Location, Hours = [.. hours] };
            }, CommandType.StoredProcedure);
            return adoration;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs the caller up for an hour.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign Up button of an adoration hour.
        /// Request Flow: IAdorationService.SignUpAsync() -> IAdorationRepository.SignUpAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure accepts only an upcoming hour of the parish and refuses a second sign-up.
        /// Repository Interaction: Runs StoredProcedure.AdorationManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1, 0 or -1 in Result.
        /// </remarks>
        /// <param name="input">The hour.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<AdorationSaveResult> SignUpAsync(AdorationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<AdorationSaveResult>(StoredProcedure.AdorationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Cancels the caller's sign-up for an hour.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Sign Up button of an adoration hour.
        /// Request Flow: IAdorationService.CancelAsync() -> IAdorationRepository.CancelAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure removes only the caller's own sign-up in the caller's parish.
        /// Repository Interaction: Runs StoredProcedure.AdorationManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when cancelled, 0 otherwise.
        /// </remarks>
        /// <param name="id">The adoration hour identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<AdorationSaveResult> CancelAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<AdorationSaveResult>(StoredProcedure.AdorationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
