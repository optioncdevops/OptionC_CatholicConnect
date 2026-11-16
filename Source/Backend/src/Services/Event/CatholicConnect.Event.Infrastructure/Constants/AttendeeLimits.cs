namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the attendee, check-in and import features (phase 6). The name, e-mail and answer lengths are those of BookingLimits (the attendee columns of script 093); the
    /// validators are authoritative and the frontend schemas mirror these values.
    /// </summary>
    public static class AttendeeLimits
    {
        /// <summary>The longest attendee code typed into the scan box (Event.Attendee.AttendeeCode varchar(12)).</summary>
        public const int CodeMaxLength = 12;

        /// <summary>The characters of an attendee code: letters and digits, 1 to 12 of them.</summary>
        public const string CodePattern = "^[A-Za-z0-9]{1,12}$";

        /// <summary>The largest import file in bytes (2 MB).</summary>
        public const long ImportMaxBytes = 2 * 1024 * 1024;

        /// <summary>The most data rows of one import file (the header row is not counted).</summary>
        public const int ImportMaxRows = 500;

        /// <summary>The most row errors an import answer lists.</summary>
        public const int ImportMaxErrors = 100;

        /// <summary>The extension of an import file.</summary>
        public const string ImportExtension = ".xlsx";

        /// <summary>The number of leading bytes read to recognise a workbook (a zip package starts with PK 03 04).</summary>
        public const int ImportSignatureLength = 4;

        /// <summary>The first bytes of an .xlsx workbook (a zip package: PK 03 04).</summary>
        public static readonly byte[] ImportSignature = [0x50, 0x4B, 0x03, 0x04];

        /// <summary>The fixed columns of the import template before the question columns: Ticket, First Name, Last Name, Email.</summary>
        public const int ImportFixedColumns = 4;

        /// <summary>The first data row of the import file (row 1 is the header).</summary>
        public const int ImportFirstDataRow = 2;

        /// <summary>The name of the first worksheet of the import template.</summary>
        public const string ImportSheetName = "Attendees";

        /// <summary>The name of the instruction worksheet of the import template.</summary>
        public const string ImportInstructionSheetName = "Instructions";

        /// <summary>The download name of the import template.</summary>
        public const string ImportTemplateFileName = "AttendeeImportTemplate.xlsx";

        /// <summary>The media type of an .xlsx workbook.</summary>
        public const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The header of the ticket column of the import template.</summary>
        public const string ImportTicketHeader = "Ticket";

        /// <summary>The header of the first name column of the import template.</summary>
        public const string ImportFirstNameHeader = "First Name";

        /// <summary>The header of the last name column of the import template.</summary>
        public const string ImportLastNameHeader = "Last Name";

        /// <summary>The header of the e-mail column of the import template.</summary>
        public const string ImportEmailHeader = "Email";

        /// <summary>The widest column of the import template in characters.</summary>
        public const double ImportColumnWidth = 24;
    }
}
