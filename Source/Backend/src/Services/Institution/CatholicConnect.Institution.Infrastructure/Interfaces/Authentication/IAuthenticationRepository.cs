namespace CatholicConnect.Institution.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Data access of the sign-in, the session, the password change and the forgot / set password flow of the Institution portal.
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an Institution portal account by its e-mail with the outcome of the password check made in SQL Server.
        /// </summary>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no Institution portal account has the e-mail.</returns>
        Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password);

        /// <summary>
        /// Reads an Institution portal account by its identifier (no password check).
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null.</returns>
        Task<AccountCredentialResult?> GetAccountByIdAsync(int userId);

        /// <summary>
        /// Reads the institutions an account may open (Choose Your Institution).
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The institutions, ordered by name.</returns>
        Task<List<InstitutionOptionResult>> GetInstitutionsAsync(int userId);

        /// <summary>
        /// Reads an account in one institution: its role, row and the state of the account, the row and the institution.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The account in the institution, or null when it has no row there.</returns>
        Task<AccountInstitutionResult?> GetAccountInInstitutionAsync(int userId, int institutionId);

        /// <summary>
        /// Finds the one live Institution portal account with an e-mail (the CFR launch).
        /// </summary>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <returns>The account identifier, or 0 when none.</returns>
        Task<int> FindLaunchUserIdAsync(string email);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the time of a successful sign-in into an institution.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The number of rows changed.</returns>
        Task<int> RecordSignInAsync(int userId, int institutionId);

        /// <summary>
        /// Replaces the signed-in account's password when the current one is right.
        /// </summary>
        /// <param name="input">The current and the new password.</param>
        /// <returns>1 changed, 0 the current password is wrong.</returns>
        Task<int> ChangePasswordAsync(ChangePasswordDTO input);

        /// <summary>
        /// Stores the hash of a new forgot-password token for the account of an e-mail when it may use the portal and is under its request limit.
        /// </summary>
        /// <param name="email">The e-mail address.</param>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The account to mail, or null.</returns>
        Task<ResetUserResult?> CreateResetTokenAsync(string email, string tokenHash);

        /// <summary>
        /// Consumes an invitation or forgot-password token and sets the new password in one transaction.
        /// </summary>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>1 set, 0 the token is unknown, used or expired.</returns>
        Task<int> SetPasswordAsync(string tokenHash, string newPassword);

        #endregion POST Methods
    }
}
