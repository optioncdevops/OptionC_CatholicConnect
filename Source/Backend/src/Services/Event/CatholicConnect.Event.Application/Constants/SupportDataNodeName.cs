namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// The name each support data node is called in a validation message ("Location is required."), the same words as the field label on the Event app form of that list.
    /// </summary>
    public static class SupportDataNodeName
    {
        /// <summary>The word used when the node is not one of the nine lists (the node rule answers its own message).</summary>
        public const string Default = "Name";

        /// <summary>The name of each node (SupportDataNode value to the field label).</summary>
        public static readonly IReadOnlyDictionary<int, string> Map = new Dictionary<int, string>
        {
            [(int)SupportDataNode.Location] = "Location",
            [(int)SupportDataNode.Category] = "Category",
            [(int)SupportDataNode.EventType] = "Event Type",
            [(int)SupportDataNode.Status] = "Status",
            [(int)SupportDataNode.OfferType] = "Gift Type",
            [(int)SupportDataNode.PaymentType] = "Payment Type",
            [(int)SupportDataNode.TaskCategory] = "Task Category",
            [(int)SupportDataNode.TicketType] = "Ticket Type",
            [(int)SupportDataNode.BudgetCategory] = "Budget Category",
            [(int)SupportDataNode.SponsorshipType] = "Sponsorship Type",
            [(int)SupportDataNode.ContactCategory] = "Contact Category"
        };
    }
}
