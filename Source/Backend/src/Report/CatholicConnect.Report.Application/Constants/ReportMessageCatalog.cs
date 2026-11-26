namespace CatholicConnect.Report.Application.Constants
{
    /// <summary>
    /// Report-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes. None yet: every outcome of the
    /// report engine maps to a shared code.
    /// </summary>
    public static class ReportErrorCodes
    {
    }

    /// <summary>
    /// Report-specific user-facing messages returned in ResultArgs.StatusMessage (Title Case, ending with a period), the validator messages and the
    /// fixed texts printed on a report, in addition to the shared ErrorMessages. A {0} is filled by the service with string.Format before it answers.
    /// </summary>
    public static class ReportMessages
    {
        /// <summary>The report key names no report of the catalog.</summary>
        public const string ReportNotFound = "Report Not Found.";

        /// <summary>The signed-in user's token carries no value for the report's scope (diocese, parish or organisation).</summary>
        public const string ReportScopeMissing = "Your Account Has No Access To This Report.";

        /// <summary>The requested format is not one of the report's formats.</summary>
        public const string ReportFormatNotAllowed = "This Report Cannot Be Exported In The Requested Format.";

        /// <summary>The report's query returned more rows than Report:MaxRows.</summary>
        public const string ReportTooManyRows = "The Report Has Too Many Rows. Narrow The Filters And Try Again.";

        /// <summary>The client went away (request cancelled) before the report was ready.</summary>
        public const string ReportCancelled = "The Report Request Was Cancelled.";

        /// <summary>A parameter name that the report does not declare; {0} is the name.</summary>
        public static readonly System.Text.CompositeFormat ParameterUnknown = System.Text.CompositeFormat.Parse("The Parameter {0} Is Not Known For This Report.");

        /// <summary>A required parameter without a value; {0} is the parameter label.</summary>
        public static readonly System.Text.CompositeFormat ParameterRequired = System.Text.CompositeFormat.Parse("{0} Is Required.");

        /// <summary>A value that does not convert to the parameter's type; {0} is the parameter label.</summary>
        public static readonly System.Text.CompositeFormat ParameterInvalid = System.Text.CompositeFormat.Parse("{0} Has An Invalid Value.");

        /// <summary>A text value longer than the parameter's MaxLength; {0} is the parameter label.</summary>
        public static readonly System.Text.CompositeFormat ParameterTooLong = System.Text.CompositeFormat.Parse("{0} Is Too Long.");

        /// <summary>Validator: the report key is empty.</summary>
        public const string ReportKeyRequired = "Report Key Is Required.";

        /// <summary>Validator: the report key is longer than ReportLimits.KeyMaxLength.</summary>
        public const string ReportKeyTooLong = "Report Key Must Be At Most 100 Characters.";

        /// <summary>Validator: the report key has a character outside ReportLimits.KeyPattern.</summary>
        public const string ReportKeyInvalid = "Report Key May Contain Only Letters, Digits, Dots, Hyphens And Underscores.";

        /// <summary>Validator: the format is not a ReportFormat value.</summary>
        public const string FormatInvalid = "Format Is Not Valid.";

        /// <summary>Validator: the parameters were sent as null (an empty object is accepted).</summary>
        public const string ParametersRequired = "Parameters Are Required.";

        /// <summary>Validator: more parameters than ReportLimits.MaxParameterCount.</summary>
        public const string TooManyParameters = "At Most 30 Parameters Are Allowed.";

        /// <summary>Validator: a parameter name outside ReportLimits.ParameterNamePattern or longer than ReportLimits.ParameterNameMaxLength.</summary>
        public const string ParameterNameInvalid = "Each Parameter Name Must Start With A Letter And Contain Only Letters And Digits, Up To 64 Characters.";

        /// <summary>Validator: the same parameter name sent twice in different letter case.</summary>
        public const string ParameterNameDuplicate = "Each Parameter May Be Sent Only Once.";

        /// <summary>Validator: a parameter value longer than ReportLimits.ParameterValueMaxLength.</summary>
        public const string ParameterValueTooLong = "Each Parameter Value Must Be At Most 500 Characters.";

        /// <summary>Printed under the title of a tabular report; {0} is the user's name, {1} the date and time.</summary>
        public static readonly System.Text.CompositeFormat PrintedBy = System.Text.CompositeFormat.Parse("Printed By {0} On {1} UTC");

        /// <summary>Printed in the page footer of a tabular report; {0} is the page number, {1} the page count.</summary>
        public const string PageNumber = "Page {0} Of {1}";
    }

    /// <summary>
    /// Log templates written by the Report service (named placeholders, used with AppLogger).
    /// </summary>
    public static class ReportLogMessages
    {
        /// <summary>Listing the reports threw.</summary>
        public const string GetReportsFailed = "Listing the reports failed for user {UserId}.";

        /// <summary>Building or exporting a report threw.</summary>
        public const string ExportReportFailed = "Exporting report {ReportKey} as {Format} failed for user {UserId}.";

        /// <summary>A report returned more rows than Report:MaxRows and was refused.</summary>
        public const string ReportRowLimitExceeded = "Report {ReportKey} returned {RowCount} rows, more than the limit {MaxRows}, for user {UserId}.";

        /// <summary>A user asked for a report outside the scope of the token.</summary>
        public const string ReportScopeRefused = "Report {ReportKey} was refused for user {UserId}: the token carries no {Scope}.";
    }
}
