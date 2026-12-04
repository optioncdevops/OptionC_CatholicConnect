namespace CatholicConnect.Event.Infrastructure.Models.Output.Registration
{
    /// <summary>
    /// The registration settings of an event with the event header (Event.usp_RegistrationSetting_Manage ActionId 1): the event dates the period is bounded by, and
    /// the settings (the defaults, registration off, when nothing was saved). The dates are yyyy-MM-dd of the event's time zone.
    /// </summary>
    public class RegistrationSettingResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets the start date of the event.
        /// </summary>
        public string EventStartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end date of the event (the registration period may not end later).
        /// </summary>
        public string EventEndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether registration is open.
        /// </summary>
        public bool IsRegistrationEnabled { get; set; }

        /// <summary>
        /// Gets or sets the first day of registration, or null when registration is off.
        /// </summary>
        public string? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of registration, or null when registration is off.
        /// </summary>
        public string? EndDate { get; set; }

        /// <summary>
        /// Gets or sets the most registrations (0 = no limit).
        /// </summary>
        public int MaxRegistrations { get; set; }

        /// <summary>
        /// Gets or sets the number of participants of the event (the capacity the most registrations may not exceed; 0 when the event has none set).
        /// </summary>
        public int EventCapacity { get; set; }
    }

    /// <summary>
    /// The registration form of an event with the event header (Event.usp_RegistrationForm_Manage ActionId 1): whether the Registration Form module is on, the
    /// title, the description and the questions in their order.
    /// </summary>
    public class RegistrationFormResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the Registration Form module of the event is switched on (every change is refused when it is off).
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event has attendees: the questions are then locked (a change or a delete is refused).
        /// </summary>
        public bool HasRegistrations { get; set; }

        /// <summary>
        /// Gets or sets the title of the form, or null.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the description of the form, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the questions in the order of the form.
        /// </summary>
        public List<RegistrationQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// One question of the registration form as it is read back.
    /// </summary>
    public class RegistrationQuestionResult
    {
        /// <summary>
        /// Gets or sets the question identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the field name.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the input type: 1 Text, 2 Radio Button, 3 Dropdown, 4 Date, 5 Email, 6 Phone, 7 Number.
        /// </summary>
        public int InputType { get; set; }

        /// <summary>
        /// Gets or sets the input values of a radio button or a dropdown (comma separated), or null.
        /// </summary>
        public string? Options { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether an answer is required.
        /// </summary>
        public bool IsRequired { get; set; }

        /// <summary>
        /// Gets or sets the place of the question in the form, from 1.
        /// </summary>
        public int SortOrder { get; set; }
    }
}
