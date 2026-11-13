namespace CatholicConnect.Unified.LoginTransfer
{
    /// <summary>
    /// Typed binding of the "LoginTransfer" configuration section: the addresses of the auto-login pages of the portals an Acutis
    /// administrator can sign in to as a diocese or parish administrator.
    /// </summary>
    public class LoginTransferSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "LoginTransfer";

        /// <summary>
        /// Gets or sets the address of the auto-login page of the Diocese portal (LoginTransfer:DioceseUrl). The frontend opens it with
        /// "?transferId={transferId}". The value differs per environment; it is trimmed.
        /// </summary>
        public string DioceseUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Gets or sets the address of the auto-login page of the Parish portal (LoginTransfer:ParishUrl). The frontend opens it with
        /// "?transferId={transferId}". The value differs per environment; it is trimmed.
        /// </summary>
        public string ParishUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    }
}
