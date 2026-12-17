namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// The multipart body of the legacy FileLibrary/SaveFile (the form fields of FileLibraryInputs.FileSave as sent, and what the form file is),
    /// read by the Diocese API to check it before the call is forwarded unchanged (Doc/Migration/OptionCDioceseApi/Inventory/E_filelibrary_training_support.md
    /// section 5). The form values stay text: the validator judges them.
    /// </summary>
    public class LegacyFileSaveDTO
    {
        /// <summary>Gets or sets the file id as sent ("0" or empty adds a file).</summary>
        public string? Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string? Title { get; set; }

        /// <summary>Gets or sets the description.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the first day the file is offered, as sent.</summary>
        public string? StartDate { get; set; }

        /// <summary>Gets or sets the last day the file is offered, as sent.</summary>
        public string? EndDate { get; set; }

        /// <summary>Gets or sets the Target Schools value, as sent.</summary>
        public string? TargetSchools { get; set; }

        /// <summary>Gets or sets the Target Audience value, as sent.</summary>
        public string? TargetAudience { get; set; }

        /// <summary>Gets or sets the Is Available flag, as sent ("true" or "false"; empty is false).</summary>
        public string? IsAvailable { get; set; }

        /// <summary>Gets or sets the number of form files of the body.</summary>
        public int FileCount { get; set; }

        /// <summary>Gets or sets the name of the first form file, or null when there is none.</summary>
        public string? FileName { get; set; }

        /// <summary>Gets or sets the size of the first form file in bytes (0 when there is none).</summary>
        public long FileLength { get; set; }
    }
}
