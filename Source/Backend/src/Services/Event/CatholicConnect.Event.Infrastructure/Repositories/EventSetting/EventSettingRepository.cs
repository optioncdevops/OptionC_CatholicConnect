namespace CatholicConnect.Event.Infrastructure.Repositories.EventSetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventSettingRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_EventSetting_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class EventSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the settings of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Event Settings page.
        /// Request Flow: IEventSettingService.GetEventSettingAsync() -> EventSettingRepository.GetEventSettingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.EventSettingManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The settings, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The settings or null.</returns>
        public async Task<EventSettingResult?> GetEventSettingAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<EventSettingResult>(StoredProcedure.EventSettingManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the module switches of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Event Settings page.
        /// Request Flow: IEventSettingService.UpdateEventSettingAsync() -> EventSettingRepository.UpdateEventSettingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a change of the Discounts switch on a Completed event.
        /// Repository Interaction: Runs StoredProcedure.EventSettingManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or an EventSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The nine switches.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<EventSaveResult> UpdateEventSettingAsync(int eventId, EventSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.EventSetting.ChecklistEnabled, input.ChecklistEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.BudgetEnabled, input.BudgetEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.DonationEnabled, input.DonationEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.InKindGiftsEnabled, input.InKindGiftsEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.RegistrationFormEnabled, input.RegistrationFormEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.DiscountsEnabled, input.DiscountsEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.SponsorsEnabled, input.SponsorsEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.SpeakersEnabled, input.SpeakersEnabled, DbType.Boolean);
            parameters.Add(Params.EventSetting.PhotoGalleryEnabled, input.PhotoGalleryEnabled, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<EventSaveResult>(StoredProcedure.EventSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
