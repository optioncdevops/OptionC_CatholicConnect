namespace CatholicConnect.Donor.Application.Contracts.Wishlist
{
    /// <summary>
    /// Service contract of My Wishlist in the Donor microservice (D-A.30, D-A.41).
    /// Acts as the business-logic layer between WishlistController and IWishlistRepository, IGivingRepository, IPaymentRepository and IPaymentGateway.
    /// Responsibility:
    /// - Declares the list, the count, the add, the remove and the payment of the wishlist, and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IWishlistService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's wishlist with the joined groups; each row says whether it can be paid.
        /// </summary>
        /// <remarks>
        /// Purpose: My Wishlist.
        /// Request Flow: WishlistController.GetList() -> IWishlistService.GetListAsync() -> IWishlistRepository.GetListAsync().
        /// Validation Details: WishlistQueryDTOValidator ran before the action.
        /// Business Logic: CanPay = the event is available and IPaymentGateway.CanPay answers true for its organisation.
        /// Repository Interaction: Calls IWishlistRepository.GetListAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(WishlistQueryDTO query);

        /// <summary>
        /// Returns the number of listed rows of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The "events in your wishlist" check.
        /// Request Flow: WishlistController.GetCount() -> IWishlistService.GetCountAsync() -> IWishlistRepository.GetCountAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IWishlistRepository.GetCountAsync().
        /// Response Details: Success with the count, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the count.</returns>
        Task<ResultArgs> GetCountAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event to the caller's wishlist.
        /// </summary>
        /// <remarks>
        /// Purpose: Interested on an event card.
        /// Request Flow: WishlistController.Add() -> IWishlistService.AddAsync() -> IWishlistRepository.AddAsync().
        /// Validation Details: WishlistAddDTOValidator ran before the action.
        /// Business Logic: Done -> Created; AlreadyAdded -> Success "Already Added To Wishlist."; NotFound -> NotFound.
        /// Repository Interaction: Calls IWishlistRepository.AddAsync().
        /// Response Details: ResultArgs with the outcome row.
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddAsync(WishlistAddDTO input);

        /// <summary>
        /// Pays rows of the wishlist: each row is saved as a one-time donation and charged through the payment gateway.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay on My Wishlist.
        /// Request Flow: WishlistController.Pay() -> IWishlistService.PayAsync() -> IGivingRepository, IPaymentGateway, IPaymentRepository.
        /// Validation Details: WishlistPayDTOValidator ran before the action.
        /// Business Logic: Every row is checked before any charge; then each row is saved, charged and its result applied.
        /// Repository Interaction: Calls IGivingRepository.GetFormAsync(), CreateAsync() and IPaymentRepository.ApplyResultAsync().
        /// Response Details: ResultArgs with the summary per row.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the summary.</returns>
        Task<ResultArgs> PayAsync(WishlistPayDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a listed row of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove on My Wishlist.
        /// Request Flow: WishlistController.Remove() -> IWishlistService.RemoveAsync() -> IWishlistRepository.RemoveAsync().
        /// Validation Details: WishlistKeyDTOValidator ran before the action.
        /// Business Logic: Done -> Success "Removed Successfully."; NotFound -> NotFound.
        /// Repository Interaction: Calls IWishlistRepository.RemoveAsync().
        /// Response Details: ResultArgs with the outcome row.
        /// </remarks>
        /// <param name="key">The wishlist row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveAsync(WishlistKeyDTO key);

        #endregion DELETE Methods
    }
}
