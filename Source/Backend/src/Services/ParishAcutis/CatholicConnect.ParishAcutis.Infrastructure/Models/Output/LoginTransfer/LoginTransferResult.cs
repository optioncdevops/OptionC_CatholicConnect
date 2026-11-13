namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.LoginTransfer
{
    /// <summary>
    /// The answer of dbo.usp_LoginTransfer_Manage ActionId 1 and 2: the new transfer, or the reason none was made.
    /// </summary>
    public class LoginTransferResult
    {
        /// <summary>
        /// Gets or sets the id of the new transfer, or null when it was refused.
        /// </summary>
        public Guid? TransferId { get; set; }

        /// <summary>
        /// Gets or sets the outcome, a LoginTransferStatus value.
        /// </summary>
        public int StatusCode { get; set; }
    }

    /// <summary>
    /// The answer of DioceseController.CreateLoginTransfer and ParishController.CreateLoginTransfer: what the frontend needs to open the portal.
    /// The frontend opens PortalUrl with "?transferId=" and TransferId; the transfer is single use and expires after two minutes.
    /// </summary>
    public class LoginTransferCreatedResult
    {
        /// <summary>
        /// Gets or sets the id of the one-time transfer, as text.
        /// </summary>
        public string TransferId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the address of the auto-login page of the portal (LoginTransfer:DioceseUrl or LoginTransfer:ParishUrl).
        /// </summary>
        public string PortalUrl { get; set; } = string.Empty;
    }
}
