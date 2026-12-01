namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The roles of the Donor app, as the legacy EcoSystem hard-coded them (dbo.UserDetails.DMSRoleId and Donor.Ref_DonorDetails.DMSRoleId;
    /// there is no lookup table). The values are stored in the database and never change.
    /// </summary>
    public enum DonorRole
    {
        /// <summary>
        /// The retired platform super administrator (script 070, 2026-11-30): still stored on legacy rows, but a role-1 membership grants
        /// nothing, no endpoint allows it and the role switch refuses it. Kept so the stored value keeps its name.
        /// </summary>
        SuperAdmin = 1,

        /// <summary>The administrator of one or more organisations: works in one chosen organisation.</summary>
        Admin = 2,

        /// <summary>A donor: works in the home organisation.</summary>
        Donor = 3
    }
}
