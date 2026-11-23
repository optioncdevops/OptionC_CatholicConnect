namespace CatholicConnect.Donor.Infrastructure.Models.Output.EventTree
{
    /// <summary>
    /// The event columns of a tree screen: the event and its name.
    /// </summary>
    public class EventTreeBaseResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One event of a tree picker (Donor.usp_EventTree_Manage ActionIds 1 and 3).
    /// </summary>
    public class EventTreeEventResult: EventTreeBaseResult
    {
        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }
    }

    /// <summary>
    /// One node of a tree (ActionIds 2 and 4, result set 2): the user, his parent in the referral record, his depth and his donated amount.
    /// </summary>
    public class EventTreeNodeResult
    {
        /// <summary>Gets or sets the user of the node.</summary>
        public int NodeId { get; set; }

        /// <summary>Gets or sets the user who referred him (0 for a root).</summary>
        public int ParentId { get; set; }

        /// <summary>Gets or sets the name ("First Last").</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the depth (0 for a root, at most 5).</summary>
        public int Depth { get; set; }

        /// <summary>Gets or sets the user's counted donations to the event (0 when none).</summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// A tree of an event (ActionIds 2 and 4): the event, its total and the nodes, a parent before its children (the browser nests them by
    /// ParentId; no JSON is built by hand).
    /// </summary>
    public class EventTreeResult: EventTreeBaseResult
    {
        /// <summary>Gets or sets Raised Amount: the counted donations of the event.</summary>
        public decimal RaisedAmount { get; set; }

        /// <summary>Gets or sets the nodes, by depth then name.</summary>
        public List<EventTreeNodeResult> Nodes { get; set; } = [];
    }
}
