namespace CatholicConnect.Donor.Infrastructure.Interfaces.Wishlist
{
    /// <summary>
    /// Data access of My Wishlist (Donor.usp_Wishlist_Manage). The caller is always UserContextData.UserId.
    /// </summary>
    public interface IWishlistRepository
    {
        /// <summary>
        /// Returns one page of the caller's wishlist with the joined groups.
        /// </summary>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page (CanPay not yet set).</returns>
        Task<WishlistPagedResult> GetListAsync(WishlistQueryDTO query);

        /// <summary>
        /// Returns the number of listed rows of the caller.
        /// </summary>
        /// <returns>The count.</returns>
        Task<WishlistCountResult> GetCountAsync();

        /// <summary>
        /// Adds an event to the caller's wishlist (restores a removed row; AlreadyAdded for a listed one).
        /// </summary>
        /// <param name="input">The event.</param>
        /// <returns>The outcome row.</returns>
        Task<WishlistSaveResult> AddAsync(WishlistAddDTO input);

        /// <summary>
        /// Removes a listed row of the caller.
        /// </summary>
        /// <param name="key">The wishlist row.</param>
        /// <returns>The outcome row.</returns>
        Task<WishlistSaveResult> RemoveAsync(WishlistKeyDTO key);
    }
}
