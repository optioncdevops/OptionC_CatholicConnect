namespace CatholicConnect.Event.Infrastructure.Repositories.PublicEvent
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPublicEventRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_PublicEvent_Manage through IDapperHandler; no parish and no user (the reads are anonymous); only Result DTOs leave this layer.
    /// </summary>
    public class PublicEventRepository(IDapperHandler dapperHandler): IPublicEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the public events that have not ended and are not Completed.
        /// </summary>
        /// <remarks>
        /// Purpose: The find-events page of the portal.
        /// Request Flow: IPublicEventService.GetEventListAsync() -> PublicEventRepository.GetEventListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging and the search as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.One (find events) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PublicEventListResult.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PublicEventListResult>> GetEventListAsync(PublicEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PublicEventManage, parameters, async grid => new PagedResult<PublicEventListResult>
            {
                Items = [.. await grid.ReadAsync<PublicEventListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the public page of an event with its images, speakers, sponsors and photos.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing page of an event.
        /// Request Flow: IPublicEventService.GetEventAsync() -> PublicEventRepository.GetEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the five result sets in one round trip; no event row answers null.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Two (event) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PublicEventResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The event, or null when it is not public.</returns>
        public async Task<PublicEventResult?> GetEventAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var row = await dapperHandler.QueryMultipleAsync(StoredProcedure.PublicEventManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<PublicEventResult>();
                var images = await grid.ReadAsync<PublicImageResult>();
                var speakers = await grid.ReadAsync<PublicSpeakerResult>();
                var sponsors = await grid.ReadAsync<PublicSponsorResult>();
                var photos = await grid.ReadAsync<PublicImageResult>();
                header?.Images = [.. images];
                header?.Speakers = [.. speakers];
                header?.Sponsors = [.. sponsors];
                header?.Photos = [.. photos];
                return header;
            }, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the live tickets of a public event with what is left and the offers of today.
        /// </summary>
        /// <remarks>
        /// Purpose: The ticket picker of the landing page.
        /// Request Flow: IPublicEventService.GetTicketsAsync() -> PublicEventRepository.GetTicketsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the header, the tickets and the offers in one round trip and attaches each offer to its ticket; no header row answers null. PaymentReady says whether the organisation of the event holds an active payment key (QueryText.EventPaymentReady).
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Three (tickets) through IDapperHandler.QueryMultipleAsync, then QueryText.EventPaymentReady.
        /// Response Details: A PublicTicketPage, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The ticket picker, or null when the event is not public.</returns>
        public async Task<PublicTicketPage?> GetTicketsAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PublicEventManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<PublicTicketPage>();
                List<PublicTicketResult> tickets = [.. await grid.ReadAsync<PublicTicketResult>()];
                List<PublicOfferResult> offers = [.. await grid.ReadAsync<PublicOfferResult>()];
                foreach (var ticket in tickets)
                {
                    ticket.Offers = [.. offers.Where(offer => offer.TicketId == ticket.Id)];
                }

                header?.Tickets = tickets;
                return header;
            }, CommandType.StoredProcedure);
            bool paymentReady = page is not null && await dapperHandler.QueryFirstOrDefaultAsync<bool>(QueryText.EventPaymentReady, new { EventId = eventId }, CommandType.Text);
            page?.PaymentReady = paymentReady;
            return page;
        }

        /// <summary>
        /// Prices one order of a ticket of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The running total of the ticket picker.
        /// Request Flow: IPublicEventService.GetPricePreviewAsync() -> PublicEventRepository.GetPricePreviewAsync() -> SQL Server.
        /// Validation Details: None; PricePreviewQueryDTOValidator ran before the action.
        /// Business Logic: The order's ticket numbers follow the tickets already sold (Event.fn_TicketOrderDiscount).
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Four (price preview) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The preview row (Result 1, 0 or -14).
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>The preview row.</returns>
        public async Task<PricePreviewResult> GetPricePreviewAsync(PricePreviewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.TicketId, query.TicketId, DbType.Int32);
            parameters.Add(Params.Common.Quantity, query.Quantity, DbType.Int32);
            var row = await dapperHandler.QuerySingleAsync<PricePreviewResult>(StoredProcedure.PublicEventManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the registration form of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The attendee questions of the checkout.
        /// Request Flow: IPublicEventService.GetRegistrationFormAsync() -> PublicEventRepository.GetRegistrationFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the header and the questions in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Five (registration form) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PublicRegistrationFormResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form, or null when the event is not public.</returns>
        public async Task<PublicRegistrationFormResult?> GetRegistrationFormAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.PublicEventManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<PublicRegistrationFormResult>();
                var questions = await grid.ReadAsync<RegistrationQuestionResult>();
                header?.Questions = [.. questions];
                return header;
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads the file name of a public image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the images of the landing page without a token.
        /// Request Flow: IPublicEventService.GetEventFileAsync() -> PublicEventRepository.GetFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a row of the public event of the given kind answers.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Six (file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="kind">The kind of image.</param>
        /// <param name="id">The image, speaker, sponsor or photo identifier.</param>
        /// <returns>The file name, or null.</returns>
        public async Task<string?> GetFileNameAsync(int eventId, PublicFileKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.PublicEvent.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.PublicEvent.FileId, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<PublicFileResult>(StoredProcedure.PublicEventManage, parameters, CommandType.StoredProcedure);
            return row?.FileName;
        }

        /// <summary>
        /// Reads the people in charge of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The contacts block of the landing page.
        /// Request Flow: IPublicEventService.GetEventContactsAsync() -> PublicEventRepository.GetEventContactsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the public check and the contacts in one round trip; no event row answers null.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Nine (public list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The contacts (name, job title, company, phone, e-mail), or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The contacts, or null when the event is not public.</returns>
        public async Task<List<PublicContactResult>?> GetEventContactsAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var contacts = await dapperHandler.QueryMultipleAsync(StoredProcedure.ContactManage, parameters, async grid =>
            {
                var publicEvent = await grid.ReadFirstOrDefaultAsync<PublicEventIdResult>();
                var items = await grid.ReadAsync<PublicContactResult>();
                return publicEvent is null ? null : items.ToList();
            }, CommandType.StoredProcedure);
            return contacts;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a pledge a visitor made on the public event page.
        /// </summary>
        /// <remarks>
        /// Purpose: Donate Now on the landing page (nothing is charged).
        /// Request Flow: IPublicEventService.DonateAsync() -> PublicEventRepository.AddPledgeAsync() -> SQL Server.
        /// Validation Details: None; PledgeDTOValidator ran before the action. The text values are sent typed and trimmed to the column sizes.
        /// Business Logic: The procedure checks that the event is public, not Completed, fund-raising and takes donations, and refuses a repeat from the same e-mail address and an hour that is full.
        /// Repository Interaction: Runs StoredProcedure.DonationPledgeManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="input">The pledge.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddPledgeAsync(PledgeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: PledgeLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: PledgeLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: PledgeLimits.EmailMaxLength);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal, precision: 18, scale: PledgeLimits.AmountScale);
            parameters.Add(Params.Common.Message, input.Message, DbType.String, size: PledgeLimits.MessageMaxLength);
            parameters.Add(Params.Donation.CooldownMinutes, PledgeLimits.CooldownMinutes, DbType.Int32);
            parameters.Add(Params.Donation.MaxPerHour, PledgeLimits.MaxPerHour, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.DonationPledgeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
