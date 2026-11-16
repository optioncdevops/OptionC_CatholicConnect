namespace CatholicConnect.Event.Infrastructure.Models.Output.Speaker
{
    /// <summary>
    /// One speaker of an event: a row of the speaker list and the record of the edit form (Event.usp_Speaker_Manage ActionIds 4 and 5).
    /// </summary>
    public class SpeakerResult: ContentLogoResult
    {
        /// <summary>
        /// Gets or sets the parish user the speaker is, or null for a speaker typed on the form.
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the speaker is an existing user of the parish.
        /// </summary>
        public bool IsExistingUser { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the job title, or null.
        /// </summary>
        public string? JobTitle { get; set; }

        /// <summary>
        /// Gets or sets the organization, or null.
        /// </summary>
        public string? Organization { get; set; }

        /// <summary>
        /// Gets or sets the profile text, or null.
        /// </summary>
        public string? Profile { get; set; }
    }

    /// <summary>
    /// One active user of the parish offered by the existing-users picker of the speaker form (Event.usp_Speaker_Manage ActionId 6): the coordinator row (id, name,
    /// e-mail) plus whether the user is already a speaker of the event.
    /// </summary>
    public class SpeakerUserResult: CoordinatorResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the user is already a live speaker of the event (a second time is refused).
        /// </summary>
        public bool IsSpeaker { get; set; }
    }
}
