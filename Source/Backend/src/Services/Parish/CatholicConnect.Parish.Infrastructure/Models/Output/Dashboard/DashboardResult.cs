namespace CatholicConnect.Parish.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The parish header of the dashboard (Parish.usp_Dashboard_Get, first result set): the letterhead columns of a certificate and the patron, the vicariate,
    /// the dates, the parish's phone and e-mail and the pastor's e-mail and mobile.
    /// </summary>
    public class DashboardParishResult: CertificateParishResult
    {
        /// <summary>Gets or sets the patron of the parish.</summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>Gets or sets the vicariate name, or null.</summary>
        public string? VicariateName { get; set; }

        /// <summary>Gets or sets the date the parish was started.</summary>
        public DateTime StartedOn { get; set; }

        /// <summary>Gets or sets the date the parish was established.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets the parish's mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish's e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the pastor's e-mail, or null.</summary>
        public string? PastorEmail { get; set; }

        /// <summary>Gets or sets the pastor's mobile number, or null.</summary>
        public string? PastorMobile { get; set; }
    }

    /// <summary>
    /// The sections of the dashboard the caller's role may read (Parish.usp_Dashboard_Get, second result set); a section it may not read is not sent.
    /// </summary>
    public class DashboardAccessResult
    {
        /// <summary>Gets or sets a value indicating whether the role may read the announcements (feature 21).</summary>
        public bool CanReadAnnouncements { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the connect cards (feature 18).</summary>
        public bool CanReadConnectCards { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the councils (feature 40).</summary>
        public bool CanReadCouncils { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the associations (feature 42).</summary>
        public bool CanReadAssociations { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the institutions (feature 100).</summary>
        public bool CanReadInstitutions { get; set; }
    }

    /// <summary>
    /// One figure of the dashboard (third result set): the feature it counts (34 mission parishes, 5 families, 6 members, 40 councils, 42 associations,
    /// 43 communities, 100 institutions) and the count of the live rows of the parish; only the figures the role may read are sent.
    /// </summary>
    public class DashboardTileResult
    {
        /// <summary>Gets or sets the feature the figure counts.</summary>
        public int FeatureId { get; set; }

        /// <summary>Gets or sets the count.</summary>
        public int Total { get; set; }
    }

    /// <summary>
    /// One current connect card of the dashboard (fifth result set).
    /// </summary>
    public class DashboardConnectCardResult
    {
        /// <summary>Gets or sets the card identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the card type.</summary>
        public byte TypeId { get; set; }

        /// <summary>Gets or sets the card name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day the card is shown.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day the card is shown.</summary>
        public DateTime DateTo { get; set; }

        /// <summary>Gets or sets the link of a Link Card, or null.</summary>
        public string? Link { get; set; }
    }

    /// <summary>
    /// One council (Kind 1) or association (Kind 2) of the dashboard with the count of its active members (sixth result set).
    /// </summary>
    public class DashboardMinistryResult
    {
        /// <summary>Gets or sets the kind: 1 council, 2 association.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the ministry identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the ministry name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the count of the active members.</summary>
        public int MemberCount { get; set; }
    }

    /// <summary>
    /// One institution of the dashboard (seventh result set).
    /// </summary>
    public class DashboardInstitutionResult
    {
        /// <summary>Gets or sets the institution identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the institution name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the institution was established.</summary>
        public DateTime EstablishedOn { get; set; }
    }

    /// <summary>
    /// The answer of DashboardController.GetDashboard: the parish header, what the role may read, the figures, the banners, the latest announcements, the
    /// current connect cards, the councils and associations and the institutions.
    /// </summary>
    public class DashboardResult
    {
        /// <summary>Gets or sets the parish header.</summary>
        public DashboardParishResult Parish { get; set; } = new();

        /// <summary>Gets or sets the sections the role may read.</summary>
        public DashboardAccessResult Access { get; set; } = new();

        /// <summary>Gets or sets the figures the role may read, in the order of the page.</summary>
        public List<DashboardTileResult> Tiles { get; set; } = [];

        /// <summary>Gets or sets the banners of the parish by position.</summary>
        public List<BannerImageResult> Banners { get; set; } = [];

        /// <summary>Gets or sets the latest announcements the caller may see (empty when the role may not read them).</summary>
        public List<AnnouncementListResult> Announcements { get; set; } = [];

        /// <summary>Gets or sets the current connect cards the caller may see.</summary>
        public List<DashboardConnectCardResult> ConnectCards { get; set; } = [];

        /// <summary>Gets or sets the councils and associations with their member counts.</summary>
        public List<DashboardMinistryResult> Ministries { get; set; } = [];

        /// <summary>Gets or sets the institutions.</summary>
        public List<DashboardInstitutionResult> Institutions { get; set; } = [];
    }
}
