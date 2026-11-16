namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The texts of the Import Parish workbook that are content, not messages: the column names used in the error list, the headings of the list worksheets and the instruction rows
    /// of the template.
    /// </summary>
    public static class ParishImportContent
    {
        /// <summary>The name of the parish id column in an error.</summary>
        public const string CodeColumnName = "Parish Id";

        /// <summary>The name of the parish name column in an error.</summary>
        public const string NameColumnName = "Parish Name";

        /// <summary>The name of the patron column in an error.</summary>
        public const string PatronColumnName = "Patron";

        /// <summary>The name of the vicariate column in an error.</summary>
        public const string VicariateColumnName = "Vicariate Name";

        /// <summary>The name of the establishment date column in an error.</summary>
        public const string EstablishmentDateColumnName = "Establishment Date";

        /// <summary>The name of the pastor column in an error.</summary>
        public const string PastorColumnName = "Pastor";

        /// <summary>The name of the address line 1 column in an error.</summary>
        public const string AddressLine1ColumnName = "Address Line 1";

        /// <summary>The name of the address line 2 column in an error.</summary>
        public const string AddressLine2ColumnName = "Address Line 2";

        /// <summary>The name of the city column in an error.</summary>
        public const string CityColumnName = "City";

        /// <summary>The name of the state column in an error.</summary>
        public const string StateColumnName = "State";

        /// <summary>The name of the country column in an error.</summary>
        public const string CountryColumnName = "Country";

        /// <summary>The name of the zip code column in an error.</summary>
        public const string ZipCodeColumnName = "Zip Code";

        /// <summary>The name of the mobile number column in an error.</summary>
        public const string MobileColumnName = "Mobile Number";

        /// <summary>The name of the e-mail column in an error.</summary>
        public const string EmailColumnName = "Email";

        /// <summary>The name of the administrator first name column in an error.</summary>
        public const string AdminFirstNameColumnName = "Administrator First Name";

        /// <summary>The name of the administrator last name column in an error.</summary>
        public const string AdminLastNameColumnName = "Administrator Last Name";

        /// <summary>The name of the administrator e-mail column in an error.</summary>
        public const string AdminEmailColumnName = "Administrator Email";

        /// <summary>The name of the administrator password column in an error.</summary>
        public const string AdminPasswordColumnName = "Administrator Password";

        /// <summary>The heading of the list of vicariates in the template.</summary>
        public const string VicariateListHeading = "Vicariate";

        /// <summary>The heading of the list of pastors in the template.</summary>
        public const string PastorListHeading = "Pastor";

        /// <summary>The heading of the list of countries in the template.</summary>
        public const string CountryListHeading = "Country";

        /// <summary>Gets the headings of the list of states in the template.</summary>
        public static readonly IReadOnlyList<string> StateListHeadings = ["Country", "State"];

        /// <summary>Gets the instruction rows of the template (the first row is the title).</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string?>> Instructions =
        [
            ["How To Fill The Parish Worksheet"],
            ["Fill the first worksheet (Parish) and do not change its heading row. Each row below the headings is one parish and the login of its parish administrator."],
            ["A heading marked with * is required: Parish Name *, Patron *, Establishment Date * (a parish cannot be established in the future), Address Line 1 *, City *, State *, Country *, Zip Code *, Mobile Number *, Email * and the four Administrator columns."],
            [$"Parish Id: needed only when your diocese types its ids by hand (General Settings, Id Format); at most {ParishLimits.CodeMaxLength} characters. When the diocese generates its ids, leave the column empty: any value is ignored and the ids follow the prefix of General Settings in row order."],
            [$"Parish Name and Patron: at most {ParishLimits.NameMaxLength} characters."],
            ["Vicariate Name: optional. Copy a line of the worksheet Vicariate List, for example 4: Central Vicariate (the number before the colon is what counts), or type the exact vicariate name."],
            ["Pastor: optional. Copy a line of the worksheet Pastor List, for example 12: Mary Smith. Only an active pastor of the diocese who has no parish yet is accepted, and a pastor can lead one parish only. Associate and assistant pastors are set later, through Pastor Transfer."],
            [$"Establishment Date: an Excel date, or text in the format {ParishImportLimits.DateFormat} (for example 1998-04-23); it is also the start date of the parish."],
            ["Country and State: type the names as written in the worksheets Country List and State List; the state must belong to the country."],
            ["Zip Code: five digits, or five digits, a dash and four digits. Mobile Number: at least 10 digits."],
            [$"Email: at most {ParishLimits.TextMaxLength} characters; unique in the file and among the parishes and mission parishes."],
            [$"Administrator First Name and Last Name: letters, spaces, apostrophes, dots and hyphens, at most {ParishLimits.PersonNameMaxLength} characters. Administrator Email: the login of the parish portal; unique in the file and among all accounts."],
            [$"Administrator Password: {AuthenticationLimits.PasswordMinLength} to {AuthenticationLimits.PasswordMaxLength} characters with a lower-case letter, an upper-case letter, a digit and a special character. The file is read in memory and never stored, but it holds passwords: delete it as soon as the import is done."],
            [$"The file: an Excel workbook (.xlsx) of at most {ParishImportLimits.MaxFileBytes / (1024 * 1024)} MB with at most {ParishImportLimits.MaxDataRows} parishes. Empty rows are skipped."],
            ["First check the file with Validate Data; the parishes are saved only when the file has no error, all of them or none."]
        ];
    }
}
