namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.UserSignature
{
    /// <summary>
    /// Data access of the signature of a sign-in account (dbo.UserDetails.SignatureFileName), shared by the Diocese and Parish services. The scope values (the user,
    /// the diocese, the parish) come from UserContextData, never from the caller.
    /// </summary>
    public interface IUserSignatureRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the stored signature file name of an account in the scope.
        /// </summary>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope (the signed-in user is used).</param>
        /// <returns>The file name row (its name is null when the account has no signature), or null when the account is not found in the scope.</returns>
        Task<UserSignatureFileResult?> GetFileNameAsync(UserSignatureScope scope, int id);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the stored signature file name of an account in the scope.
        /// </summary>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope (the signed-in user is used).</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome with the replaced file to remove.</returns>
        Task<UserSignatureOutcomeResult> SetFileNameAsync(UserSignatureScope scope, int id, string fileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Clears the stored signature file name of an account in the scope.
        /// </summary>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope (the signed-in user is used).</param>
        /// <returns>The outcome with the cleared file to remove.</returns>
        Task<UserSignatureOutcomeResult> ClearFileNameAsync(UserSignatureScope scope, int id);

        #endregion DELETE Methods
    }
}
