namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.UserSignature
{
    /// <summary>
    /// The stored signature file name of an account (ActionId 1 of dbo.usp_UserSignature_Manage); read by the service only, never sent to the browser.
    /// </summary>
    public class UserSignatureFileResult
    {
        /// <summary>Gets or sets the stored file name under Users/Signatures, or null when the account has no signature.</summary>
        public string? SignatureFileName { get; set; }
    }

    /// <summary>
    /// The outcome of a set or clear of a signature (ActionIds 2 and 3 of dbo.usp_UserSignature_Manage).
    /// </summary>
    public class UserSignatureOutcomeResult
    {
        /// <summary>Gets or sets the result: 1 done, 0 the account is not found in the scope (or is a Member).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the file the service removes after the change (the replaced or cleared signature), or null.</summary>
        public string? PreviousFileName { get; set; }
    }
}
