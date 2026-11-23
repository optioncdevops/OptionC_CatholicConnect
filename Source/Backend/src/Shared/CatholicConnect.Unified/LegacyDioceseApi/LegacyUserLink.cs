namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// The legacy login of one Catholic Connect account, answered by the legacy CatholicConnectSync/SyncUser call (owner decision O17); stored as
    /// dbo.LegacyUserXref.LegacySiteLoginId / LegacyUserId.
    /// </summary>
    public class LegacyUserLink
    {
        /// <summary>
        /// Gets or sets the SiteLoginID of the legacy login: the value the legacy token's UserId and SiteLoginID claims carry (the legacy code scopes school
        /// groups, notifications and reports by the site login). 0 in an answer of SyncUserAsync means the legacy API refused the account (no login for it).
        /// </summary>
        public int LegacySiteLoginId { get; set; }

        /// <summary>Gets or sets the legacy user row (Diocese.Users.ID), or 0 when the answer did not carry it.</summary>
        public int LegacyUserId { get; set; }
    }
}
