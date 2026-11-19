namespace CatholicConnect.Donor.Application.Contracts.EventDonor
{
    /// <summary>
    /// Service contract of the donor-side events in the Donor microservice (D-A.36, D-B.6, PHASE.md 1.1 Q7, Q12, Q13).
    /// Acts as the business-logic layer between EventDonorController and IEventDonorRepository, IPaymentGateway and IFileHandlerService.
    /// Responsibility:
    /// - Declares the event cards, the event details and the image read of events the caller may see, and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IEventDonorService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the event cards of the caller's organisations; each card says whether Donate is offered.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor Events page.
        /// Request Flow: EventDonorController.GetEvents() -> IEventDonorService.GetEventsAsync() -> IEventDonorRepository.GetEventsAsync().
        /// Validation Details: EventDonorQueryDTOValidator ran before the action.
        /// Business Logic: CanPay = IPaymentGateway.CanPay for the event's organisation and the caller's account.
        /// Repository Interaction: Calls IEventDonorRepository.GetEventsAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the shown status.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetEventsAsync(EventDonorQueryDTO query);

        /// <summary>
        /// Returns the details of an event the caller may see, with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Details.
        /// Request Flow: EventDonorController.GetEventDetails() -> IEventDonorService.GetEventDetailsAsync() -> IEventDonorRepository.GetEventDetailsAsync().
        /// Validation Details: EventDonorKeyDTOValidator ran before the action.
        /// Business Logic: An event the caller may not see is NotFound; CanPay as for the cards.
        /// Repository Interaction: Calls IEventDonorRepository.GetEventDetailsAsync().
        /// Response Details: Success with the details, NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the details.</returns>
        Task<ResultArgs> GetEventDetailsAsync(EventDonorKeyDTO key);

        /// <summary>
        /// Returns an image file of an event the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The event images of the donor screens (cards, details, Make Donation).
        /// Request Flow: EventDonorController.GetImage() -> IEventDonorService.GetImageAsync() -> IEventDonorRepository.GetImageFileNameAsync() and IFileHandlerService.
        /// Validation Details: EventDonorImageDTOValidator ran before the action.
        /// Business Logic: An unknown image, an event the caller may not see or a missing file is NotFound.
        /// Repository Interaction: Calls IEventDonorRepository.GetImageFileNameAsync().
        /// Response Details: Success with a FileDownloadResult, NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="key">The event and the image.</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetImageAsync(EventDonorImageDTO key);

        #endregion GET Methods
    }
}
