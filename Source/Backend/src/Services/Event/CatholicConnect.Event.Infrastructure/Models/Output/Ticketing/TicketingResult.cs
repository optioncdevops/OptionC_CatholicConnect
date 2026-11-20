namespace CatholicConnect.Event.Infrastructure.Models.Output.Ticketing
{
    /// <summary>
    /// The event header a page of phase 4 shows above a form that is not a paged list (the registration settings, the registration form, the share links): the event
    /// name for the title and whether the event is Completed (the page shows read-only; the server refuses a change anyway). The narrowest base of
    /// RegistrationSettingResult, RegistrationFormResult and ShareLinksResult.
    /// </summary>
    public class EventHeaderResult
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (every write of its ticketing and registration setup is refused).
        /// </summary>
        public bool IsCompleted { get; set; }
    }

    /// <summary>
    /// The outcome row of a write of Event.usp_Ticket_Manage, Event.usp_Discount_Manage, Event.usp_RegistrationSetting_Manage, Event.usp_RegistrationForm_Manage and
    /// Event.usp_Invitation_Manage (scripts 088 to 091): a new id, 1, a number of rows, or a TicketingSaveStatus.
    /// </summary>
    public class TicketingSaveResult
    {
        /// <summary>
        /// Gets or sets the result: a new identifier after an add (positive), 1 after another success (the rows marked after a mark-sent), or a TicketingSaveStatus.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the procedures of phase 4 (scripts 088 to 091); the numbers are those of EventSaveStatus and ContentSaveStatus where the meaning is the same.
    /// </summary>
    public enum TicketingSaveStatus
    {
        /// <summary>The value must be unique: a live ticket of this type, a discount with this code, or a recipient already invited to the event.</summary>
        Exists = -1,

        /// <summary>A reference is not valid: the ticket type is not of the parish, the ticket is not of the event, or a question is not of the event.</summary>
        LookupInvalid = -2,

        /// <summary>A date rule: the sales period (not in the future, after the event, end not after start) or the registration period (after the event's end date).</summary>
        DateInvalid = -5,

        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The event already has the most tickets (50).</summary>
        TicketLimit = -8,

        /// <summary>The module of the feature is switched off in the event settings (Registration Form, or Discounts).</summary>
        ModuleDisabled = -9,

        /// <summary>The limited ticket quantities would exceed the number of participants of the event.</summary>
        CapacityExceeded = -10,

        /// <summary>A ticket number already has another live discount of the ticket.</summary>
        Overlap = -11,

        /// <summary>The ticket is free, or the reduction is not below the ticket price.</summary>
        NotBelowPrice = -12,

        /// <summary>A ticket number of the discount is above the ticket quantity.</summary>
        NumbersAboveQuantity = -13,

        /// <summary>The quantity of the price preview is outside the tickets per order of the ticket.</summary>
        QuantityOutsideOrder = -14,

        /// <summary>The questions of the registration form cannot be changed or deleted any more: the event has attendees.</summary>
        QuestionsLocked = -15,

        /// <summary>The event, or the row, does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
