namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The texts of the Import Vicariate workbook that are content, not messages: the column names used in the error list and the instruction rows of the template.
    /// </summary>
    public static class VicariateImportContent
    {
        /// <summary>The name of the vicariate id column in an error.</summary>
        public const string CodeColumnName = "Vicariate Id";

        /// <summary>The name of the vicariate name column in an error.</summary>
        public const string NameColumnName = "Vicariate Name";

        /// <summary>The name of the vicar general column in an error.</summary>
        public const string VicarColumnName = "Vicar General";

        /// <summary>The name of the start date column in an error.</summary>
        public const string StartDateColumnName = "Start Date";

        /// <summary>The name of the establishment date column in an error.</summary>
        public const string EstablishmentDateColumnName = "Establishment Date";

        /// <summary>The name of the mobile number column in an error.</summary>
        public const string MobileColumnName = "Mobile Number";

        /// <summary>The name of the e-mail column in an error.</summary>
        public const string EmailColumnName = "Email";

        /// <summary>The heading of the list of vicars in the template.</summary>
        public const string VicarListHeading = "Vicar General";

        /// <summary>Gets the instruction rows of the template (the first row is the title).</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string?>> Instructions =
        [
            ["How To Fill The Vicariate Worksheet"],
            ["Fill the first worksheet (Vicariate) and do not change its heading row. Each row below the headings is one vicariate."],
            ["A heading marked with * is required: Vicariate Name *, Vicar General *, Establishment Date * (a vicariate cannot be established in the future), Mobile Number * and Email *."],
            [$"Vicariate Id: needed only when your diocese types its ids by hand (General Settings, Id Format); at most {VicariateLimits.CodeMaxLength} characters. When the diocese generates its ids, leave the column empty: any value is ignored and the ids follow the prefix of General Settings in row order."],
            [$"Vicariate Name: at most {VicariateLimits.NameMaxLength} characters; unique in the file and among the vicariates of the diocese."],
            ["Vicar General: copy a line of the worksheet Vicar General List, for example 12: Mary Smith (the number before the colon is what counts). Only an active pastor, associate pastor or assistant pastor of the diocese is accepted."],
            [$"Start Date and Establishment Date: an Excel date, or text in the format {VicariateImportLimits.DateFormat} (for example 1998-04-23). Start Date may stay empty: the establishment date is used."],
            ["Mobile Number: in the format (999) 999-9999."],
            [$"Email: at most {VicariateLimits.EmailMaxLength} characters; unique in the file and among the vicariates of the diocese."],
            [$"The file: an Excel workbook (.xlsx) of at most {VicariateImportLimits.MaxFileBytes / (1024 * 1024)} MB with at most {VicariateImportLimits.MaxDataRows} vicariates. Empty rows are skipped."],
            ["First check the file with Validate Data; the vicariates are saved only when the file has no error, all of them or none."]
        ];
    }
}
