namespace CatholicConnect.Event.Infrastructure.Repositories.Attendee
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAttendeeRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Attendee_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class AttendeeRepository(IDapperHandler dapperHandler, UserContextData userContext): IAttendeeRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the attendees of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Attendees and Check-In lists.
        /// Request Flow: IAttendeeService.GetAttendeeListAsync() -> AttendeeRepository.GetAttendeeListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and filters as given; the header, the page and the total count are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An AttendeePage, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<AttendeePage?> GetAttendeeListAsync(AttendeeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.TicketId, query.TicketId, DbType.Int32);
            parameters.Add(Params.Common.IsPaid, query.IsPaid, DbType.Boolean);
            parameters.Add(Params.Attendee.CheckedIn, query.CheckedIn, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.AttendeeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<AttendeePage>();
                var items = await grid.ReadAsync<AttendeeRowResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            if (page is not null && page.Items.Count > 0)
            {
                var answerParameters = new DynamicParameters();
                answerParameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
                answerParameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
                answerParameters.Add(Params.Attendee.AttendeeIds, ConversionHelper.ToCommaList(page.Items.Select(item => item.Id)), DbType.AnsiString, size: AttendeeAnswerLimits.IdListMaxLength);
                await dapperHandler.QueryMultipleAsync(StoredProcedure.AttendeeAnswerList, answerParameters, async grid =>
                {
                    page.Questions = [.. await grid.ReadAsync<RegistrationQuestionResult>()];
                    page.Answers = [.. await grid.ReadAsync<AttendeeAnswerResult>()];
                    return true;
                }, CommandType.StoredProcedure);
            }

            return page;
        }

        /// <summary>
        /// Reads one attendee of an event with its answers, the questions of the event and its live tickets (the blank add form for id 0).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: IAttendeeService.GetAttendeeByIdAsync() -> AttendeeRepository.GetAttendeeByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the five result sets (header, attendee, answers, questions, tickets); no header row answers null; no attendee row leaves Attendee null.
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Two (by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An AttendeeDetailResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier, or 0 for the blank form.</param>
        /// <returns>The detail, or null when the event is not of the parish.</returns>
        public async Task<AttendeeDetailResult?> GetAttendeeByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.AttendeeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<AttendeeDetailResult>();
                var attendee = await grid.ReadFirstOrDefaultAsync<AttendeeDetailRowResult>();
                List<AttendeeAnswerResult> answers = [.. await grid.ReadAsync<AttendeeAnswerResult>()];
                List<RegistrationQuestionResult> questions = [.. await grid.ReadAsync<RegistrationQuestionResult>()];
                List<AttendeeTicketResult> tickets = [.. await grid.ReadAsync<AttendeeTicketResult>()];
                attendee?.Answers = answers;
                header?.Attendee = attendee;
                header?.Questions = questions;
                header?.Tickets = tickets;
                return header;
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads what the import template and the import validation need: the event header, the live tickets and the questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the import template and validate an import file.
        /// Request Flow: IAttendeeService.GetImportTemplateAsync() -> AttendeeRepository.GetImportTemplateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the three result sets (header, tickets, questions); no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Nine (import template) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An AttendeeImportTemplateResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The template data, or null when the event is not of the parish.</returns>
        public async Task<AttendeeImportTemplateResult?> GetImportTemplateAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var template = await dapperHandler.QueryMultipleAsync(StoredProcedure.AttendeeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<AttendeeImportTemplateResult>();
                List<ImportTicketResult> tickets = [.. await grid.ReadAsync<ImportTicketResult>()];
                List<RegistrationQuestionResult> questions = [.. await grid.ReadAsync<RegistrationQuestionResult>()];
                header?.Tickets = tickets;
                header?.Questions = questions;
                return header;
            }, CommandType.StoredProcedure);
            return template;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an attendee to an event through a staff booking.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IAttendeeService.AddAttendeeAsync() -> AttendeeRepository.AddAttendeeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The staff user is UserContextData.UserId and the parish UserContextData.ParishId; the answers are serialised to JSON (CommonMethods.SerializeObject).
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Three (add) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new attendee identifier, or an AttendeeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> AddAttendeeAsync(int eventId, AttendeeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.TicketId, input.TicketId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: BookingLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: BookingLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: BookingLimits.EmailMaxLength);
            parameters.Add(Params.Common.Answers, CommonMethods.SerializeObject(input.Answers), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.AttendeeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Imports attendees from the validated rows of an Excel file, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Import step of the Import Attendees page.
        /// Request Flow: IAttendeeService.ImportAttendeesAsync() -> AttendeeRepository.ImportAttendeesAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the rows were validated by the service.
        /// Business Logic: Reads the outcome row and, for the code -22, the rows the procedure refused (the second result set).
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Six (import) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome with the error rows.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="rowsJson">The rows as a JSON array.</param>
        /// <returns>The outcome.</returns>
        public async Task<AttendeeImportOutcomeResult> ImportAttendeesAsync(int eventId, string rowsJson)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Attendee.Rows, rowsJson, DbType.String, size: -1);
            var outcome = await dapperHandler.QueryMultipleAsync(StoredProcedure.AttendeeManage, parameters, async grid =>
            {
                var row = await grid.ReadSingleAsync<AttendeeImportOutcomeResult>();
                var errors = await grid.ReadAsync<AttendeeImportRowResult>();
                row.Errors = [.. errors];
                return row;
            }, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Checks an attendee in by the attendee code of this event.
        /// </summary>
        /// <remarks>
        /// Purpose: The scan box of the Check-In page.
        /// Request Flow: ICheckInService.CheckInAsync() -> AttendeeRepository.CheckInByCodeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the code was validated before the action ran.
        /// Business Logic: The staff user is UserContextData.UserId, stamped as CheckedInBy by the procedure; the event scopes the code.
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Seven (check in) and the code through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the attendee.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="code">The attendee code.</param>
        /// <returns>The outcome row.</returns>
        public async Task<CheckInOutcomeResult> CheckInByCodeAsync(int eventId, string code)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Code, code, DbType.AnsiString, size: AttendeeLimits.CodeMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CheckInOutcomeResult>(StoredProcedure.AttendeeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names, the e-mail and the answers of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IAttendeeService.UpdateAttendeeAsync() -> AttendeeRepository.UpdateAttendeeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The ticket never changes; the answers are serialised to JSON and replace the stored ones.
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Four (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an AttendeeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> UpdateAttendeeAsync(int eventId, int id, AttendeeBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: BookingLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: BookingLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: BookingLimits.EmailMaxLength);
            parameters.Add(Params.Common.Answers, CommonMethods.SerializeObject(input.Answers), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.AttendeeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Checks an attendee in by the identifier.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check In row action.
        /// Request Flow: ICheckInService.CheckInAttendeeAsync() -> AttendeeRepository.CheckInByIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: As the check-in by code; the code parameter stays NULL so the procedure looks the attendee up by id.
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Seven (check in) and the identifier through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the attendee.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<CheckInOutcomeResult> CheckInByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CheckInOutcomeResult>(StoredProcedure.AttendeeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Undoes the check-in of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: The Undo Check-In row action.
        /// Request Flow: ICheckInService.UndoCheckInAsync() -> AttendeeRepository.UndoCheckInAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a checked-in attendee can be undone (the procedure answers -21 otherwise).
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Eight (undo check-in) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the attendee.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<CheckInOutcomeResult> UndoCheckInAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CheckInOutcomeResult>(StoredProcedure.AttendeeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff-added or imported attendee that is not checked in.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an attendee row.
        /// Request Flow: IAttendeeService.DeleteAttendeeAsync() -> AttendeeRepository.DeleteAttendeeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a participant booking's attendee and a checked-in attendee and removes the empty staff booking.
        /// Repository Interaction: Runs StoredProcedure.AttendeeManage with ActionId DefaultNumber.Five (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or an AttendeeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> DeleteAttendeeAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.AttendeeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
