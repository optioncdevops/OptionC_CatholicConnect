namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CfrSyncQueue
{
    /// <summary>
    /// Which users the CFR user worker asks for (ParishAcutis.usp_CfrSyncUser_Manage ActionId 1).
    /// </summary>
    public class CfrSyncUserQueryDTO
    {
        /// <summary>
        /// Gets or sets the kind of page: Diocese lists the diocese users, Parish the parish users.
        /// </summary>
        public CfrSyncKind Kind { get; set; }

        /// <summary>
        /// Gets or sets the most users to list.
        /// </summary>
        public int BatchSize { get; set; }

        /// <summary>
        /// Gets or sets the failed pushes after which a user is not listed again until its e-mail changes.
        /// </summary>
        public int MaxAttempts { get; set; }
    }

    /// <summary>
    /// The result of the push of one user (ParishAcutis.usp_CfrSyncUser_Manage ActionId 2).
    /// </summary>
    public class CfrSyncUserResultDTO
    {
        /// <summary>
        /// Gets or sets the type of the user entry: DioceseUser or ParishUser.
        /// </summary>
        public CfrSyncEntityType EntityType { get; set; }

        /// <summary>
        /// Gets or sets the account id (dbo.UserDetails.Id).
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether CFR accepted every row of the user.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the failed pushes before this one, as the list gave them.
        /// </summary>
        public int Attempts { get; set; }

        /// <summary>
        /// Gets or sets the minutes until a failed user is tried again.
        /// </summary>
        public int DelayMinutes { get; set; }
    }
}
