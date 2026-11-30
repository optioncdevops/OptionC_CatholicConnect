namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreSetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreSettingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreSetting_Manage through IDapperHandler with the parish and the user of UserContextData on every action; the hours travel as
    ///   Parish.StoreHourType; only Result DTOs leave this layer.
    /// </summary>
    public class StoreSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the store settings of the parish with the seven opening hours.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Store Settings tab.
        /// Request Flow: IStoreSettingService.GetStoreSettingAsync() -> IStoreSettingRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish that never saved the settings gets the defaults (the store off, the name "Parish Store", the parish address and office contact).
        /// Repository Interaction: Runs StoredProcedure.StoreSettingManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryMultipleAsync (the settings, the hours).
        /// Response Details: The settings with the seven hours, or null when the parish is gone.
        /// </remarks>
        /// <returns>The settings, or null.</returns>
        public async Task<StoreSettingResult?> GetAsync()
        {
            var parameters = Scope(DefaultNumber.One);
            var setting = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSettingManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<StoreSettingResult>();
                var hours = await grid.ReadAsync<StoreHourResult>();
                row?.Hours = [.. hours];
                return row;
            }, CommandType.StoredProcedure);
            return setting;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the store settings and the opening hours of the parish in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Store Settings tab.
        /// Request Flow: IStoreSettingService.SaveStoreSettingAsync() -> IStoreSettingRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish, UserContextData.UserId (UpdatedBy) and the hours as Parish.StoreHourType; the procedure creates the settings row of the parish
        /// when there is none and refuses prices without a currency.
        /// Repository Interaction: Runs StoredProcedure.StoreSettingManage with ActionId DefaultNumber.Two (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The settings and the hours.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> SaveAsync(StoreSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var hours = ToHourTable(input.Hours);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.StoreSetting.IsEnabled, input.IsEnabled, DbType.Boolean);
            parameters.Add(Params.StoreSetting.StoreName, input.StoreName, DbType.String, size: StoreLimits.StoreNameMaxLength);
            parameters.Add(Params.StoreSetting.About, input.About, DbType.String, size: StoreLimits.AboutMaxLength);
            parameters.Add(Params.StoreSetting.Location, input.Location, DbType.String, size: StoreLimits.LocationMaxLength);
            parameters.Add(Params.StoreSetting.MapLink, input.MapLink, DbType.String, size: StoreLimits.MapLinkMaxLength);
            parameters.Add(Params.StoreSetting.ContactPhone, input.ContactPhone, DbType.String, size: StoreLimits.ContactPhoneMaxLength);
            parameters.Add(Params.StoreSetting.ContactEmail, input.ContactEmail, DbType.String, size: StoreLimits.ContactEmailMaxLength);
            parameters.Add(Params.StoreSetting.HoursNote, input.HoursNote, DbType.String, size: StoreLimits.HoursNoteMaxLength);
            parameters.Add(Params.StoreSetting.NoticeText, input.NoticeText, DbType.String, size: StoreLimits.NoticeTextMaxLength);
            parameters.Add(Params.StoreSetting.NoticeFrom, input.NoticeFrom, DbType.Date);
            parameters.Add(Params.StoreSetting.NoticeTo, input.NoticeTo, DbType.Date);
            parameters.Add(Params.StoreSetting.ShowPrices, input.ShowPrices, DbType.Boolean);
            parameters.Add(Params.StoreSetting.Currency, input.Currency, DbType.StringFixedLength, size: StoreLimits.CurrencyLength);
            parameters.Add(Params.StoreSetting.ShowQuantity, input.ShowQuantity, DbType.Boolean);
            parameters.Add(Params.StoreSetting.StaleAfterDays, input.StaleAfterDays, DbType.Int16);
            parameters.Add(Params.StoreSetting.DefaultLowStock, input.DefaultLowStock, DbType.Int32);
            parameters.Add(Params.StoreSetting.Hours, hours.AsTableValuedParameter(StoredProcedure.StoreHourType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the opening hours (Parish.StoreHourType; each weekday once, the last entry of a day wins).
        /// </summary>
        /// <param name="hours">The hours.</param>
        /// <returns>The table to pass as StoredProcedure.StoreHourType.</returns>
        public static DataTable ToHourTable(IEnumerable<StoreHourDTO> hours)
        {
            ArgumentNullException.ThrowIfNull(hours);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreHourDTO.DayOfWeek), typeof(byte));
            table.Columns.Add(nameof(StoreHourDTO.IsOpen), typeof(bool));
            table.Columns.Add(nameof(StoreHourDTO.OpenTime), typeof(TimeSpan));
            table.Columns.Add(nameof(StoreHourDTO.CloseTime), typeof(TimeSpan));
            foreach (var hour in hours.GroupBy(hour => hour.DayOfWeek).Select(group => group.Last()))
            {
                table.Rows.Add(hour.DayOfWeek, hour.IsOpen, hour.OpenTime is null ? DBNull.Value : hour.OpenTime.Value, hour.CloseTime is null ? DBNull.Value : hour.CloseTime.Value);
            }

            return table;
        }

        #endregion Helpers
    }
}
