namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The texts of the Import Staff workbook that are content, not messages: the column names used in the error list, the headings of the list worksheets and the instruction rows of the template.
    /// </summary>
    public static class StaffImportContent
    {
        /// <summary>The name of the staff code column in an error.</summary>
        public const string CodeColumnName = "Staff Id";

        /// <summary>The name of the first name column in an error.</summary>
        public const string FirstNameColumnName = "First Name";

        /// <summary>The name of the last name column in an error.</summary>
        public const string LastNameColumnName = "Last Name";

        /// <summary>The name of the gender column in an error.</summary>
        public const string GenderColumnName = "Gender";

        /// <summary>The name of the mobile number column in an error.</summary>
        public const string MobileColumnName = "Mobile Number";

        /// <summary>The name of the address line 1 column in an error.</summary>
        public const string AddressLine1ColumnName = "Address Line 1";

        /// <summary>The name of the address line 2 column in an error.</summary>
        public const string AddressLine2ColumnName = "Address Line 2";

        /// <summary>The name of the city column in an error.</summary>
        public const string CityColumnName = "City";

        /// <summary>The name of the state column in an error.</summary>
        public const string StateColumnName = "State";

        /// <summary>The name of the zip code column in an error.</summary>
        public const string ZipCodeColumnName = "Zip Code";

        /// <summary>The name of the country column in an error.</summary>
        public const string CountryColumnName = "Country";

        /// <summary>The name of the user name (login e-mail) column in an error.</summary>
        public const string UserNameColumnName = "User Name";

        /// <summary>The name of the role column in an error.</summary>
        public const string RoleColumnName = "Role";

        /// <summary>The name of the birth date column in an error.</summary>
        public const string BirthDateColumnName = "Birth Date";

        /// <summary>The name of the contact e-mail column in an error.</summary>
        public const string ContactEmailColumnName = "Contact Email";

        /// <summary>The name of the blood group column in an error.</summary>
        public const string BloodGroupColumnName = "Blood Group";

        /// <summary>The name of the parish column in an error.</summary>
        public const string ParishColumnName = "Parish";

        /// <summary>The name of the mission parish column in an error.</summary>
        public const string MissionParishColumnName = "Mission Parish";

        /// <summary>The text of the gender column for a man.</summary>
        public const string GenderMale = "Male";

        /// <summary>The text of the gender column for a woman.</summary>
        public const string GenderFemale = "Female";

        /// <summary>The heading of the list of roles in the template.</summary>
        public const string RoleListHeading = "Role";

        /// <summary>The heading of the list of blood groups in the template.</summary>
        public const string BloodGroupListHeading = "Blood Group";

        /// <summary>The heading of the list of parishes in the template.</summary>
        public const string ParishListHeading = "Parish";

        /// <summary>The headings of the list of mission parishes in the template.</summary>
        public static readonly IReadOnlyList<string> MissionParishListHeadings = ["Parish", "Mission Parish"];

        /// <summary>The heading of the list of countries in the template.</summary>
        public const string CountryListHeading = "Country";

        /// <summary>The headings of the list of states in the template.</summary>
        public static readonly IReadOnlyList<string> StateListHeadings = ["Country", "State"];

        /// <summary>Gets the instruction rows of the template (the first row is the title).</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string?>> Instructions =
        [
            ["How To Fill The Staff Worksheet"],
            ["Fill the first worksheet (Staff) and do not change its heading row. Each row below the headings is one staff member and the sign-in account of that person."],
            ["A heading marked with * is required: First Name *, Last Name *, Gender *, Mobile Number *, Address Line 1 *, City *, State *, Zip Code *, Country * and User Name *."],
            [$"Staff Id: needed only when your diocese types its ids by hand (General Settings, Id Format); at most {StaffLimits.CodeMaxLength} characters. When the diocese generates its ids, leave the column empty: any value is ignored and the ids follow the prefix of General Settings in row order."],
            [$"First Name and Last Name: at most {StaffLimits.NameMaxLength} characters. Gender: Male or Female."],
            ["Mobile Number: in the format (999) 999-9999."],
            [$"Address Line 1 and Address Line 2: at most {StaffLimits.AddressMaxLength} characters. City: at most {StaffLimits.CityMaxLength} characters. Zip Code: five digits, or five digits, a dash and four digits."],
            ["Country and State: type the names as written in the worksheets Country List and State List; the state must belong to the country."],
            [$"User Name: the e-mail the person signs in with, at most {StaffLimits.EmailMaxLength} characters; unique in the file and among all accounts."],
            ["Role: optional. Type a role of the worksheet Role List; when empty the person gets the Staff role."],
            [$"Birth Date: optional, an Excel date or text in the format {StaffImportLimits.DateFormat} (for example 1985-04-23), not in the future. Contact Email: optional, unique in the file and among the people of the diocese."],
            ["Blood Group: optional, as written in the worksheet Blood Group List."],
            ["Parish and Mission Parish: optional. Copy a line of the worksheet Parish List, for example 7: Holy Cross, or type the exact parish name; a mission parish must belong to the parish (worksheet Mission Parish List)."],
            ["There is no password column. On the last step you choose one default password for all the imported accounts; the people should change it when they first sign in. The file is read in memory and never stored."],
            [$"The file: an Excel workbook (.xlsx) of at most {StaffImportLimits.MaxFileBytes / (1024 * 1024)} MB with at most {StaffImportLimits.MaxDataRows} staff members. Empty rows are skipped."],
            ["First check the file with Validate Data; the staff are saved only when the file has no error, all of them or none."]
        ];
    }
}
