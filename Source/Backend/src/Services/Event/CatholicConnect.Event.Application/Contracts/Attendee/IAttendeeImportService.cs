namespace CatholicConnect.Event.Application.Contracts.Attendee
{
    /// <summary>
    /// The outcome of reading an import workbook: either a failure of the whole file (not a workbook, no rows, too many rows, not the template), the error rows, or the
    /// rows as the JSON array the import procedure reads.
    /// </summary>
    public class AttendeeImportPlan
    {
        /// <summary>
        /// Gets or sets the message of a failure of the whole file, or null when the file could be read as the template.
        /// </summary>
        public string? FailureMessage { get; set; }

        /// <summary>
        /// Gets or sets the rows that are wrong (at most AttendeeLimits.ImportMaxErrors).
        /// </summary>
        public List<AttendeeImportRowResult> Errors { get; set; } = [];

        /// <summary>
        /// Gets or sets the valid rows as a JSON array for Event.usp_Attendee_Manage ActionId 6, or null when the file has a failure or errors.
        /// </summary>
        public string? RowsJson { get; set; }

        /// <summary>
        /// Gets or sets the number of data rows read (blank rows are not counted).
        /// </summary>
        public int RowCount { get; set; }
    }

    /// <summary>
    /// Service contract of the attendee import file: builds the per-event template and reads and validates an uploaded workbook entirely on the server (decision P6-7).
    /// Service Responsibility:
    /// - Uses the shared Excel helper (BSoft.XlsxForge behind IExcelWorkbookService); nothing is stored and no database is read: the event's tickets and questions come in.
    /// </summary>
    public interface IAttendeeImportService
    {
        /// <summary>
        /// Builds the import template of an event: a sheet with the headers and a sheet of instructions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step.
        /// Request Flow: IAttendeeService.GetImportTemplateAsync() -> IAttendeeImportService.BuildTemplate() -> IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: None.
        /// Business Logic: The header is Ticket, First Name, Last Name, Email and one column per question; date questions get the date format; the instruction sheet lists the tickets and the values of the questions.
        /// Response Details: The bytes of the workbook.
        /// </remarks>
        /// <param name="template">The event's tickets and questions.</param>
        /// <returns>The bytes of the .xlsx workbook.</returns>
        byte[] BuildTemplate(AttendeeImportTemplateResult template);

        /// <summary>
        /// Reads an uploaded workbook and validates every row against the event's tickets and questions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Import step.
        /// Request Flow: IAttendeeService.ImportAttendeesAsync() -> IAttendeeImportService.ParseImport() -> IExcelWorkbookService.ReadFirstSheet().
        /// Validation Details: The header row must be the template header; at most 500 data rows; names 1 to 50, e-mail format, ticket name, required answers, options and dates.
        /// Business Logic: Blank rows are skipped; every problem of a row is listed in one message; at most 100 rows are listed.
        /// Response Details: The plan: a file failure, the error rows, or the rows as JSON.
        /// </remarks>
        /// <param name="stream">A seekable stream holding the workbook.</param>
        /// <param name="template">The event's tickets and questions.</param>
        /// <returns>The plan.</returns>
        AttendeeImportPlan ParseImport(Stream stream, AttendeeImportTemplateResult template);
    }
}
