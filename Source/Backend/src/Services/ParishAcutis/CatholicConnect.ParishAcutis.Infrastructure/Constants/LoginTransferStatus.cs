namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The StatusCode column of the answer of dbo.usp_LoginTransfer_Manage ActionId 1 and 2 (script 076). The values never change.
    /// </summary>
    public enum LoginTransferStatus
    {
        /// <summary>The transfer was created.</summary>
        Created = 0,

        /// <summary>There is no such diocese or parish (unknown, deleted, or a mission parish).</summary>
        NotFound = 1,

        /// <summary>The diocese is closed.</summary>
        Closed = 2,

        /// <summary>The diocese or parish has no administrator account.</summary>
        NoAdministrator = 3,

        /// <summary>The administrator account cannot sign in (deleted, disabled, locked, without portal access, or not of this diocese or parish).</summary>
        AdministratorBlocked = 4
    }
}
