namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the Payment Settings tab of Edit Organization (dbo.usp_OrganizationPayment_Manage of optionccom_ed, script Optionccom_ed/071, and MattMoney's partner
    /// API). The validator uses them; the frontend validator mirrors them.
    /// </summary>
    public static class OrganizationPaymentLimits
    {
        /// <summary>The longest Organization Key (@OrgKey nvarchar(200); MattMoney's are 43 characters).</summary>
        public const int OrgKeyMaxLength = 200;

        /// <summary>The longest Application Key MattMoney accepts (its partner API: AppKey max 64).</summary>
        public const int AppKeyMaxLength = 64;

        /// <summary>The size of the @AppKey parameter (nvarchar(200)).</summary>
        public const int AppKeyParameterLength = 200;

        /// <summary>The size of the @EncryptionKey parameter (nvarchar(128)).</summary>
        public const int EncryptionKeyParameterLength = 128;
    }
}
