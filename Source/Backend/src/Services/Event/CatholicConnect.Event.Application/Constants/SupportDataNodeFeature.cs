namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// The menu feature (right) each support data node belongs to. The access filter reads the node of a request and checks the right of the role on the
    /// feature of that node, so a role may read or change Locations without having any right on Categories.
    /// </summary>
    public static class SupportDataNodeFeature
    {
        /// <summary>The feature of each node (SupportDataNode value to EventFeature).</summary>
        public static readonly IReadOnlyDictionary<int, EventFeature> Map = new Dictionary<int, EventFeature>
        {
            [(int)SupportDataNode.Location] = EventFeature.Locations,
            [(int)SupportDataNode.Category] = EventFeature.Categories,
            [(int)SupportDataNode.EventType] = EventFeature.EventTypes,
            [(int)SupportDataNode.Status] = EventFeature.Statuses,
            [(int)SupportDataNode.OfferType] = EventFeature.OfferTypes,
            [(int)SupportDataNode.PaymentType] = EventFeature.PaymentTypes,
            [(int)SupportDataNode.TaskCategory] = EventFeature.TaskCategories,
            [(int)SupportDataNode.TicketType] = EventFeature.TicketTypes,
            [(int)SupportDataNode.BudgetCategory] = EventFeature.BudgetCategories,
            [(int)SupportDataNode.SponsorshipType] = EventFeature.SponsorshipTypes,
            [(int)SupportDataNode.ContactCategory] = EventFeature.ContactCategories
        };
    }
}
