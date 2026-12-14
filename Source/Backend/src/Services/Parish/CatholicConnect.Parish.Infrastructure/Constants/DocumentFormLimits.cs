namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits and fixed values of the online forms of the Documents Center (phase DC3: Parish.DocumentFormField, Parish.DocumentFormSubmission and
    /// Parish.DocumentFormAnswer, script 918): the field types, the sizes, the counts, the statuses, the answer formats and the sort keys. The validators and
    /// the services are authoritative and the frontend mirrors these values.
    /// </summary>
    public static class DocumentFormLimits
    {
        /// <summary>The field type Text: one line of text, at most TextAnswerMaxLength characters.</summary>
        public const byte FieldText = 1;

        /// <summary>The field type Long Text: several lines, at most AnswerMaxLength characters.</summary>
        public const byte FieldLongText = 2;

        /// <summary>The field type Number: a decimal number with a point as the separator.</summary>
        public const byte FieldNumber = 3;

        /// <summary>The field type Date: a day written yyyy-MM-dd.</summary>
        public const byte FieldDate = 4;

        /// <summary>The field type Email: an e-mail address.</summary>
        public const byte FieldEmail = 5;

        /// <summary>The field type Phone: digits, spaces and + ( ) - . with at least ProfileLimits.PhoneMinDigits digits.</summary>
        public const byte FieldPhone = 6;

        /// <summary>The field type Single Choice: one of the options.</summary>
        public const byte FieldSingleChoice = 7;

        /// <summary>The field type Multiple Choice: one or more of the options (sent as Values, stored as a JSON array).</summary>
        public const byte FieldMultipleChoice = 8;

        /// <summary>The field type Yes/No: YesValue or NoValue.</summary>
        public const byte FieldYesNo = 9;

        /// <summary>The most active fields of one form.</summary>
        public const int MaxFields = 40;

        /// <summary>The most field rows one save may send (active and inactive).</summary>
        public const int MaxFieldRows = 80;

        /// <summary>The longest field label (nvarchar(150)).</summary>
        public const int LabelMaxLength = 150;

        /// <summary>The longest help text of a field (nvarchar(300)).</summary>
        public const int HelpTextMaxLength = 300;

        /// <summary>The fewest options of a choice field.</summary>
        public const int MinOptions = 2;

        /// <summary>The most options of a choice field.</summary>
        public const int MaxOptions = 20;

        /// <summary>The longest option text.</summary>
        public const int OptionMaxLength = 100;

        /// <summary>The highest display order of a field (the lowest is 0).</summary>
        public const int SortOrderMax = 999;

        /// <summary>The longest stored answer (Parish.DocumentFormAnswer.Value, nvarchar(4000)).</summary>
        public const int AnswerMaxLength = 4000;

        /// <summary>The longest answer of a Text, Email or Phone field.</summary>
        public const int TextAnswerMaxLength = 250;

        /// <summary>The most answers one submission may send.</summary>
        public const int MaxAnswers = 80;

        /// <summary>The answer of a Yes/No field that means yes.</summary>
        public const string YesValue = "Yes";

        /// <summary>The answer of a Yes/No field that means no.</summary>
        public const string NoValue = "No";

        /// <summary>The format of a Date answer.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The pattern of an Email answer.</summary>
        public const string EmailPattern = @"^[A-Za-z0-9._%+'-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

        /// <summary>The time limit, in milliseconds, of one pattern check of an answer (Email, Phone).</summary>
        public const int PatternTimeoutMilliseconds = 250;

        /// <summary>The separator of the options of a Multiple Choice answer in the Excel export.</summary>
        public const string ExportOptionSeparator = "; ";

        /// <summary>The submission status New.</summary>
        public const byte StatusNew = 1;

        /// <summary>The submission status Reviewed.</summary>
        public const byte StatusReviewed = 2;

        /// <summary>The submissions sort key of the submission time (the default, newest first unless SortDescending is false and the key is given).</summary>
        public const string SortBySubmittedAt = "submittedAt";

        /// <summary>The submissions sort key of the user's name.</summary>
        public const string SortByUserName = "userName";

        /// <summary>The submissions sort key of the family name.</summary>
        public const string SortByFamilyName = "familyName";

        /// <summary>The submissions sort key of the status.</summary>
        public const string SortByStatus = "status";

        /// <summary>The My Form Submissions sort key of the newest first (the default).</summary>
        public const string MySortByNewest = "newest";

        /// <summary>The My Form Submissions sort key of the form title.</summary>
        public const string MySortByTitle = "title";

        /// <summary>The staff page a new submission notification opens (Parish.Notification.LinkPath).</summary>
        public const string SubmissionsLink = "/document-form-submissions";
    }
}
