namespace CatholicConnect.DPCommon.Application.Constants
{
    /// <summary>
    /// Texts of the Institutions import template (decision IN28): the headings of the list worksheets and the instructions. Content, not messages.
    /// </summary>
    public static class InstitutionImportContent
    {
        /// <summary>The heading of the Type List worksheet.</summary>
        public const string TypeListHeading = "Type";

        /// <summary>The headings of the Parish List worksheet.</summary>
        public static readonly IReadOnlyList<string?> ParishListHeadings = ["Parish", "Main Parish (Of A Mission Parish)"];

        /// <summary>The rows of the Instructions worksheet.</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string?>> Instructions =
        [
            ["Instructions"],
            ["Fill one row per institution on the Institutions worksheet. Columns marked * are required. Do not change the headings."],
            ["Name: the full name; it must not be used by another institution of the diocese."],
            ["Type: a name from the Type List worksheet."],
            ["Owned By: Diocese or Independent Catholic. Institutions owned by a parish or a congregation are added by that parish or congregation."],
            ["Parish: the parish the institution is located in, exactly as on the Parish List worksheet (optional)."],
            ["Established On and Catholic Recognition On: dates as yyyy-MM-dd. Catholic Recognition On is required for an Independent Catholic institution."],
            ["Admin First Name, Admin Last Name, Admin Email: the first administrator of the institution (optional; when an e-mail is given both names are required)."],
            ["At most 1,000 rows. Rows with an error are not imported; rows with a warning (a similar name exists) are imported."]
        ];
    }
}
