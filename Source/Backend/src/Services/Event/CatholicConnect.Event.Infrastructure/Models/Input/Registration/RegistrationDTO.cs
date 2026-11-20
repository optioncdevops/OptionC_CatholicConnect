namespace CatholicConnect.Event.Infrastructure.Models.Input.Registration
{
    /// <summary>
    /// Input DTO of the registration settings of an event: registration open or not, the registration period (dates of the event's time zone) and the most
    /// registrations. The period is ignored (stored empty) when registration is off, as the legacy page cleared it. Bound from the JSON body of
    /// RegistrationController.SaveRegistrationSettings; the event is the eventId of the query string.
    /// </summary>
    public class RegistrationSettingDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether registration is open.
        /// </summary>
        public bool IsRegistrationEnabled { get; set; }

        /// <summary>
        /// Gets or sets the first day of registration (yyyy-MM-dd), required when registration is open.
        /// </summary>
        public string? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of registration (yyyy-MM-dd, not before the start, no later than the event's end date), required when registration is open.
        /// </summary>
        public string? EndDate { get; set; }

        /// <summary>
        /// Gets or sets the most registrations (0 to 99,999; 0 = no limit).
        /// </summary>
        public int MaxRegistrations { get; set; }
    }

    /// <summary>
    /// Input DTO of the registration form of an event, saved whole: the title, the description and the questions in the order of the form (a question not sent is
    /// removed). Bound from the JSON body of RegistrationController.SaveRegistrationForm; the event is the eventId of the query string.
    /// </summary>
    public class RegistrationFormDTO
    {
        /// <summary>
        /// Gets or sets the title of the form (at most 100 characters), or null.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the description of the form (at most 150 characters), or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the questions in the order of the form (at most 30).
        /// </summary>
        public List<RegistrationQuestionDTO> Questions { get; set; } = [];
    }

    /// <summary>
    /// One question of the registration form: its identifier (0 for a new question), the field name, the input type, the input values of a radio button or a
    /// dropdown, and whether an answer is required. Serialised to JSON by the repository for the procedure.
    /// </summary>
    public class RegistrationQuestionDTO
    {
        /// <summary>
        /// Gets or sets the question identifier: 0 for a new question, otherwise a question of the event.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the field name (1 to 100 characters, unique in the form).
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the input type: 1 Text, 2 Radio Button, 3 Dropdown, 4 Date, 5 Email, 6 Phone, 7 Number.
        /// </summary>
        public int InputType { get; set; }

        /// <summary>
        /// Gets or sets the input values of a radio button or a dropdown (2 to 20 comma separated values of at most 50 characters); ignored for the other types.
        /// </summary>
        public string? Options { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether an answer is required.
        /// </summary>
        public bool IsRequired { get; set; }
    }
}
