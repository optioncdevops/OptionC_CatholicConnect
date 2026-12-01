namespace CatholicConnect.Event.Application.Services.PublicEvent
{
    /// <summary>
    /// Business-logic implementation of IPublicEventService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the anonymous reads of the public portal; only public events answer data (decision P5-6), and only their own images are
    ///   served, from the service's file folder (decision P5-15). No user is involved: these reads run without a token.
    /// </summary>
    public class PublicEventService(IPublicEventRepository repository, ISupportDataRepository supportDataRepository, IFileHandlerService fileHandler, IPublicLinkProtector linkProtector, ILogger<PublicEventService> logger): IPublicEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the public events that have not ended and are not Completed.
        /// </summary>
        /// <remarks>
        /// Purpose: The find-events page.
        /// Request Flow: PublicEventController.GetEvents() -> PublicEventService.GetEventListAsync() -> IPublicEventRepository.GetEventListAsync().
        /// Validation Details: PublicEventQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a normal answer; every card gets the encrypted token its public address carries (the event identifier is never put in an address).
        /// Repository Interaction: Calls IPublicEventRepository.GetEventListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetEventListAsync(PublicEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetEventListAsync(query);
                foreach (var item in page.Items)
                {
                    item.LinkToken = linkProtector.Protect(item.Id);
                }

                result.ResultData = page;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetEventListAsync), 0);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the public page of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration and sharing landing pages.
        /// Request Flow: PublicEventController.GetEvent() -> PublicEventService.GetEventAsync() -> IPublicEventRepository.GetEventAsync().
        /// Validation Details: None.
        /// Business Logic: A non-public event answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPublicEventRepository.GetEventAsync().
        /// Response Details: Success with a PublicEventResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the event.</returns>
        public async Task<ResultArgs> GetEventAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                var row = await repository.GetEventAsync(eventId);
                result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = row;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetEventAsync), eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the ticket picker of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The tickets with what is left and their offers of today.
        /// Request Flow: PublicEventController.GetTickets() -> PublicEventService.GetTicketsAsync() -> IPublicEventRepository.GetTicketsAsync().
        /// Validation Details: None.
        /// Business Logic: A non-public event answers NotFound.
        /// Repository Interaction: Calls IPublicEventRepository.GetTicketsAsync().
        /// Response Details: Success with a PublicTicketPage; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the tickets.</returns>
        public async Task<ResultArgs> GetTicketsAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetTicketsAsync(eventId);
                result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = page;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetTicketsAsync), eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Prices one order of a ticket of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The running total of the ticket picker.
        /// Request Flow: PublicEventController.GetPricePreview() -> PublicEventService.GetPricePreviewAsync() -> IPublicEventRepository.GetPricePreviewAsync().
        /// Validation Details: PricePreviewQueryDTOValidator ran before the action.
        /// Business Logic: Result 0 (a ticket that is not of a public event) answers NotFound; -14 answers UnprocessableEntity with EventMessages.PreviewQuantityOutsideOrder.
        /// Repository Interaction: Calls IPublicEventRepository.GetPricePreviewAsync().
        /// Response Details: Success with a PricePreviewResult; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>ResultArgs containing the preview.</returns>
        public async Task<ResultArgs> GetPricePreviewAsync(PricePreviewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var row = await repository.GetPricePreviewAsync(query);
                if (row.Result == (int)TicketingSaveStatus.Done)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
                else
                {
                    result.StatusCode = row.Result == (int)TicketingSaveStatus.QuantityOutsideOrder ? ErrorCodes.UnprocessableEntity : ErrorCodes.NotFound;
                    result.StatusMessage = row.Result == (int)TicketingSaveStatus.QuantityOutsideOrder ? EventMessages.PreviewQuantityOutsideOrder : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetPricePreviewAsync), query.EventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the registration form of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The attendee questions of the checkout.
        /// Request Flow: PublicEventController.GetRegistrationForm() -> PublicEventService.GetRegistrationFormAsync() -> IPublicEventRepository.GetRegistrationFormAsync().
        /// Validation Details: None.
        /// Business Logic: A non-public event answers NotFound.
        /// Repository Interaction: Calls IPublicEventRepository.GetRegistrationFormAsync().
        /// Response Details: Success with a PublicRegistrationFormResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetRegistrationFormAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetRegistrationFormAsync(eventId);
                result.StatusCode = form is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = form is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = form;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetRegistrationFormAsync), eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a public image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The images of the landing page.
        /// Request Flow: PublicEventController.GetEventFile() -> PublicEventService.GetEventFileAsync() -> IPublicEventRepository.GetFileNameAsync(), IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: The folder is the one of the kind (EventFilePaths: images, logos, speakers, sponsors, gallery) under ApplicationFilePath:Doc_BasePath;
        /// an unknown kind, a row that is not of a public event, or a file missing from the folder (logged as a warning) answers NotFound; the content type follows
        /// the extension (PNG, JPEG or GIF).
        /// Repository Interaction: Calls IPublicEventRepository.GetFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="kind">The kind of image.</param>
        /// <param name="id">The image, speaker, sponsor or photo identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetEventFileAsync(int eventId, PublicFileKind kind, int id)
        {
            var result = new ResultArgs();
            try
            {
                string? folder = kind switch
                {
                    PublicFileKind.Image => EventFilePaths.ImageFolder,
                    PublicFileKind.OrganizerLogo => EventFilePaths.LogoFolder,
                    PublicFileKind.Speaker => EventFilePaths.SpeakerLogoFolder,
                    PublicFileKind.Sponsor => EventFilePaths.SponsorLogoFolder,
                    PublicFileKind.Photo => EventFilePaths.GalleryFolder,
                    _ => null
                };
                string? fileName = folder is null ? null : await repository.GetFileNameAsync(eventId, kind, id);
                byte[]? content = folder is null || fileName is null ? null : await fileHandler.GetFileAsync(folder, fileName);
                if (fileName is not null && content is null)
                {
                    AppLogger.LogWarning(logger, null, EventLogMessages.PublicFileMissing, fileName, eventId);
                }

                if (fileName is null || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult
                    {
                        Content = content,
                        ContentType = string.Equals(Path.GetExtension(fileName), EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : string.Equals(Path.GetExtension(fileName), EventLimits.GifExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.GifContentType : EventFilePaths.JpegContentType
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetEventFileAsync), eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the countries for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Country select of the sign-up form.
        /// Request Flow: PublicEventController.GetCountries() -> PublicEventService.GetCountryListAsync() -> ISupportDataRepository.GetCountryListAsync().
        /// Validation Details: CountryQueryDTOValidator ran before the action.
        /// Business Logic: The list is global (dbo.Country); the same read as the staff Countries page.
        /// Repository Interaction: Calls ISupportDataRepository.GetCountryListAsync().
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCountryListAsync(CountryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await supportDataRepository.GetCountryListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetCountryListAsync), 0);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the states of a country for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The State select of the sign-up form.
        /// Request Flow: PublicEventController.GetStates() -> PublicEventService.GetStateListAsync() -> ISupportDataRepository.GetStateListAsync().
        /// Validation Details: StateQueryDTOValidator ran before the action.
        /// Business Logic: The list is global (dbo.State).
        /// Repository Interaction: Calls ISupportDataRepository.GetStateListAsync().
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The country, the paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetStateListAsync(StateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await supportDataRepository.GetStateListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetStateListAsync), 0);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the people in charge of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The contacts block of the landing page.
        /// Request Flow: PublicEventController.GetEventContacts() -> PublicEventService.GetEventContactsAsync() -> IPublicEventRepository.GetEventContactsAsync().
        /// Validation Details: None.
        /// Business Logic: An event that is not public answers NotFound with "No Record Found."; a public event without contacts answers an empty list.
        /// Repository Interaction: Calls IPublicEventRepository.GetEventContactsAsync().
        /// Response Details: Success with the contacts (name, job title, company, phone, e-mail); NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the contacts.</returns>
        public async Task<ResultArgs> GetEventContactsAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                var contacts = await repository.GetEventContactsAsync(eventId);
                result.StatusCode = contacts is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = contacts is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = contacts;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PublicEventReadFailed, nameof(GetEventContactsAsync), eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Turns the encrypted link of a public event back into its event identifier.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration and sharing landing pages open from an address that carries an encrypted token, not the identifier.
        /// Request Flow: PublicEventController.ResolveLink() -> PublicEventService.ResolveLinkAsync() -> IPublicLinkProtector.Unprotect().
        /// Validation Details: None; a token that is empty, altered or from another key is not valid.
        /// Business Logic: Decrypts the token; an invalid token answers NotFound with "No Record Found.", the same answer as an event that is not public.
        /// Response Details: Success with a PublicLinkResult; NotFound.
        /// </remarks>
        /// <param name="token">The encrypted token of the link.</param>
        /// <returns>ResultArgs containing the event identifier.</returns>
        public Task<ResultArgs> ResolveLinkAsync(string token)
        {
            var result = new ResultArgs();
            int? eventId = linkProtector.Unprotect(token);
            if (eventId is null)
            {
                result.StatusCode = ErrorCodes.NotFound;
                result.StatusMessage = ErrorMessages.NoRecordFound;
            }
            else
            {
                result.ResultData = new PublicLinkResult { EventId = eventId.Value };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }

            return Task.FromResult(result);
        }
        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a pledge a visitor made on the public event page (Donate Now).
        /// </summary>
        /// <remarks>
        /// Purpose: The Donate Now page of the portal; nothing is charged, the organiser sees the pledge in the Pledges tab of the Donations page.
        /// Request Flow: PublicEventController.Donate() -> PublicEventService.DonateAsync() -> IPublicEventRepository.AddPledgeAsync().
        /// Validation Details: PledgeDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome (DonationSaveStatus) to a status code and a catalog message; the event, its public state, its Completed state, the Donation switch and the fund-raising flag are read by the procedure, never trusted from the request.
        /// Repository Interaction: Calls IPublicEventRepository.AddPledgeAsync().
        /// Response Details: Created with "Thank You. Your Pledge Has Been Recorded." and the new id; NotFound; Conflict (Completed, module off, not fund-raising, a repeat or a full hour); InternalServerError (logged without the name, e-mail address or message).
        /// </remarks>
        /// <param name="input">The pledge.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DonateAsync(PledgeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.AddPledgeAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result switch
                {
                    > 0 => (ErrorCodes.Created, EventMessages.PledgeRecorded),
                    (int)PledgeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                    (int)PledgeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                    (int)PledgeSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.DonationsDisabled),
                    (int)PledgeSaveStatus.NotFundRaising => (ErrorCodes.Conflict, EventMessages.PledgeNotFundRaising),
                    (int)PledgeSaveStatus.TooSoon => (ErrorCodes.Conflict, EventMessages.PledgeTooSoon),
                    (int)PledgeSaveStatus.TooMany => (ErrorCodes.Conflict, EventMessages.PledgeTooMany),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                if (saved.Result > 0)
                {
                    result.ResultData = saved.Result;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PledgeFailed, input.EventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
