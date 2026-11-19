namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of WishlistController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeWishlistService: RecordingFake, IWishlistService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(WishlistQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetCountAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCountAsync()
        {
            return Record(nameof(GetCountAsync));
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(WishlistAddDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records PayAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PayAsync(WishlistPayDTO input)
        {
            return Record(nameof(PayAsync), input);
        }

        /// <summary>Records RemoveAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveAsync(WishlistKeyDTO key)
        {
            return Record(nameof(RemoveAsync), key);
        }
    }
}
