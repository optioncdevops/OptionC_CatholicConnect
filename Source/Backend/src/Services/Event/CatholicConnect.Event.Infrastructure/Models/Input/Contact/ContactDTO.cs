namespace CatholicConnect.Event.Infrastructure.Models.Input.Contact
{
    /// <summary>
    /// Input DTO of a contact of the parish directory (add and edit). The parish and the favourite flag are not part of it.
    /// </summary>
    public class ContactDTO
    {
        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name, or null.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the category (a Category, support data node 2, of the parish).
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the event the contact is the person in charge of (an event of the organisation).
        /// </summary>
        public int EventId { get; set; }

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
        /// Gets or sets the notes, or null.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The query of the contact and parish user lists: the paging, search and sort values (the parish is the token's) and, for the contacts, an optional event filter.
    /// </summary>
    public class ContactQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the event the contacts are listed for, or null for all (the Parish Users tab ignores it).
        /// </summary>
        public int? EventId { get; set; }
    }
}
