namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.LegacySync
{
    /// <summary>
    /// A failed attempt of a claimed dbo.LegacySyncQueue row (dbo.usp_LegacySyncQueue_Fail, script 157, owner decision O18): when to try again, and whether
    /// to give up.
    /// </summary>
    public class LegacySyncQueueFailureDTO
    {
        /// <summary>Gets or sets the queue row identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the version the row had when it was claimed.</summary>
        public int Version { get; set; }

        /// <summary>Gets or sets the short reason stored as LastError (no personal data).</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the minutes until the next attempt.</summary>
        public int DelayMinutes { get; set; }

        /// <summary>Gets or sets a value indicating whether the row is given up (Status 1, kept for the administrator).</summary>
        public bool GiveUp { get; set; }
    }
}
