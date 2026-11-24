namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Column limits of dbo.LegacySyncQueue (script 157, owner decision O18).
    /// </summary>
    public static class LegacySyncQueueLimits
    {
        /// <summary>The longest LastError (nvarchar(200)).</summary>
        public const int ReasonMaxLength = 200;
    }
}
