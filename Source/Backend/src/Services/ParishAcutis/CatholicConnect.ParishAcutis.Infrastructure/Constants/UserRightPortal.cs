namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The portals whose rights the User Rights screen edits, the value of PortalId (the legacy IsFrom values, with the Acutis portal added). The values are
    /// passed to ParishAcutis.usp_UserRight_Manage and never change. The Parish portal is portal 3 since script 068 (MAPPING row 5.2): Parish.ModuleRight, rights per parish and role.
    /// </summary>
    public enum UserRightPortal
    {
        /// <summary>The Acutis portal: ParishAcutis.ModuleRight, rights per role.</summary>
        Acutis = 1,

        /// <summary>The Diocese portal: Diocese.ModuleRight, rights per diocese and role.</summary>
        Diocese = 2,

        /// <summary>The Parish portal: Parish.ModuleRight, rights per parish and role (the rows with no parish are the default of a role in every parish).</summary>
        Parish = 3
    }
}
