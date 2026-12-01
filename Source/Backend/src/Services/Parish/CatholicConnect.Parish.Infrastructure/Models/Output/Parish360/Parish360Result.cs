namespace CatholicConnect.Parish.Infrastructure.Models.Output.Parish360
{
    /// <summary>
    /// The sections of the Parish 360 View that carry names and that the caller's role may read (Parish.usp_Parish360_Get, second result set). A section the
    /// role may not read is not sent (plan section 4.3: role 10 Member gets the page but not the registers); the counts are always sent.
    /// </summary>
    public class Parish360AccessResult
    {
        /// <summary>Gets or sets a value indicating whether the role may read the pastors of the parish (feature 101 Our Pastors).</summary>
        public bool CanReadClergy { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the mission parishes (feature 34 Cluster).</summary>
        public bool CanReadClusters { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the activities (feature 98).</summary>
        public bool CanReadActivities { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the baptism register (feature 9).</summary>
        public bool CanReadBaptisms { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the holy eucharist register (feature 10).</summary>
        public bool CanReadEucharists { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the confirmation register (feature 11).</summary>
        public bool CanReadConfirmations { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the matrimony register (feature 12).</summary>
        public bool CanReadMatrimonies { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the anointing of the sick register (feature 14).</summary>
        public bool CanReadAnointings { get; set; }

        /// <summary>Gets or sets a value indicating whether the role may read the bereavement and funerals register (feature 15).</summary>
        public bool CanReadFunerals { get; set; }
    }

    /// <summary>
    /// The counts of the live rows of the parish (Parish.usp_Parish360_Get, third result set, the row of Parish.fn_ParishCounts that the dashboard figures also
    /// read); sent to every caller of the page.
    /// </summary>
    public class Parish360CountResult
    {
        /// <summary>Gets or sets the number of mission parishes (the Cluster).</summary>
        public int MissionParishes { get; set; }

        /// <summary>Gets or sets the number of families.</summary>
        public int Families { get; set; }

        /// <summary>Gets or sets the number of members that are not archived.</summary>
        public int Members { get; set; }

        /// <summary>Gets or sets the number of councils.</summary>
        public int Councils { get; set; }

        /// <summary>Gets or sets the number of associations.</summary>
        public int Associations { get; set; }

        /// <summary>Gets or sets the number of communities.</summary>
        public int Communities { get; set; }

        /// <summary>Gets or sets the number of base communities.</summary>
        public int BaseCommunities { get; set; }

        /// <summary>Gets or sets the number of programs.</summary>
        public int Programs { get; set; }

        /// <summary>Gets or sets the number of institutions.</summary>
        public int Institutions { get; set; }
    }

    /// <summary>
    /// One recent entry of a sacrament register (Parish.usp_Parish360_Get, sixth result set): the register, the entry, the person's name and the date.
    /// </summary>
    public class Parish360SacramentResult
    {
        /// <summary>Gets or sets the menu feature of the register (9 baptism, 10 holy eucharist, 11 confirmation, 12 matrimony, 14 anointing, 15 funerals).</summary>
        public int FeatureId { get; set; }

        /// <summary>Gets or sets the entry identifier (the id the register's page opens).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the person's name (the groom and the bride for a marriage).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the sacrament (the date of death for a funeral).</summary>
        public DateTime SacramentDate { get; set; }
    }

    /// <summary>
    /// The answer of Parish360Controller.GetParish360: the parish header, the sections the role may read, the counts, the clergy, the clusters, the recent
    /// sacraments and the upcoming activities.
    /// </summary>
    public class Parish360Result
    {
        /// <summary>Gets or sets the parish header (the columns of the dashboard header, with the logo attached by the service).</summary>
        public DashboardParishResult Parish { get; set; } = new();

        /// <summary>Gets or sets the sections the role may read.</summary>
        public Parish360AccessResult Access { get; set; } = new();

        /// <summary>Gets or sets the counts of the parish.</summary>
        public Parish360CountResult Counts { get; set; } = new();

        /// <summary>Gets or sets the parish priest (first, IsParishPriest) and the clergy (empty without the Our Pastors right).</summary>
        public List<ParishClergyResult> Clergy { get; set; } = [];

        /// <summary>Gets or sets the mission parishes (empty without the Cluster right).</summary>
        public List<MissionParishLinkResult> Clusters { get; set; } = [];

        /// <summary>Gets or sets the latest entries of each register the caller may read.</summary>
        public List<Parish360SacramentResult> RecentSacraments { get; set; } = [];

        /// <summary>Gets or sets the next activities (empty without the Activities right).</summary>
        public List<ActivityCalendarResult> UpcomingActivities { get; set; } = [];
    }
}
