namespace CatholicConnect.Parish.Infrastructure.Models.Input.WorshipPlanner
{
    /// <summary>
    /// The columns every schedule item save sends (add and update): the title, the duration, the order number, the team, led by, the status and the songs.
    /// </summary>
    public class WorshipServiceItemBaseDTO
    {
        /// <summary>Gets or sets the title (required, at most 100 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the duration as free text (required, at most 50 characters).</summary>
        public string Duration { get; set; } = string.Empty;

        /// <summary>Gets or sets the order number (1 to 999, unique among the live items of the service).</summary>
        public int OrderNo { get; set; }

        /// <summary>Gets or sets the team (a live team of the item's service).</summary>
        public int TeamId { get; set; }

        /// <summary>Gets or sets who leads the item (required, at most 100 characters).</summary>
        public string LedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the status (1 Active, 2 In Progress, 3 Completed, 4 Cancelled).</summary>
        public byte StatusId { get; set; }

        /// <summary>Gets or sets the songs (live songs of the parish, at most 20, each once; replaced as a set on every save).</summary>
        public List<int> SongIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add a schedule item to a worship service of the signed-in user's parish. Bound from the JSON body of
    /// WorshipServiceItemController.SaveWorshipServiceItem.
    /// </summary>
    public class WorshipServiceItemDTO: WorshipServiceItemBaseDTO
    {
        /// <summary>Gets or sets the worship service the item is added to.</summary>
        public int ServiceId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a schedule item (the service is the item's). Bound from the JSON body of WorshipServiceItemController.UpdateWorshipServiceItem.
    /// </summary>
    public class WorshipServiceItemUpdateDTO: WorshipServiceItemBaseDTO
    {
        /// <summary>Gets or sets the identifier of the item to update.</summary>
        public int Id { get; set; }
    }
}
