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

        /// <summary>
        /// Gets or sets the event the contact is the person in charge of, or null for a contact added before events were linked.
        /// </summary>
        public int? EventId { get; set; }

        /// <summary>
        /// Gets or sets the name of that event, or an empty text.
        /// </summary>
        public string EventName { get; set; } = string.Empty;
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
}
