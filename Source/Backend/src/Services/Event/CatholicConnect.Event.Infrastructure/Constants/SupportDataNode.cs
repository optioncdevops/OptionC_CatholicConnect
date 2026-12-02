namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// The eleven editable lists of the Event support data, the value of NodeId. The values are stored in Event.SupportData.NodeId and passed to
    /// Event.usp_SupportData_Manage and never change.
    /// </summary>
    public enum SupportDataNode
    {
        /// <summary>Location (menu "Locations").</summary>
        Location = 1,

        /// <summary>Category (menu "Categories").</summary>
        Category = 2,

        /// <summary>Event Type (menu "Event Types").</summary>
        EventType = 3,

        /// <summary>Status (menu "Statuses").</summary>
        Status = 4,

        /// <summary>Offer Type (menu "Offer Types").</summary>
        OfferType = 5,

        /// <summary>Payment Type (menu "Payment Types").</summary>
        PaymentType = 6,

        /// <summary>Task Category (menu "Task Categories").</summary>
        TaskCategory = 7,

        /// <summary>Ticket Type (menu "Ticket Types").</summary>
        TicketType = 8,

        /// <summary>Budget Category: the cost types of a budget line, such as Venue or Food And Drink (menu "Budget Categories", script 150).</summary>
        BudgetCategory = 9,

        /// <summary>Sponsorship Type: the types of sponsorship of a sponsor, such as Title Sponsor or Associate Sponsor (menu "Sponsorship Types", script 632).</summary>
        SponsorshipType = 10,

        /// <summary>Contact Category: the kinds of contact of the contact directory, such as Vendor or Speaker (menu "Contact Categories", script 650).</summary>
        ContactCategory = 11
    }

    /// <summary>
    /// Limits of the support data forms. The length equals the column type of Event.SupportData (script 080); the validator is authoritative and the
    /// frontend schema mirrors these values.
    /// </summary>
    public static class SupportDataLimits
    {
        /// <summary>The longest name of a row (Event.SupportData.Name nvarchar(50)).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The characters a name may hold (decision P1-2, widened 2026-11-18 to the legacy input rule, digits added for QA defect D32): letters, digits, spaces, the apostrophe, the hyphen, the ampersand, the period, the comma, the slash and the parentheses.</summary>
        public const string NamePattern = @"^[\p{L}\p{N} '\-&.,/()]+$";
    }
}
