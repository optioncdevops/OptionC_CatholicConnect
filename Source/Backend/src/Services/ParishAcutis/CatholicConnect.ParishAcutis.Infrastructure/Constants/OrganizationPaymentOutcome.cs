namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The outcome codes of dbo.usp_OrganizationPayment_Manage ActionId 3 (save the payment settings), script Optionccom_ed/071 (the values of Donor's GivingOutcome).
    /// </summary>
    public enum OrganizationPaymentOutcome
    {
        /// <summary>The settings were saved.</summary>
        Saved = 1,

        /// <summary>No organisation has the id.</summary>
        NotFound = 2,

        /// <summary>Another organisation already holds the MattMoney organisation id.</summary>
        ProviderIdTaken = 3
    }
}
