namespace CatholicConnect.Event.Infrastructure.Repositories.Invitation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInvitationRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Invitation_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class InvitationRepository(IDapperHandler dapperHandler, UserContextData userContext): IInvitationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the recipients of the invitations of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the invitation history of the Send Invitations page.
        /// Request Flow: IInvitationService.GetInvitationListAsync() -> InvitationRepository.GetInvitationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the total count are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.InvitationManage with ActionId DefaultNumber.Three (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An EventContentPage of InvitationResult, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<EventContentPage<InvitationResult>?> GetInvitationListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.InvitationManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventContentPage<InvitationResult>>();
                var items = await grid.ReadAsync<InvitationResult>();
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
        /// Reads the event header of the share page.
        /// </summary>
        /// <remarks>
        /// Purpose: Name the event on the Marketing page and check it is of the parish before the links are built.
        /// Request Flow: IInvitationService.GetShareLinksAsync() -> InvitationRepository.GetShareHeaderAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish has no row.
        /// Repository Interaction: Runs StoredProcedure.InvitationManage with ActionId DefaultNumber.Four (share header) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The header, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The header, or null when the event is not of the parish.</returns>
        public async Task<EventHeaderResult?> GetShareHeaderAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<EventHeaderResult>(StoredProcedure.InvitationManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an invitation of an event with its recipients, all Not Sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Record the invitation before any mail is sent.
        /// Request Flow: IInvitationService.SendInvitationAsync() -> InvitationRepository.AddInvitationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The recipients are passed trimmed and comma separated (an e-mail address holds no comma); the procedure removes duplicates.
        /// Repository Interaction: Runs StoredProcedure.InvitationManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new invitation identifier, or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The invitation.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<TicketingSaveResult> AddInvitationAsync(int eventId, InvitationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Subject, input.Subject, DbType.String, size: InvitationLimits.SubjectMaxLength);
            parameters.Add(Params.Common.Message, input.Message, DbType.String, size: InvitationLimits.MessageMaxLength);
            parameters.Add(Params.Invitation.Recipients, string.Join(InvitationLimits.RecipientSeparator, input.Recipients.Select(email => email.Trim())), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.InvitationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Marks the recipients of an invitation the mail service sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Record which mails went out.
        /// Request Flow: IInvitationService.SendInvitationAsync() -> InvitationRepository.MarkInvitationSentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only recipients of this invitation of the event of the parish are marked.
        /// Repository Interaction: Runs StoredProcedure.InvitationManage with ActionId DefaultNumber.Two (mark sent) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the number of recipients marked.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="invitationId">The invitation identifier.</param>
        /// <param name="emails">The e-mail addresses that were sent.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> MarkInvitationSentAsync(int eventId, int invitationId, List<string> emails)
        {
            ArgumentNullException.ThrowIfNull(emails);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, invitationId, DbType.Int32);
            parameters.Add(Params.Invitation.Recipients, string.Join(InvitationLimits.RecipientSeparator, emails), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.InvitationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
