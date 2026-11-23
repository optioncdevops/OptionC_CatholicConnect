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

        /// <summary>The longest mobile number of a religious person (dbo.ReligiousPerson.Mobile, RC7).</summary>
        public const int MobileMaxLength = 20;

        /// <summary>The longest zip code of a religious person (dbo.ReligiousPerson.ZipCode, RC7).</summary>
        public const int PersonZipMaxLength = 20;

        /// <summary>The longest institution of a formation row (dbo.ReligiousPersonFormation.Institution, RC7).</summary>
        public const int InstitutionMaxLength = 200;

        /// <summary>The longest head of institution of a formation row (dbo.ReligiousPersonFormation.HeadOfInstitution, RC7).</summary>
        public const int HeadOfInstitutionMaxLength = 50;

        /// <summary>The longest place of a formation row (dbo.ReligiousPersonFormation.Place, RC7).</summary>
        public const int PlaceMaxLength = 150;

        /// <summary>The longest note of a transfer (dbo.CongregationMemberTransfer.Notes, RC7).</summary>
        public const int TransferNotesMaxLength = 1000;

        /// <summary>The most parishes a portal picker returns (the work and parish forms, RC7).</summary>
        public const int ParishOptionsMaxRows = 20;
    }

    /// <summary>
    /// The outcomes of the member insert and update of dbo.usp_CongregationPortalMember_Manage (scripts 394 and 402, ActionIds 1 and 2; a positive insert result is the new member).
    /// </summary>
    public enum PortalMemberOutcome
    {
        /// <summary>The e-mail is missing or used by another live religious person (-9).</summary>
        EmailInvalid = -9,

        /// <summary>The presence's diocese has no country, or no designation for religious exists (-8).</summary>
        DioceseIncomplete = -8,

        /// <summary>The dates of the membership are not in order (-7, the Diocese rule).</summary>
        DatesInvalid = -7,

        /// <summary>The kind does not match the congregation's type (-6).</summary>
        KindInvalid = -6,

        /// <summary>No member or presence in the token's scope has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The update was done (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The outcomes of the transfer of dbo.usp_CongregationPortalMember_Manage (ActionId 6, RC18).
    /// </summary>
    public enum PortalTransferOutcome
    {
        /// <summary>The target is the member's own presence (-8).</summary>
        SamePresence = -8,

        /// <summary>No transfer date (-7).</summary>
        DateRequired = -7,

        /// <summary>The member is a pastor (a diocesan clergy account) and does not move (-6).</summary>
        PastorNotMovable = -6,

        /// <summary>The target is not a present presence in the token's scope (-5).</summary>
        TargetInvalid = -5,

        /// <summary>No member in the token's scope has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The member moved (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The outcomes of the formation row writes of dbo.usp_CongregationPortalFormation_Manage (ActionIds 4 and 5; a positive save result is the row).
    /// </summary>
    public enum PortalFormationOutcome
    {
        /// <summary>DateTo is before DateFrom, or a date is missing (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The stage is not an active stage of the congregation's type (-6).</summary>
        StageInvalid = -6,

        /// <summary>The member is a pastor: the formation is kept by the diocese (-5).</summary>
        PastorReadOnly = -5,

        /// <summary>No member or row in the token's scope has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The row was deleted (1).</summary>
        Done = 1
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
