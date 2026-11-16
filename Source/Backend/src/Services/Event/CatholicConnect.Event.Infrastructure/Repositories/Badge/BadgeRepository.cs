namespace CatholicConnect.Event.Infrastructure.Repositories.Badge
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IBadgeRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Badge_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class BadgeRepository(IDapperHandler dapperHandler, UserContextData userContext): IBadgeRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the people (attendees and speakers) of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The people table of the Badges page.
        /// Request Flow: IBadgeService.GetBadgePeopleAsync() -> BadgeRepository.GetBadgePeopleAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and role as given; the header, the page and the total count are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.BadgeManage with ActionId DefaultNumber.One (people) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A BadgePeoplePage, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and role values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<BadgePeoplePage?> GetBadgePeopleAsync(BadgePeopleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Badge.Role, query.Role, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BadgeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<BadgePeoplePage>();
                var items = await grid.ReadAsync<BadgePersonResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the templates of an event (the system ones first) with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The template picker and the Badge Templates page.
        /// Request Flow: IBadgeService.GetBadgeTemplatesAsync() -> BadgeRepository.GetBadgeTemplatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the header and the templates; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.BadgeManage with ActionId DefaultNumber.Two (templates) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A BadgeTemplatePage, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The templates, or null when the event is not of the parish.</returns>
        public async Task<BadgeTemplatePage?> GetBadgeTemplatesAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BadgeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<BadgeTemplatePage>();
                var items = await grid.ReadAsync<BadgeTemplateResult>();
                header?.Items = [.. items];
                return header;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one template of an event or a system template.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a template.
        /// Request Flow: IBadgeService.GetBadgeTemplateByIdAsync() -> BadgeRepository.GetBadgeTemplateByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A template of another event, or of an event of another parish, is not found.
        /// Repository Interaction: Runs StoredProcedure.BadgeManage with ActionId DefaultNumber.Three (template by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The template, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The template, or null.</returns>
        public async Task<BadgeTemplateResult?> GetBadgeTemplateByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<BadgeTemplateResult>(StoredProcedure.BadgeManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the stored file name of the background image of a template.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the background image.
        /// Request Flow: IBadgeService.GetBadgeTemplateImageAsync() and PrintBadgesAsync() -> BadgeRepository.GetBadgeFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result 0 for a template that is neither a system one nor of the event; FileName null when it has no background.
        /// Repository Interaction: Runs StoredProcedure.BadgeManage with ActionId DefaultNumber.Seven (background file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> GetBadgeFileAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BadgeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reads the print data: the event header with the template and the people of the keys.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the printable document and the preview.
        /// Request Flow: IBadgeService.PrintBadgesAsync() and PreviewBadgeAsync() -> BadgeRepository.GetBadgePrintDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the keys are serialised as a JSON array of texts.
        /// Business Logic: No header row answers null; the procedure skips people of other events.
        /// Repository Interaction: Runs StoredProcedure.BadgeManage with ActionId DefaultNumber.Six (print data) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The print data, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="templateId">The template identifier.</param>
        /// <param name="keys">The keys of the people, in print order.</param>
        /// <returns>The print data, or null.</returns>
        public async Task<BadgePrintData?> GetBadgePrintDataAsync(int eventId, int templateId, IReadOnlyList<string> keys)
        {
            ArgumentNullException.ThrowIfNull(keys);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, templateId, DbType.Int32);
            parameters.Add(Params.Badge.Keys, CommonMethods.SerializeObject(keys), DbType.String, size: -1);
            var data = await dapperHandler.QueryMultipleAsync(StoredProcedure.BadgeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<BadgePrintHeaderResult>();
                var people = await grid.ReadAsync<BadgePrintPersonResult>();
                return header is null ? null : new BadgePrintData { Header = header, People = [.. people] };
            }, CommandType.StoredProcedure);
            return data;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a badge template to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Badge Template form.
        /// Request Flow: IBadgeService.SaveBadgeTemplateAsync() -> BadgeRepository.AddBadgeTemplateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The creator is UserContextData.UserId; the file name is the server's, never the client's.
        /// Repository Interaction: Runs StoredProcedure.BadgeManage with ActionId DefaultNumber.Four (add template) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new template identifier, or a BadgeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The template.</param>
        /// <param name="fileName">The server-chosen background file name, or null.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddBadgeTemplateAsync(int eventId, BadgeTemplateDTO input, string? fileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: BadgeLimits.TitleMaxLength);
            parameters.Add(Params.Badge.BodyText, input.BodyText, DbType.String, size: BadgeLimits.BodyMaxLength);
            parameters.Add(Params.Badge.TextColor, input.TextColor, DbType.AnsiStringFixedLength, size: BadgeLimits.ColorLength);
            parameters.Add(Params.Badge.FontSize, input.FontSize, DbType.Byte);
            parameters.Add(Params.Badge.Alignment, input.Alignment, DbType.Byte);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: BadgeLimits.StoredFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BadgeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a badge template of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a template.
        /// Request Flow: IBadgeService.DeleteBadgeTemplateAsync() -> BadgeRepository.DeleteBadgeTemplateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A system template is refused by the procedure; the outcome carries the background file name to remove.
        /// Repository Interaction: Runs StoredProcedure.BadgeManage with ActionId DefaultNumber.Five (delete template) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the file name, or a BadgeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteBadgeTemplateAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.BadgeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
