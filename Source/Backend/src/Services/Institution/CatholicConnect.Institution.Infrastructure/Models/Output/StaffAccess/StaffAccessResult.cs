namespace CatholicConnect.Institution.Infrastructure.Models.Output.StaffAccess
{
    /// <summary>
    /// The access of one grantable feature of a staff person (Institution.usp_StaffAccess_Manage action 1, result 2).
    /// </summary>
    public class StaffAccessFeatureResult
    {
        /// <summary>Gets or sets the feature (Institution.ModuleFeature.Id).</summary>
        public int FeatureId { get; set; }

        /// <summary>Gets or sets the menu title of the feature.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the place in the menu.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets the access: 0 None, 1 View, 2 Manage.</summary>
        public int AccessLevel { get; set; }
    }

    /// <summary>
    /// The Access tab of a staff person (Institution.usp_StaffAccess_Manage action 1): the outcome, the role of the person's login and the features.
    /// </summary>
    public class StaffAccessResult
    {
        /// <summary>Gets or sets the outcome of the procedure (StaffAccessOutcome).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the portal role of the person's login (1 Admin: has every access, 2 Staff).</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the grantable features with the person's access.</summary>
        public List<StaffAccessFeatureResult> Features { get; set; } = [];
    }
}
