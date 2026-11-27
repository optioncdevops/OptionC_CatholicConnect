namespace CatholicConnect.EDCommon.Infrastructure.Models.Output.CfrLaunch
{
    /// <summary>
    /// A redeemed hand-over row of dbo.usp_CfrLaunchTransfer_Manage ActionId 2: what CFR proved at the launch.
    /// </summary>
    public class CfrLaunchTransferRowResult
    {
        /// <summary>
        /// Gets or sets the e-mail address CFR proved.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the person in CFR.
        /// </summary>
        public Guid CfrUserId { get; set; }

        /// <summary>
        /// Gets or sets the CFR user token the App Switcher widget needs.
        /// </summary>
        public string CfrLaunchToken { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the product in CFR.
        /// </summary>
        public Guid CfrProductId { get; set; }
    }
}
