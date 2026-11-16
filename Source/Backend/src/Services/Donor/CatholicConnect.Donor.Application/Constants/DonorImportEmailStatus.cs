namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The status of an e-mail of the Import Donors wizard in the organisation of the token (column Status of Donor.usp_DonorImport_Manage
    /// ActionId 1, script 011). The values are written by the procedure and never change; the name is what the preview shows.
    /// </summary>
    public enum DonorImportEmailStatus
    {
        /// <summary>No account has the e-mail: a new account is created (without a password).</summary>
        New = 1,

        /// <summary>The account is already an active member of the organisation: the row is skipped and counted.</summary>
        Member = 2,

        /// <summary>The account exists and is not a member: it joins the organisation.</summary>
        Existing = 3,

        /// <summary>The account is a member deleted in this organisation: it is restored (legacy).</summary>
        Deleted = 4,

        /// <summary>The account is deleted in its home organisation, another one: it cannot be used (row error, as Add Donor).</summary>
        Unavailable = 5
    }
}
