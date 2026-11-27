namespace CatholicConnect.Donor.Infrastructure.Models.Output.Profile
{
    /// <summary>
    /// The outcome row of a write of the directory procedures (Donor.usp_Organization_Manage, Donor.usp_Donor_Manage, Donor.usp_Profile_Manage):
    /// the outcome code that the service maps to a status and a message (the Application enum DirectoryOutcome). The base of every save result.
    /// </summary>
    public class OutcomeResult
    {
        /// <summary>
        /// Gets or sets the outcome code written by the procedure.
        /// </summary>
        public int Outcome { get; set; }
    }

    /// <summary>
    /// The outcome of an access-rights save (Donor.usp_Organization_Manage ActionId 7, Donor.usp_Donor_Manage ActionId 8).
    /// </summary>
    public class AccessSaveResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the number of rows the save changed.
        /// </summary>
        public int RowsAffected { get; set; }
    }

    /// <summary>
    /// The stored file name of a photo or logo, read from the get action of a procedure for a download. Never sent to the client.
    /// </summary>
    public class StoredFileResult
    {
        /// <summary>
        /// Gets or sets the server-generated file name, or null when nothing is stored.
        /// </summary>
        public string? FileName { get; set; }
    }

    /// <summary>
    /// The default date range of an Admin list (Donor.usp_Event_Manage ActionId 10, Donor.usp_Donor_Manage ActionId 13; script 047): the
    /// earliest and latest value of the column the list's date filter uses, over the rows the list shows with no filter. Both are null when the
    /// list has no row.
    /// </summary>
    public class ListDateRangeResult
    {
        /// <summary>
        /// Gets or sets the earliest date, or null when the list has no row.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the latest date, or null when the list has no row.
        /// </summary>
        public DateTime? DateTo { get; set; }
    }
}
