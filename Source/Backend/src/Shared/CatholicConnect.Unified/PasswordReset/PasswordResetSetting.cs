namespace CatholicConnect.Unified.PasswordReset
{
    /// <summary>
    /// Typed binding of the "PasswordReset" configuration section: where the reset link of the forgot-password mail points.
    /// </summary>
    public class PasswordResetSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "PasswordReset";

        /// <summary>
        /// Gets or sets the address of the reset-password page of the frontend (PasswordReset:ResetUrl), without the token: the service appends
        /// "token={token}". The value differs per environment; it is trimmed, and an empty value means no link can be built (the service logs it
        /// and sends no mail).
        /// </summary>
        public string ResetUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    }
}
