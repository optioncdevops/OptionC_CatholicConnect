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
    /// The query of the contact and parish user lists: the paging, search and sort values (the parish is the token's).
    /// </summary>
    public class ContactQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO of the contacts picked for an event: the event and the full list of contacts of the directory that are its people in charge (the list replaces the earlier one).
    /// </summary>
    public class EventContactsDTO
    {
        /// <summary>
        /// Gets or sets the event (an event of the organisation).
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the identifiers of the picked contacts of the directory, at most ContactLimits.EventContactsMax; an empty list clears the picks.
        /// </summary>
        public List<int> ContactIds { get; set; } = [];
    }
}
