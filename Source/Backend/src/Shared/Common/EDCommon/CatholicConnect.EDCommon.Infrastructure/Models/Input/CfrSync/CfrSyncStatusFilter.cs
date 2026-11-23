namespace CatholicConnect.EDCommon.Infrastructure.Models.Input.CfrSync
{
    /// <summary>
    /// The status tab chosen on the CFR Sync list: only the rows with that status are returned. The numbers are the values of @StatusFilter of dbo.usp_CfrSync_Manage
    /// (script 041) and never change once stored in a request; no value means every row (the All tab).
    /// </summary>
    public enum CfrSyncStatusFilter
    {
        /// <summary>The rows whose latest push CFR.Sync accepted (Synced tab).</summary>
        Success = 1,

        /// <summary>The rows whose latest push CFR.Sync refused, or that could not be sent (Failed tab).</summary>
        Failed = 2,

        /// <summary>The rows that were never sent (Yet To Sync tab).</summary>
        YetToSync = 3
    }
}
