namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Data access of the Job Portal sign-in on CFRSaaSApps: JobPortal.usp_Account_Manage (CFRSaaSApps scripts 006 and 013). The accounts come from the CFR
    /// users and their places (auth.UserProduct); there is no password sign-in (JP11, decision C-D2).
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one active Job Portal account (ActionId 2).
        /// </summary>
        /// <param name="accountId">The Job Portal account id.</param>
        /// <returns>The account, or null when it does not exist or is inactive.</returns>
        Task<AccountResult?> GetAccountByIdAsync(int accountId);

        /// <summary>
        /// Reads the active accounts of the same CFR user as an active account (ActionId 3).
        /// </summary>
        /// <param name="accountId">The Job Portal account id whose CFR user is used.</param>
        /// <returns>The accounts of the person, Poster roles first; empty when the account is inactive or unknown.</returns>
        Task<List<AccountResult>> GetAccountsSharingEmailAsync(int accountId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts or refreshes every account of a CFR user (one per CFR place) and returns the active ones (ActionId 1).
        /// </summary>
        /// <param name="cfrUserId">The CFR user id the launch exchange proved.</param>
        /// <returns>The active accounts of the person, Poster roles first; empty when the person has no CFR place.</returns>
        Task<List<AccountResult>> SyncAccountsAsync(Guid cfrUserId);

        #endregion POST Methods
    }
}
