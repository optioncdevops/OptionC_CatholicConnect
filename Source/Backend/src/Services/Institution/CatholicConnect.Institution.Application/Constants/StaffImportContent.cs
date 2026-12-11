namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// Texts of the Import Staff template (decision IN28): the headings of the list worksheet and the instructions. Content, not messages.
    /// </summary>
    public static class StaffImportContent
    {
        /// <summary>The headings of the Job Role List worksheet.</summary>
        public static readonly IReadOnlyList<string?> JobRoleListHeadings = ["Role", "Category"];

        /// <summary>The rows of the Instructions worksheet.</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string?>> Instructions =
        [
            ["Instructions"],
            ["Fill one row per staff person on the Staff worksheet. Columns marked * are required. Do not change the headings."],
            ["First Name and Last Name: the person's names (at most 100 characters each)."],
            ["Email: needed when the person may sign in; one e-mail is one account."],
            ["Role: a name from the Job Role List worksheet (the active job roles of the institution)."],
            ["Date From: the first day in the role, as yyyy-MM-dd."],
            ["Can Sign In: Yes or No (empty is No). Only the Institution Admin may import rows with Yes; each such person gets an invitation after the import."],
            ["At most 1,000 rows. Rows with an error are not imported. A person who already holds the role here is refused on the row."]
        ];
    }
}
