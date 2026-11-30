namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The outcome codes of ParishAcutis.usp_Organization_Manage ActionId 1 (create) and 2 (update), the values of Donor.usp_Organization_Manage (scripts 009 and 063).
    /// </summary>
    public enum OrganizationSaveOutcome
    {
        /// <summary>The organisation was saved.</summary>
        Saved = 1,

        /// <summary>No organisation has the id (update).</summary>
        NotFound = 2,

        /// <summary>Another organisation already has the e-mail (create).</summary>
        EmailInUse = 3,

        /// <summary>The state or the country is not in the lists of optionccom_ed.</summary>
        LookupInvalid = 12
    }
}
