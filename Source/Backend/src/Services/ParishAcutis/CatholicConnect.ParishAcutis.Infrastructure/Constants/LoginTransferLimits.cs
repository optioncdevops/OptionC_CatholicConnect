namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the sign-in-as transfer an Acutis administrator creates to open the Diocese or the Parish portal.
    /// </summary>
    public static class LoginTransferLimits
    {
        /// <summary>The minutes a transfer can be used after it was created (it is also single use); passed to dbo.usp_LoginTransfer_Manage.</summary>
        public const int ExpiryMinutes = 2;
    }
}
