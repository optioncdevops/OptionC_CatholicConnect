namespace CatholicConnect.Report.Application.Models.Engine
{
    /// <summary>
    /// One column of a tabular report (TabularReportBuilder): the header text, the property of the row class it shows, its relative width and an
    /// optional display format.
    /// </summary>
    public class TabularColumn
    {
        /// <summary>Gets or sets the Title Case header text.</summary>
        public string Caption { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the property of the row class shown in the column (a letter, then letters, digits or underscores).</summary>
        public string FieldName { get; set; } = string.Empty;

        /// <summary>Gets or sets the width of the column relative to the others (the columns share the page width in proportion).</summary>
        public float Width { get; set; } = 1f;

        /// <summary>Gets or sets the .NET format of the value, for example "{0:dd-MM-yyyy}" or "{0:N2}"; empty shows the value as it is.</summary>
        public string TextFormat { get; set; } = string.Empty;
    }
}
