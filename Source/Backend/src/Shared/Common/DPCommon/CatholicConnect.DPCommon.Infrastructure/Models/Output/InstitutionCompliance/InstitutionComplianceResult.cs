namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.InstitutionCompliance
{
    /// <summary>
    /// The counts of current persons by safe-environment status (dbo.fn_InstitutionSafeEnvironmentStatus, script 741): the base of a report row and of the totals.
    /// </summary>
    public class InstitutionComplianceCountsResult
    {
        /// <summary>Gets or sets the number of current persons.</summary>
        public int CurrentStaff { get; set; }

        /// <summary>Gets or sets the number of compliant persons.</summary>
        public int Compliant { get; set; }

        /// <summary>Gets or sets the number of persons whose renewal is due within 90 days.</summary>
        public int DueSoon { get; set; }

        /// <summary>Gets or sets the number of persons whose renewal date has passed.</summary>
        public int Expired { get; set; }

        /// <summary>Gets or sets the number of persons not cleared (no record, a check not cleared, or no training).</summary>
        public int NotCleared { get; set; }
    }

    /// <summary>
    /// One row of the Safe Environment Compliance report (dbo.usp_InstitutionCompliance_Get action 1). Counts only: no person's name or date.
    /// </summary>
    public class InstitutionComplianceRowResult: InstitutionComplianceCountsResult
    {
        /// <summary>Gets or sets the institution identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner's code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the name of the type.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner kind (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic).</summary>
        public byte SponsorKind { get; set; }

        /// <summary>Gets or sets the name of the owner.</summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the compliant share as a whole percentage (100 when there is no current staff).</summary>
        public int CompliantPercent { get; set; }
    }

    /// <summary>
    /// The totals of the Safe Environment Compliance report over the caller's whole scope (dbo.usp_InstitutionCompliance_Get action 2).
    /// </summary>
    public class InstitutionComplianceSummaryResult: InstitutionComplianceCountsResult
    {
        /// <summary>Gets or sets the number of active institutions in the scope.</summary>
        public int Institutions { get; set; }

        /// <summary>Gets or sets the number of institutions with at least one person expired or not cleared.</summary>
        public int InstitutionsNeedingAttention { get; set; }
    }
}
