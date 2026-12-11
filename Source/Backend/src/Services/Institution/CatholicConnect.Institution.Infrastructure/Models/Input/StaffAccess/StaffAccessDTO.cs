namespace CatholicConnect.Institution.Infrastructure.Models.Input.StaffAccess
{
    /// <summary>
    /// The query of StaffAccessController.GetStaffAccess: the staff row whose access is shown.
    /// </summary>
    public class StaffAccessQueryDTO
    {
        /// <summary>Gets or sets the staff row (dbo.InstitutionStaff.Id of the token's institution).</summary>
        public int StaffId { get; set; }
    }

    /// <summary>
    /// The body of StaffAccessController.SaveStaffAccess: the staff row and the access of each grantable feature (IN9). Checked by StaffAccessDTOValidator.
    /// </summary>
    public class StaffAccessDTO: StaffAccessQueryDTO
    {
        /// <summary>Gets or sets the access per feature; a feature that is not listed keeps its access.</summary>
        public List<StaffAccessItemDTO> Features { get; set; } = [];
    }

    /// <summary>
    /// The access of one feature as the Access tab sends it (serialised as the @Access JSON of Institution.usp_StaffAccess_Manage action 2: keys FeatureId, AccessLevel).
    /// </summary>
    public class StaffAccessItemDTO
    {
        /// <summary>Gets or sets the feature (Institution.ModuleFeature.Id, a grantable one).</summary>
        public int FeatureId { get; set; }

        /// <summary>Gets or sets the access: 0 None, 1 View, 2 Manage (StaffAccessLevel).</summary>
        public int AccessLevel { get; set; }
    }
}
