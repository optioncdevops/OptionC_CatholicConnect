namespace CatholicConnect.Event.Infrastructure.Models.Output.Participant
{
    /// <summary>
    /// The columns every participant output shows: the identity and whether the e-mail address is verified. The narrowest base of ParticipantSignInRow and
    /// ParticipantProfileResult, and the participant of a ParticipantSignInResult. No password is ever part of a result.
    /// </summary>
    public class ParticipantAccountResult
    {
        /// <summary>
        /// Gets or sets the participant identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the e-mail address was verified with a code.
        /// </summary>
        public bool IsEmailVerified { get; set; }
    }

    /// <summary>
    /// The row the sign-in reads (Event.usp_Participant_Manage ActionId 2): the account, whether it is active and whether the typed password matches. Never sent to
    /// the client.
    /// </summary>
    public class ParticipantSignInRow: ParticipantAccountResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the typed password matches the stored one (dbo.fn_PasswordMatches).
        /// </summary>
        public bool PasswordMatches { get; set; }
    }

    /// <summary>
    /// The profile of the signed-in participant (the checkout pre-fills the first attendee from it).
    /// </summary>
    public class ParticipantProfileResult: ParticipantAccountResult
    {
        /// <summary>
        /// Gets or sets the middle name, or null.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the date of birth, or null.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the gender (1 Male, 2 Female, 3 Other), or null.
        /// </summary>
        public int? Gender { get; set; }

        /// <summary>
        /// Gets or sets the phone number.
        /// </summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state, or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the name of the state, or null.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country, or null.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the name of the country, or null.
        /// </summary>
        public string? CountryName { get; set; }
    }

    /// <summary>
    /// The answer of a participant sign-up or sign-in: the participant token, its expiry and the participant.
    /// </summary>
    public class ParticipantSignInResult
    {
        /// <summary>
        /// Gets or sets the participant access token (audience of the Participant scheme; refused by every staff endpoint).
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the token expires (UTC).
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Gets or sets the participant.
        /// </summary>
        public ParticipantAccountResult Participant { get; set; } = new ParticipantAccountResult();
    }

    /// <summary>
    /// One notification of a participant (Event.ParticipantNotification).
    /// </summary>
    public class ParticipantNotificationResult
    {
        /// <summary>
        /// Gets or sets the notification identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the event the notification is about, or null.
        /// </summary>
        public int? EventId { get; set; }

        /// <summary>
        /// Gets or sets the name of the event, or null.
        /// </summary>
        public string? EventName { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the participant has read it.
        /// </summary>
        public bool IsRead { get; set; }

        /// <summary>
        /// Gets or sets when it was written (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The header bell of the portal: the unread count and the latest five notifications.
    /// </summary>
    public class NotificationSummaryResult
    {
        /// <summary>
        /// Gets or sets the number of unread notifications.
        /// </summary>
        public int UnreadCount { get; set; }

        /// <summary>
        /// Gets or sets the latest five notifications, newest first.
        /// </summary>
        public List<ParticipantNotificationResult> Latest { get; set; } = [];
    }

    /// <summary>
    /// The result codes of Event.usp_Participant_Manage (script 092).
    /// </summary>
    public enum ParticipantSaveStatus
    {
        /// <summary>An account with this e-mail address exists.</summary>
        Exists = -1,

        /// <summary>The current password of a change is wrong.</summary>
        WrongPassword = -3,

        /// <summary>There is no live verification code, or it has expired.</summary>
        CodeExpired = -4,

        /// <summary>The verification code is wrong.</summary>
        CodeWrong = -5,

        /// <summary>The verification code had too many wrong tries.</summary>
        TooManyTries = -7,

        /// <summary>The participant does not exist or is not active.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
