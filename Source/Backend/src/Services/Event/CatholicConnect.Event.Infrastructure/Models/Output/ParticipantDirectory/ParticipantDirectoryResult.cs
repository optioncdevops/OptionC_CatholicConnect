namespace CatholicConnect.Event.Infrastructure.Models.Output.ParticipantDirectory
{
    /// <summary>
    /// One self-registered participant account that has booked an event of the organization, as the Participants list shows it. It never holds a password, encrypted or not.
    /// </summary>
    public class ParticipantDirectoryResult
    {
        /// <summary>
        /// Gets or sets the participant identifier.
        /// </summary>
        public int ParticipantId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address (the sign-in name).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number (empty when none).
        /// </summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the participant has verified the e-mail address.
        /// </summary>
        public bool IsEmailVerified { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the date the account was created.
        /// </summary>
        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the number of events of the organization the participant has booked.
        /// </summary>
        public int EventCount { get; set; }
    }
}
