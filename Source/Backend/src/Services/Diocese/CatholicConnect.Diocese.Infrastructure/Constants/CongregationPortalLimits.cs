namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and fixed values of the Congregation portal (Religious Congregations RC6), shared by the validators and the repositories. The lengths equal the columns of
    /// dbo.UserDetails and dbo.CongregationUser (scripts 005 and 351).
    /// </summary>
    public static class CongregationPortalLimits
    {
        /// <summary>The longest first or last name of an account (dbo.UserDetails.FirstName / LastName).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The minutes an invite or a reset link sent by a Provincial stays valid (7 days): the Local Superior may open the mail days later.</summary>
        public const int InviteExpiryMinutes = 10080;

        /// <summary>The length of the random password an invited account starts with; nobody knows it, the invite link sets the real one.</summary>
        public const int InvitePasswordLength = 20;
    }

    /// <summary>
    /// The role of a Congregation portal account (dbo.CongregationUser.PortalRole, decision RC15). The values are stored; never renumber them.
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
        /// <summary>The house is required, not of the congregation, or outside the province of the caller.</summary>
        HouseInvalid = -4,

        /// <summary>The province is required (the congregation has provinces) or not of the congregation.</summary>
        ProvinceInvalid = -3,

        /// <summary>Another account uses the e-mail.</summary>
        EmailExists = -2,

        /// <summary>The congregation does not exist or is deleted.</summary>
        CongregationNotFound = -1,

        /// <summary>No such account in the caller's scope.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
