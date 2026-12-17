namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// One session of the legacy Training/SaveEvent body (TrainingInputs.SessionSave).
    /// </summary>
    public class LegacyTrainingSessionSaveDTO
    {
        /// <summary>Gets or sets the session id (0 for a new session).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the instructor.</summary>
        public string? Instructor { get; set; }

        /// <summary>Gets or sets the location.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the start, "yyyy-MM-ddTHH:mm:ss".</summary>
        public string? StartDateTime { get; set; }

        /// <summary>Gets or sets the end, "yyyy-MM-ddTHH:mm:ss".</summary>
        public string? EndDateTime { get; set; }

        /// <summary>Gets or sets the credit hours as text (legacy decimal(7,2)).</summary>
        public string? CreditHours { get; set; }
    }
}
