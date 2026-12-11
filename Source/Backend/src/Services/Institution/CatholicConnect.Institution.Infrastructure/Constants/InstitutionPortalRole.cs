namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// The role of an account in one institution (Institution.InstitutionUser.PortalRole, decision IN9). The values are stored; never renumber them. 0 (no member) is the role of the
    /// choice token issued before Choose Your Institution.
    /// </summary>
    public enum InstitutionPortalRole
    {
        /// <summary>No institution chosen yet (the choice token).</summary>
        None = 0,

        /// <summary>Institution Admin: manages and views everything in the institution.</summary>
        Admin = 1,

        /// <summary>Staff: My Profile and Change Password, plus the modules the Admin gives (IN9).</summary>
        Staff = 2
    }
}
