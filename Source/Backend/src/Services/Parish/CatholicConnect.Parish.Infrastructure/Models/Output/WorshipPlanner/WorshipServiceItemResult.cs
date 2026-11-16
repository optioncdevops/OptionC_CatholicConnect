namespace CatholicConnect.Parish.Infrastructure.Models.Output.WorshipPlanner
{
    /// <summary>
    /// The columns of a schedule item the list and the form share.
    /// </summary>
    public class WorshipServiceItemBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the duration (free text).</summary>
        public string Duration { get; set; } = string.Empty;

        /// <summary>Gets or sets the order number (smallint, 1 to 999).</summary>
        public int OrderNo { get; set; }

        /// <summary>Gets or sets the team.</summary>
        public int TeamId { get; set; }

        /// <summary>Gets or sets who leads the item.</summary>
        public string LedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the status (1 Active, 2 In Progress, 3 Completed, 4 Cancelled).</summary>
        public byte StatusId { get; set; }
    }

    /// <summary>
    /// One row of the schedule items of a service (Parish.usp_WorshipServiceItem_Manage ActionId 5): the shared columns, the team name and the song titles.
    /// </summary>
    public class WorshipServiceItemListResult: WorshipServiceItemBaseResult
    {
        /// <summary>Gets or sets the team name.</summary>
        public string TeamName { get; set; } = string.Empty;

        /// <summary>Gets or sets the titles of the live songs, separated by ", ", or null.</summary>
        public string? Songs { get; set; }
    }

    /// <summary>
    /// One schedule item for the form (Parish.usp_WorshipServiceItem_Manage ActionId 4): the shared columns, the service and the song ids.
    /// </summary>
    public class WorshipServiceItemResult: WorshipServiceItemBaseResult
    {
        /// <summary>Gets or sets the worship service of the item.</summary>
        public int ServiceId { get; set; }

        /// <summary>Gets or sets the songs of the item.</summary>
        public List<int> SongIds { get; set; } = [];
    }

    /// <summary>
    /// The lists of the schedule item form (Parish.usp_WorshipServiceItem_Manage ActionId 6): the live teams of the service and the live songs of the parish.
    /// </summary>
    public class WorshipServiceItemOptionsResult
    {
        /// <summary>Gets or sets the live teams of the service (Id, Name).</summary>
        public List<LookupResult> Teams { get; set; } = [];

        /// <summary>Gets or sets the live songs of the parish (Id, Name = the title).</summary>
        public List<LookupResult> Songs { get; set; } = [];
    }
}
