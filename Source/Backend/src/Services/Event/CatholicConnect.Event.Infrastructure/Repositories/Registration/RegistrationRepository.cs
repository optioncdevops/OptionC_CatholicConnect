namespace CatholicConnect.Event.Infrastructure.Repositories.Registration
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRegistrationRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_RegistrationSetting_Manage and Event.usp_RegistrationForm_Manage through IDapperHandler; the parish and the user come from UserContextData;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class RegistrationRepository(IDapperHandler dapperHandler, UserContextData userContext): IRegistrationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the registration settings of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Settings page.
        /// Request Flow: IRegistrationService.GetRegistrationSettingAsync() -> RegistrationRepository.GetRegistrationSettingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish has no row; an event without saved settings answers the defaults (registration off).
        /// Repository Interaction: Runs StoredProcedure.RegistrationSettingManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The settings, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The settings, or null when the event is not of the parish.</returns>
        public async Task<RegistrationSettingResult?> GetRegistrationSettingAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<RegistrationSettingResult>(StoredProcedure.RegistrationSettingManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the registration form of an event with the event header and its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Form page.
        /// Request Flow: IRegistrationService.GetRegistrationFormAsync() -> RegistrationRepository.GetRegistrationFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The header and the questions are read in one round trip; no header row (an event of another parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.RegistrationFormManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The form, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form, or null when the event is not of the parish.</returns>
        public async Task<RegistrationFormResult?> GetRegistrationFormAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.RegistrationFormManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<RegistrationFormResult>();
                var questions = await grid.ReadAsync<RegistrationQuestionResult>();
                header?.Questions = [.. questions];
                return header;
            }, CommandType.StoredProcedure);
            return form;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the registration settings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Settings page.
        /// Request Flow: IRegistrationService.SaveRegistrationSettingAsync() -> RegistrationRepository.SaveRegistrationSettingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date texts were validated before the action ran.
        /// Business Logic: The procedure checks the event and the Completed lock, clears the period when registration is off, and checks the end against the event.
        /// Repository Interaction: Runs StoredProcedure.RegistrationSettingManage with ActionId DefaultNumber.Two (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<TicketingSaveResult> SaveRegistrationSettingAsync(int eventId, RegistrationSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Registration.IsRegistrationEnabled, input.IsRegistrationEnabled, DbType.Boolean);
            parameters.Add(Params.Registration.StartDate, ConversionHelper.ToDateOnlyNull(input.StartDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Registration.EndDate, ConversionHelper.ToDateOnlyNull(input.EndDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Registration.MaxRegistrations, input.MaxRegistrations, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.RegistrationSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the registration form of an event whole.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Form page.
        /// Request Flow: IRegistrationService.SaveRegistrationFormAsync() -> RegistrationRepository.SaveRegistrationFormAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The questions are serialised to a JSON array (CommonMethods.SerializeObject, PascalCase names) in the order of the form; the procedure
        /// updates, adds and removes them in one transaction.
        /// Repository Interaction: Runs StoredProcedure.RegistrationFormManage with ActionId DefaultNumber.Two (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<TicketingSaveResult> SaveRegistrationFormAsync(int eventId, RegistrationFormDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: RegistrationLimits.TitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: RegistrationLimits.DescriptionMaxLength);
            parameters.Add(Params.Common.Questions, CommonMethods.SerializeObject(input.Questions), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.RegistrationFormManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one question of the registration form of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a question.
        /// Request Flow: IRegistrationService.DeleteRegistrationQuestionAsync() -> RegistrationRepository.DeleteRegistrationQuestionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and deletes the question.
        /// Repository Interaction: Runs StoredProcedure.RegistrationFormManage with ActionId DefaultNumber.Three (delete a question) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The question identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<TicketingSaveResult> DeleteRegistrationQuestionAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.RegistrationFormManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
