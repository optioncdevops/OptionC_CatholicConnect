namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Body of the legacy CatholicConnectSync/SyncUser call (owner decision O17): a diocese account of Catholic Connect that needs its own legacy login, or
    /// whose login must be brought up to date. The legacy API updates the login named by LegacySiteLoginId; without one it creates a login with a random
    /// password (never known: the account reaches the legacy system only through Catholic Connect's signed token), and refuses (409) when a legacy user of
    /// that diocese already has the e-mail: an existing legacy person is mapped only by the administrator-reviewed 1.GoLiveScript/004 (security review
    /// 2026-11-23). No password is sent.
    /// </summary>
    public class LegacyUserSyncRequest
    {
        /// <summary>Gets or sets the legacy diocese id of the account's diocese.</summary>
        public int LegacyDioceseId { get; set; }

        /// <summary>Gets or sets the SiteLoginID of the account's current legacy login, or 0 when it has none yet.</summary>
        public int LegacySiteLoginId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail (the legacy user name; the legacy accepts at most 50 characters).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the legacy login may be re-enabled: true only when Catholic Connect disabled it itself (DisableUser); a
        /// login a legacy administrator disabled or deleted is refused instead.
        /// </summary>
        public bool ReEnable { get; set; }
    }
}
