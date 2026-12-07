namespace CatholicConnect.DPCommon.Application.Contracts.UserSignature
{
    /// <summary>
    /// The signature of a sign-in account (one per account, dbo.UserDetails.SignatureFileName; never for a Member), shared by the Diocese and Parish services:
    /// My Profile (the own scope) and the Diocese and Parish Staff forms (the diocese and parish scopes). The image is printed where the user signs a certificate.
    /// </summary>
    public interface IUserSignatureService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signature of an account in the scope as an image file.
        /// </summary>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <returns>ResultArgs containing a FileDownloadResult, or the refusal.</returns>
        Task<ResultArgs> GetSignatureAsync(UserSignatureScope scope, int id);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Stores the signature of an account in the scope, replacing the previous one.
        /// </summary>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSignatureAsync(UserSignatureScope scope, int id, UserSignatureImageDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the signature of an account in the scope.
        /// </summary>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSignatureAsync(UserSignatureScope scope, int id);

        #endregion DELETE Methods
    }
}
