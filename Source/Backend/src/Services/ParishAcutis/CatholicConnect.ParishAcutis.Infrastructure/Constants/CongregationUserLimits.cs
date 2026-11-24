namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the portal accounts of a congregation (the Users tab of the congregation form, Religious Congregations RC6), equal to the columns of dbo.UserDetails.
    /// </summary>
    public static class CongregationUserLimits
    {
        /// <summary>The longest first or last name (dbo.UserDetails.FirstName / LastName nvarchar(100)).</summary>
        public const int NameMaxLength = 100;
    }

    /// <summary>
    /// The role of a Congregation portal account (dbo.CongregationUser.PortalRole). The values are stored; never renumber them.
    /// </summary>
    public enum CongregationPortalRole
    {
        /// <summary>Provincial: every presence of the congregation, or of their province.</summary>
        Provincial = 1,

        /// <summary>Local Superior: their own house.</summary>
        LocalSuperior = 2
    }

    /// <summary>
    /// The outcome codes of the writes of dbo.usp_CongregationUser_Manage (script 353): a positive value is the new account id (insert) or 1 (done).
    /// </summary>
    public enum CongregationUserOutcome
    {
        /// <summary>The house is not of the congregation (not used by this service, which never sets a house).</summary>
        HouseInvalid = -4,

        /// <summary>The province is required (the congregation has active provinces) or not of the congregation.</summary>
        ProvinceInvalid = -3,

        /// <summary>Another account uses the e-mail.</summary>
        EmailExists = -2,

        /// <summary>The congregation does not exist or is deleted.</summary>
        CongregationNotFound = -1,

        /// <summary>No such account of the congregation.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
