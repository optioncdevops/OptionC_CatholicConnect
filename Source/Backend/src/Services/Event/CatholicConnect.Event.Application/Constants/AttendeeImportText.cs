namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// The content of the instruction sheet of the attendee import template (workbook content, not a user message).
    /// </summary>
    public static class AttendeeImportText
    {
        /// <summary>The title of the instruction sheet.</summary>
        public const string Title = "How To Fill The Attendees Sheet";

        /// <summary>The instruction for the Ticket column.</summary>
        public const string TicketLine = "Ticket: one of the tickets listed below, written exactly as listed.";

        /// <summary>The instruction for the name columns.</summary>
        public const string NameLine = "First Name and Last Name: required, at most 50 characters each.";

        /// <summary>The instruction for the e-mail column.</summary>
        public const string EmailLine = "Email: optional; a valid address of at most 255 characters. Family members may share one address.";

        /// <summary>The instruction for the question columns.</summary>
        public const string QuestionLine = "Every other column is a question of the event's registration form: answer the required ones; use one of the allowed values for a radio button or dropdown; write a date as yyyy-MM-dd.";

        /// <summary>The instruction for the limits of the file.</summary>
        public const string LimitLine = "Limits: an .xlsx file of at most 2 MB with at most 500 rows below the header. Do not change or move the header row.";

        /// <summary>The instruction for what an error does.</summary>
        public const string AllOrNoneLine = "If any row is wrong nothing is imported: the page lists the rows to correct.";

        /// <summary>The heading of the ticket list.</summary>
        public const string TicketsHeading = "Tickets Of This Event";

        /// <summary>The heading of the question list.</summary>
        public const string QuestionsHeading = "Questions Of This Event";

        /// <summary>The note of a paid ticket.</summary>
        public const string Paid = "Paid";

        /// <summary>The note of a free ticket.</summary>
        public const string Free = "Free";

        /// <summary>The note of a required question.</summary>
        public const string Required = "Required";

        /// <summary>The note of an optional question.</summary>
        public const string Optional = "Optional";

        /// <summary>The label of the allowed values of a question.</summary>
        public const string AllowedValues = "Allowed values: ";

        /// <summary>The note of a date question.</summary>
        public const string DateFormatNote = "Date, written yyyy-MM-dd";

        /// <summary>The note of an email question.</summary>
        public const string EmailNote = "Email address, like name@example.com";

        /// <summary>The note of a phone question.</summary>
        public const string PhoneNote = "Phone number of 7 to 15 digits, a leading + is allowed";

        /// <summary>The note of a number question.</summary>
        public const string NumberNote = "Number, like 12 or 12.5";

        /// <summary>The note of a text question.</summary>
        public const string TextNote = "Text, at most 1000 characters";

        /// <summary>The width of the first column of the instruction sheet in characters.</summary>
        public const double InstructionColumnWidth = 110;
    }
}
