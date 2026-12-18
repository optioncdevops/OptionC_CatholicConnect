namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// The JSON body of the legacy Training/SaveEvent (TrainingInputs.EventSave), read by the Diocese API to check it, and to make its rich-text
    /// content safe, before the call is forwarded (Doc/Migration/OptionCDioceseApi/Inventory/E_filelibrary_training_support.md section 13).
    /// </summary>
    public class LegacyTrainingEventSaveDTO
    {
        /// <summary>Gets or sets the event id (0 adds an event).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string? Title { get; set; }

        /// <summary>Gets or sets the content, rich-text HTML.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the most registrations the event takes.</summary>
        public int Capacity { get; set; }

        /// <summary>Gets or sets the first day of registration, "yyyy-MM-dd".</summary>
        public string? RegistrationStartDate { get; set; }

        /// <summary>Gets or sets the last day of registration, "yyyy-MM-dd".</summary>
        public string? RegistrationEndDate { get; set; }

        /// <summary>Gets or sets the sessions of the event.</summary>
        public List<LegacyTrainingSessionSaveDTO>? Sessions { get; set; }
    }
}
