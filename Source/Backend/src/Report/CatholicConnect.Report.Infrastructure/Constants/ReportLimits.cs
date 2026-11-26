namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// Limits and formats of an export request, shared by the validator (ReportExportDTOValidator) and the parameter binder. The frontend mirrors them.
    /// </summary>
    public static class ReportLimits
    {
        /// <summary>The longest report key.</summary>
        public const int KeyMaxLength = 100;

        /// <summary>The characters a report key may contain.</summary>
        public const string KeyPattern = "^[A-Za-z0-9._-]+$";

        /// <summary>The most parameters one export may send.</summary>
        public const int MaxParameterCount = 30;

        /// <summary>The longest parameter name.</summary>
        public const int ParameterNameMaxLength = 64;

        /// <summary>A parameter name: a letter, then letters and digits (it becomes a stored procedure parameter name).</summary>
        public const string ParameterNamePattern = "^[A-Za-z][A-Za-z0-9]*$";

        /// <summary>The longest parameter value, before the report's own MaxLength of a Text parameter applies.</summary>
        public const int ParameterValueMaxLength = 500;

        /// <summary>The longest value of a Text parameter whose definition sets no MaxLength of its own.</summary>
        public const int ParameterTextDefaultMaxLength = 100;

        /// <summary>The text form of a Date parameter.</summary>
        public const string DateParameterFormat = "yyyy-MM-dd";
    }
}
