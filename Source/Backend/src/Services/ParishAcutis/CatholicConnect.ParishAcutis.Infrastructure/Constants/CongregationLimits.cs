namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Acutis congregation master, province and request review forms (Doc/Migration/ReligiousCongregation/README.md section 5.2). The lengths equal
    /// the columns of dbo.Congregation, dbo.CongregationProvince and dbo.CongregationRequest (script 142); the validators are authoritative and the frontend
    /// schemas mirror these values. The phone rules and the image signatures are shared with UserLimits.
    /// </summary>
    public static class CongregationLimits
    {
        /// <summary>The longest congregation name (dbo.Congregation.Name nvarchar(250)).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The longest abbreviation, the postnominal letters such as SJ (dbo.Congregation.Abbreviation nvarchar(20)).</summary>
        public const int AbbreviationMaxLength = 20;

        /// <summary>The longest founder (dbo.Congregation.Founder nvarchar(150)).</summary>
        public const int FounderMaxLength = 150;

        /// <summary>The longest place of foundation (dbo.Congregation.FoundedPlace nvarchar(150)).</summary>
        public const int FoundedPlaceMaxLength = 150;

        /// <summary>The earliest founding year (CHECK CK_Congregation_FoundedYear).</summary>
        public const int FoundedYearMin = 1000;

        /// <summary>The longest charism text (dbo.Congregation.Charism nvarchar(1000)).</summary>
        public const int CharismMaxLength = 1000;

        /// <summary>The longest feast day text (dbo.Congregation.FeastDay nvarchar(100)).</summary>
        public const int FeastDayMaxLength = 100;

        /// <summary>The longest address line (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest website address (nvarchar(255)).</summary>
        public const int WebsiteMaxLength = 255;

        /// <summary>The largest logo in bytes (1 MB, as the diocese logo).</summary>
        public const int LogoMaxBytes = 1_048_576;

        /// <summary>The longest stored logo file name (dbo.Congregation.LogoFileName nvarchar(255)).</summary>
        public const int LogoFileNameMaxLength = 255;

        /// <summary>The longest province name (dbo.CongregationProvince.Name nvarchar(150)).</summary>
        public const int ProvinceNameMaxLength = 150;

        /// <summary>The longest provincial superior name (nvarchar(150)).</summary>
        public const int ProvincialSuperiorMaxLength = 150;

        /// <summary>The longest zip or postal code (dbo.CongregationProvince.ZipCode nvarchar(10)).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The longest e-mail address (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest phone number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The longest review note of a rejected request (dbo.CongregationRequest.ReviewNote nvarchar(500)).</summary>
        public const int ReviewNoteMaxLength = 500;
    }

    /// <summary>
    /// The kind of a congregation (dbo.Congregation.CongregationType, the values of Diocese.Institute.ManageBy). The values are stored and never change.
    /// </summary>
    public enum CongregationType
    {
        /// <summary>A congregation of men (priests and brothers): the Religious Men Congregations menu.</summary>
        Men = 1,

        /// <summary>A congregation of women (sisters): the Religious Women Congregations menu.</summary>
        Women = 2
    }

    /// <summary>
    /// The canonical right of a congregation (dbo.Congregation.CanonicalRight). The values are stored and never change.
    /// </summary>
    public enum CongregationCanonicalRight
    {
        /// <summary>Of pontifical right.</summary>
        Pontifical = 1,

        /// <summary>Of diocesan right: founded in one diocese and under that bishop's care (the home diocese is required).</summary>
        Diocesan = 2
    }

    /// <summary>
    /// The form of a congregation (dbo.Congregation.InstituteForm). The values are stored and never change.
    /// </summary>
    public enum CongregationInstituteForm
    {
        /// <summary>A religious institute (public vows).</summary>
        ReligiousInstitute = 1,

        /// <summary>A society of apostolic life (no public vows).</summary>
        SocietyOfApostolicLife = 2
    }

    /// <summary>
    /// The state of a diocese's request for a new congregation (dbo.CongregationRequest.Status). The values are stored and never change.
    /// </summary>
    public enum CongregationRequestStatus
    {
        /// <summary>Waiting for the Acutis review.</summary>
        Pending = 1,

        /// <summary>Approved as a new congregation or linked to an existing one.</summary>
        Approved = 2,

        /// <summary>Rejected with a note.</summary>
        Rejected = 3,

        /// <summary>Withdrawn by the diocese.</summary>
        Withdrawn = 4
    }
}
