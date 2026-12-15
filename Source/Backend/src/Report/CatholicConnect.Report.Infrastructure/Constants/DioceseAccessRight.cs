namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The rights Diocese.usp_ModuleRight_GetAccess answers for a role on a Diocese menu feature; the same values as the Diocese service (Diocese.ModuleRight.AccessRight).
    /// Designing a diocese certificate template needs ReadWrite.
    /// </summary>
    public static class DioceseAccessRight
    {
        /// <summary>No right on the feature.</summary>
        public const int None = 0;

        /// <summary>Read and write: the role may change the feature's data (save a diocese certificate template layout).</summary>
        public const int ReadWrite = 1;

        /// <summary>Read only.</summary>
        public const int ReadOnly = 2;
    }
}
