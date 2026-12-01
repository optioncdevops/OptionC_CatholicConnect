namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.CfrSyncQueue
{
    /// <summary>
    /// One user the CFR user worker has to push (ParishAcutis.usp_CfrSyncUser_Manage ActionId 1): new in an enabled diocese or parish, with a changed e-mail, or due for a retry.
    /// </summary>
    public class CfrSyncUserItemResult
    {
        /// <summary>
        /// Gets or sets the type of the user entry: DioceseUser or ParishUser.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the account id (dbo.UserDetails.Id).
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// Gets or sets the failed pushes so far with the current e-mail (0 for a new user or after an e-mail change).
        /// </summary>
        public int Attempts { get; set; }
    }
}
