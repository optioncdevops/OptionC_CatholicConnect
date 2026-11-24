namespace CatholicConnect.Event.Infrastructure.Models.Output.Contact
{
    /// <summary>
    /// One contact of the parish directory as the Contacts tab shows it.
    /// </summary>
    public class ContactResult
    {
        /// <summary>
        /// Gets or sets the contact identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name, or null.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the category identifier.
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the category name.
        /// </summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the company or individual name.
        /// </summary>
        public string Company { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the job title.
        /// </summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number as typed.
        /// </summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the contact is a favourite.
        /// </summary>
        public bool IsFavourite { get; set; }
    }

    /// <summary>
    /// One contact with its notes (the edit form).
    /// </summary>
    public class ContactDetailResult: ContactResult
    {
        /// <summary>
        /// Gets or sets the notes, or null.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The contact form: the contact (null for the blank add form) and the categories of the parish.
    /// </summary>
    public class ContactFormResult
    {
        /// <summary>
        /// Gets or sets the contact, or null for the blank add form.
        /// </summary>
        public ContactDetailResult? Contact { get; set; }

        /// <summary>
        /// Gets or sets the categories (support data node 2) of the parish.
        /// </summary>
        public List<EventLookupResult> Categories { get; set; } = [];
    }

    /// <summary>
    /// One active user of the parish as the Parish Users tab shows it (read only; replaces the legacy volunteers, decision EV9).
    /// </summary>
    public class ParishUserContactResult
    {
        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the user's primary role, or null.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is a favourite of the parish directory.
        /// </summary>
        public bool IsFavourite { get; set; }
    }

    /// <summary>
    /// One contact picked for an event (the people in charge of the event): what the event form shows and the public event page lists (never the notes or the category).
    /// </summary>
    public class EventContactResult
    {
        /// <summary>
        /// Gets or sets the contact identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name, or null.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the job title.
        /// </summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the company or individual name.
        /// </summary>
        public string Company { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number as typed.
        /// </summary>
        public string Phone { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result codes of Event.usp_Contact_Manage ActionId 11 (replace the contacts of an event): the numbers are those of the procedure.
    /// </summary>
    public enum EventContactSaveStatus
    {
        /// <summary>More contacts than the limit were sent (-5).</summary>
        TooMany = -5,

        /// <summary>A sent contact is not a contact of the organisation (-4).</summary>
        ContactInvalid = -4,

        /// <summary>The event is not an event of the organisation (-3).</summary>
        EventNotFound = -3,

        /// <summary>The contacts of the event were replaced (1).</summary>
        Done = 1
    }
}
