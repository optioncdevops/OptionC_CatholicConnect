namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The portals whose rights the User Rights screen edits, the value of PortalId (the legacy IsFrom values, with the Acutis portal added). The values are
    /// passed to ParishAcutis.usp_UserRight_Manage and never change. The Parish portal is not here: its rights table does not exist yet (MAPPING row 5.2).
    /// </summary>
    public enum UserRightPortal
    {
        /// <summary>The Acutis portal: ParishAcutis.ModuleRight, rights per role.</summary>
        Acutis = 1,

        /// <summary>The Diocese portal: Diocese.ModuleRight, rights per diocese and role.</summary>
        Diocese = 2
    }
}
