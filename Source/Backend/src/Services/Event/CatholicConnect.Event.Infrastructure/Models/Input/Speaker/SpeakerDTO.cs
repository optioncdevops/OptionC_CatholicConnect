namespace CatholicConnect.Event.Infrastructure.Models.Input.Speaker
{
    /// <summary>
    /// Input DTO to add or update a speaker of an event. A speaker is either typed on the form (UserId null: first name, last name and e-mail required) or an existing
    /// user of the parish (UserId set: the procedure copies the user's first name, last name and e-mail, and the three fields of the request are ignored). The event is
    /// the eventId of the query string; the parish and the user who saves are never part of the request. Bound from the JSON body of SpeakerController.SaveSpeaker and
    /// UpdateSpeaker. The logo is uploaded afterwards by UploadSpeakerLogo.
    /// </summary>
    public class SpeakerDTO
    {
        /// <summary>
        /// Gets or sets the parish user the speaker is (an active user of the signed-in user's parish), or null for a speaker typed on the form.
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name (1 to 100 characters; ignored when UserId is set).
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name (1 to 100 characters; ignored when UserId is set).
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address (at most 255 characters, unique among the speakers of the event; ignored when UserId is set).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the job title (at most 250 characters), or null.
        /// </summary>
        public string? JobTitle { get; set; }

        /// <summary>
        /// Gets or sets the organization (at most 100 characters), or null.
        /// </summary>
        public string? Organization { get; set; }

        /// <summary>
        /// Gets or sets the profile text (at most 500 characters), or null.
        /// </summary>
        public string? Profile { get; set; }
    }
}
