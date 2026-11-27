namespace CatholicConnect.Donor.Application.Services.EventDonor
{
    /// <summary>
    /// Business-logic implementation of IEventDonorService for the Donor microservice.
    /// Service Responsibility:
    /// - Reads the event cards and the event details of the events the caller may see (the procedure decides: a donor sees the fund-raising,
    ///   not-deleted, not-suspended events of his accepted, subscribed memberships with an active licence; an Admin the not-deleted events of his
    ///   organisation), sets CanPay of each event through IPaymentGateway (the set-up never leaves the server), and serves the event images of
    ///   those events from DonorFilePaths.EventImageFolder under ApplicationFilePath:Doc_BasePath (Event/GetImage stays Admin only).
    /// </summary>
    public class EventDonorService(IEventDonorRepository repository, IPaymentGateway gateway, IFileHandlerService fileHandler, UserContextData userContext, ILogger<EventDonorService> logger): IEventDonorService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the event cards of the caller's organisations; each card says whether Donate is offered.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor Events page (legacy GetEventInformation: the donor from the browser, memberships not accepted, every status, the
        /// provider set-up sent to the browser, defects 9 and 14).
        /// Request Flow: EventDonorController.GetEvents() -> EventDonorService.GetEventsAsync() -> IEventDonorRepository.GetEventsAsync().
        /// Validation Details: EventDonorQueryDTOValidator ran before the action (paging, status 1 to 3).
        /// Business Logic: CanPay = IPaymentGateway.CanPay answers true for the event's organisation and the caller's account.
        /// Repository Interaction: Calls IEventDonorRepository.GetEventsAsync() (Donor.usp_EventDonor_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult (each card's IsInWishlist and WishlistId answered by the
        /// procedure and passed on unchanged); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the shown status.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetEventsAsync(EventDonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetEventsAsync(query);
                foreach (var item in page.Items)
                {
                    item.CanPay = gateway.CanPay(new PaymentSetupResult { OrganizationId = item.OrganizationId, ProviderOrganizationId = item.ProviderOrganizationId, ProviderUserId = item.ProviderUserId });
                }

                result.ResultData = page;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorEventsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the details of an event the caller may see, with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Details (legacy get-explore-event-details: any event, the organisation name from another database, the wrong status
        /// labels, a hard-coded Invited By block, defects 13 and 15).
        /// Request Flow: EventDonorController.GetEventDetails() -> EventDonorService.GetEventDetailsAsync() -> IEventDonorRepository.GetEventDetailsAsync().
        /// Validation Details: EventDonorKeyDTOValidator ran before the action.
        /// Business Logic: No row (an event the caller may not see: another organisation, deleted, not fund-raising or suspended for a donor) ->
        /// NotFound "No Record Found."; else CanPay as for the cards (always false for an Admin: the details are read only for him). IsInWishlist
        /// and WishlistId are answered by the procedure (the caller's listed wishlist row of the event and its id; false and 0 for an Admin)
        /// and passed on unchanged.
        /// Repository Interaction: Calls IEventDonorRepository.GetEventDetailsAsync() (Donor.usp_EventDonor_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with the DonorEventDetailResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the details.</returns>
        public async Task<ResultArgs> GetEventDetailsAsync(EventDonorKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var detail = await repository.GetEventDetailsAsync(key);
                if (detail is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    detail.CanPay = userContext.RoleId == (int)DonorRole.Donor && gateway.CanPay(new PaymentSetupResult { OrganizationId = detail.OrganizationId, ProviderOrganizationId = detail.ProviderOrganizationId, ProviderUserId = detail.ProviderUserId });
                    result.ResultData = detail;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonorEventDetailsFailed, key.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns an image file of an event the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The event images of the donor screens (legacy pages loaded the files straight from the web root; phase 3 left Make Donation
        /// without images because Event/GetImage is Admin only).
        /// Request Flow: EventDonorController.GetImage() -> EventDonorService.GetImageAsync() -> IEventDonorRepository.GetImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: EventDonorImageDTOValidator ran before the action.
        /// Business Logic: Reads the file from DonorFilePaths.EventImageFolder; an unknown image, an event the caller may not see, or a missing
        /// file (logged) is NotFound. The media type follows the extension (PNG or JPEG), as Event/GetImage.
        /// Repository Interaction: Calls IEventDonorRepository.GetImageFileNameAsync() (Donor.usp_EventDonor_Manage ActionId 3).
        /// Response Details: Success with a FileDownloadResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The event and the image.</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetImageAsync(EventDonorImageDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var stored = await repository.GetImageFileNameAsync(key);
                string? fileName = stored?.FileName;
                byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(DonorFilePaths.EventImageFolder, fileName);
                if (!string.IsNullOrEmpty(fileName) && content is null)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.EventImageFileMissing, key.ImageId, key.EventId);
                }

                if (string.IsNullOrEmpty(fileName) || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    string extension = Path.GetExtension(fileName).ToLowerInvariant();
                    string contentType = string.Equals(extension, ImageUploadLimits.PngExtension, StringComparison.Ordinal) ? DonorFilePaths.PngContentType : DonorFilePaths.JpegContentType;
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = contentType };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.EventImageFailed, key.EventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
