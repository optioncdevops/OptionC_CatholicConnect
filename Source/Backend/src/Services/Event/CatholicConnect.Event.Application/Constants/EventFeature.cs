namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// The pages of the Event portal a right is granted on: the page ids of Event.ModuleFeature (seeded by
    /// Source/Database/2.Script/078_Event_ModuleFeature.sql, ids 28 to 30 by 096_Event_Attendee_Staff.sql, id 39 (Live Streaming) by 101_Event_LiveStream.sql, hidden as a right by 656 because the live streams follow PhotoGallery, id 40 by 103_Event_Survey.sql; ids 31 to 38 are section headers and have no right). The values are stored
    /// in Event.ModuleRight and never change. A controller names its feature with the FeatureAccess attribute; a member is used by a
    /// controller when its phase is built.
    /// </summary>
    public enum EventFeature
    {
        /// <summary>The home page (menu "Home").</summary>
        Home = 1,

        /// <summary>The events calendar (menu "Events Calendar").</summary>
        EventsCalendar = 2,

        /// <summary>The events (menu "Events").</summary>
        Events = 3,

        /// <summary>The event settings (menu "Event Settings").</summary>
        EventSettings = 4,

        /// <summary>The registration form (menu "Registration Form").</summary>
        RegistrationForm = 5,

        /// <summary>The tickets (menu "Tickets").</summary>
        Tickets = 6,

        /// <summary>The discounts (menu "Discounts").</summary>
        Discounts = 7,

        /// <summary>The speakers (menu "Speakers").</summary>
        Speakers = 8,

        /// <summary>The sponsors (menu "Sponsors").</summary>
        Sponsors = 9,

        /// <summary>The photo gallery (menu "Photo Gallery").</summary>
        PhotoGallery = 10,

        /// <summary>The checklist (menu "Checklist").</summary>
        Checklist = 11,

        /// <summary>The budgets (menu "Budgets").</summary>
        Budgets = 12,

        /// <summary>The donations (menu "Donations").</summary>
        Donations = 13,

        /// <summary>The in-kind gifts (menu "In-Kind Gifts").</summary>
        InKindGifts = 14,

        /// <summary>The contact directory (menu "Contact Directory").</summary>
        ContactDirectory = 15,

        /// <summary>The locations lookup (menu "Locations").</summary>
        Locations = 16,

        /// <summary>The categories lookup (menu "Categories").</summary>
        Categories = 17,

        /// <summary>The event types lookup (menu "Event Types").</summary>
        EventTypes = 18,

        /// <summary>The task categories lookup (menu "Task Categories").</summary>
        TaskCategories = 19,

        /// <summary>The statuses lookup (menu "Statuses").</summary>
        Statuses = 20,

        /// <summary>The offer types lookup (menu "Offer Types").</summary>
        OfferTypes = 21,

        /// <summary>The payment types lookup (menu "Payment Types").</summary>
        PaymentTypes = 22,

        /// <summary>The ticket types lookup (menu "Ticket Types").</summary>
        TicketTypes = 23,

        /// <summary>The countries lookup (menu "Countries").</summary>
        Countries = 24,

        /// <summary>The states lookup (menu "States").</summary>
        States = 25,

        /// <summary>The organization profile (menu "Organization Profile").</summary>
        OrganizationProfile = 26,

        /// <summary>The event evaluations (menu "Event Evaluations").</summary>
        EventEvaluations = 27,

        /// <summary>The attendees: list, add, edit, delete and import (menu "Attendees", script 096).</summary>
        Attendees = 28,

        /// <summary>The check-in of attendees (menu "Check-In", script 096).</summary>
        CheckIn = 29,

        /// <summary>The badge templates and badge printing (menu "Badges", script 096).</summary>
        Badges = 30,

        /// <summary>The surveys: event and default surveys, their results and the share (menu "Surveys", script 103).</summary>
        Surveys = 40,

        /// <summary>The staff users of the organisation: list, add, edit, set password and delete (menu "Users", script 130).</summary>
        Users = 41,

        /// <summary>The budget categories lookup (menu "Budget Categories", script 150).</summary>
        BudgetCategories = 42,

        /// <summary>The sponsorship types lookup (menu "Sponsorship Types", script 632).</summary>
        SponsorshipTypes = 45,

        /// <summary>The contact categories lookup (menu "Contact Categories", script 650).</summary>
        ContactCategories = 46,

        /// <summary>The role rights: the page access of each role (menu "User Rights", script 160).</summary>
        RoleRights = 43,

        /// <summary>The roles of the organisation: list, add, rename and delete (menu "Roles", script 161).</summary>
        Roles = 44,

        /// <summary>The participants: the self-registered accounts that booked an event of the organisation, read only (menu "Participants", script 682).</summary>
        Participants = 47
    }

    /// <summary>
    /// The access a role has on a feature, as Event.ModuleRight stores it and Event.usp_ModuleRight_GetAccess returns it.
    /// </summary>
    public enum AccessRight
    {
        /// <summary>No access (also the answer when there is no right row).</summary>
        Deny = 0,

        /// <summary>Read and change.</summary>
        ReadWrite = 1,

        /// <summary>Read only.</summary>
        ReadOnly = 2
    }
}
