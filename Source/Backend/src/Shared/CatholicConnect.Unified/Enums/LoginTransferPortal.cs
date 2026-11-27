namespace CatholicConnect.Unified.Enums
{
    /// <summary>
    /// The portal a sign-in-as transfer (dbo.LoginTransfer) opens. The numeric values are stored in dbo.LoginTransfer.TargetPortal and are the portal
    /// numbers of the User Rights screen (1 is the Acutis portal, which is never a target), so never renumber a member.
    /// </summary>
    public enum LoginTransferPortal : byte
    {
        /// <summary>The Diocese portal (Diocese API), whose administrator is dbo.Diocese.AdminUserId.</summary>
        Diocese = 2,

        /// <summary>The Parish portal (Parish API), whose administrator is dbo.Parish.AdminUserId.</summary>
        Parish = 3
    }
}
