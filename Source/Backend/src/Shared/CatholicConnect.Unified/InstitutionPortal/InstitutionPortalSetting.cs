namespace CatholicConnect.Unified.InstitutionPortal
{
    /// <summary>
    /// Typed binding of the "InstitutionPortal" configuration section: where the links of the Institution portal mails point (Institutions phase IN2). Bound by every host that
    /// sends such a mail: the Diocese, Parish and Congregation APIs (the invitation of an institution's first Admin, sent by the shared DPCommon InstitutionInvitationService) and
    /// the Institution API (forgot password). None of these values is a secret; they differ per environment.
    /// </summary>
    public class InstitutionPortalSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "InstitutionPortal";

        /// <summary>
        /// Gets or sets the address of the Set Password page of the institution app, without the token (for example https://institution.example.org/set-password): the service
        /// appends "token={token}". Used by the invitation of a new account and by forgot password. Trimmed; empty means no link can be built (the service logs it and sends no mail).
        /// </summary>
        public string SetPasswordUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Gets or sets the address of the Sign In page of the institution app (for example https://institution.example.org/login), put in the mail that tells an existing account
        /// it was given access to an institution. Trimmed; empty means that mail is not sent (logged).
        /// </summary>
        public string SignInUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>The lifetime of the Choose Your Institution token when the setting is missing: 10 minutes.</summary>
        public const int DefaultChoiceTokenMinutes = 10;

        /// <summary>
        /// Gets or sets the minutes the Choose Your Institution token (InstitutionId 0, no role) stays valid; read by the Institution API only (security review, IN2). It is
        /// short on purpose: the token only lists the institutions of the account and opens one of them. A value of 0 or less falls back to DefaultChoiceTokenMinutes.
        /// </summary>
        public int ChoiceTokenMinutes { get; set => field = value > 0 ? value : DefaultChoiceTokenMinutes; } = DefaultChoiceTokenMinutes;
    }
}
