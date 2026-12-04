namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Data access of the Job Portal sign-in: the organization users of the Donor and Event database (read only) and JobPortal.usp_Account_Manage (script 674).
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the organization users of an e-mail from the Donor and Event database (optionccom_ed), read only.
        /// </summary>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <returns>The organization users of the e-mail; empty when there is none.</returns>
        Task<List<OrganizationUserResult>> GetOrganizationUsersAsync(string email);

        /// <summary>
        /// Reads one active Job Portal account (ActionId 2).
        /// </summary>
        /// <param name="accountId">The Job Portal account id.</param>
        /// <returns>The account, or null when it does not exist or is inactive.</returns>
        Task<AccountResult?> GetAccountByIdAsync(int accountId);

        /// <summary>
        /// Reads the active accounts that share the e-mail of an active account (ActionId 3).
        /// </summary>
        /// <param name="accountId">The Job Portal account id whose e-mail is used.</param>
        /// <returns>The accounts of the e-mail, Poster roles first; empty when the account is inactive or unknown.</returns>
        Task<List<AccountResult>> GetAccountsSharingEmailAsync(int accountId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts or refreshes every account of an e-mail and returns the active ones (ActionId 1).
        /// </summary>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <param name="organizationUsersJson">The organization users of the e-mail as a JSON array.</param>
        /// <returns>The active accounts of the e-mail, Poster roles first; empty when the e-mail has no account in our system.</returns>
        Task<List<AccountResult>> SyncAccountsAsync(string email, string organizationUsersJson);

        #endregion POST Methods
    }
}
