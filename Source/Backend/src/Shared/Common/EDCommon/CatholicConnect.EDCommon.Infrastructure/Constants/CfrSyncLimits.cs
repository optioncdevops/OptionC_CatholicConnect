namespace CatholicConnect.EDCommon.Infrastructure.Constants
{
    /// <summary>
    /// Column sizes of dbo.CfrSyncAudit (script Optionccom_ed/040) and the limits of the CFR sync requests.
    /// </summary>
    public static class CfrSyncLimits
    {
        /// <summary>The CFR product id of Event (dbo.CfrSyncAudit.ProductId; the EDApp.Event value, which the Application project owns).</summary>
        public const int EventProductId = 1;

        /// <summary>The CFR product id of Donor (dbo.CfrSyncAudit.ProductId; the EDApp.Donor value).</summary>
        public const int DonorProductId = 2;

        /// <summary>Size of dbo.CfrSyncAudit.EntityType.</summary>
        public const int EntityTypeMaxLength = 20;

        /// <summary>Size of dbo.CfrSyncAudit.Identifier.</summary>
        public const int IdentifierMaxLength = 50;

        /// <summary>Size of dbo.CfrSyncAudit.DisplayName.</summary>
        public const int DisplayNameMaxLength = 255;

        /// <summary>Size of dbo.CfrSyncAudit.Outcome.</summary>
        public const int OutcomeMaxLength = 20;

        /// <summary>Size of dbo.CfrSyncAudit.ErrorMessage.</summary>
        public const int ErrorMessageMaxLength = 1000;

        /// <summary>The most users one Sync Users request may name and the most users one run pushes (each user is one or two calls to CFR.Sync).</summary>
        public const int MaxUserIdsPerRun = 50;
    }
}
