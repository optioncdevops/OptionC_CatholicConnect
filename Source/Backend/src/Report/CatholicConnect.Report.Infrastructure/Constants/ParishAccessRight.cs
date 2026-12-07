namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The rights Parish.usp_ModuleRight_GetAccess answers for a role on a Parish menu feature; the same values as the Parish service. Any value above None
    /// lets a report be read; changing a parish certificate template's layout needs ReadWrite.
    /// </summary>
    public static class ParishAccessRight
    {
        /// <summary>No right on the feature.</summary>
        public const int None = 0;

        /// <summary>Read and write: the role may change the feature's data (save a certificate template layout).</summary>
        public const int ReadWrite = 1;

        /// <summary>Read only.</summary>
        public const int ReadOnly = 2;
    }
}
