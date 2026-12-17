namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// The lists (nodes) of the Data Acquisition page. The values are the ids the procedure branches on (Diocese.usp_SupportData_Manage @SupportDataId) and never change.
    /// </summary>
    public enum SupportDataNode
    {
        /// <summary>The roles of the diocese (dbo.Role): the only editable list; the global roles are shown read only.</summary>
        UserRole = 1,

        /// <summary>The designations (dbo.Designation): a global list, read only.</summary>
        Designation = 2,

        /// <summary>The education levels (dbo.EducationLevel): a global list, read only.</summary>
        EducationLevel = 3,

        /// <summary>The programs of an education level (dbo.EducationProgram): a global list, read only.</summary>
        Program = 4,

        /// <summary>The office-bearer roles of the ministries (dbo.ManagementRole): a global list, read only.</summary>
        MinistriesRole = 5,

        /// <summary>The news categories (dbo.NewsCategory, script 158): editable like the roles; the system categories are shown read only (script 159).</summary>
        NewsCategory = 6,

        /// <summary>The event categories (dbo.ChurchEventCategory, script 161): editable like the news categories; the system categories are shown read only (script 162).</summary>
        EventCategory = 7,

        /// <summary>The newsletter publications (dbo.NewsletterPublication, script 163): editable like the news and event categories; the system publications are shown read only (script 164).</summary>
        NewsletterPublication = 8,

        /// <summary>The circular issuers (dbo.CircularIssuer, script 165): editable like the newsletter publications; the system issuers are shown read only (script 166).</summary>
        CircularIssuer = 9,

        /// <summary>The circular categories (dbo.CircularCategory, script 165): editable like the newsletter publications; the system categories are shown read only (script 166).</summary>
        CircularCategory = 10
    }

    /// <summary>
    /// Limits of the Data Acquisition page. The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class SupportDataLimits
    {
        /// <summary>The longest role name (nvarchar(50) of dbo.Role.Name).</summary>
        public const int RoleNameMaxLength = 50;

        /// <summary>The longest name of a general list of the diocese: a news or event category, a newsletter publication, a circular issuer or a circular category (nvarchar(100) of dbo.NewsCategory.Name, dbo.ChurchEventCategory.Name, dbo.NewsletterPublication.Name, dbo.CircularIssuer.Name and dbo.CircularCategory.Name).</summary>
        public const int GeneralListNameMaxLength = 100;

        /// <summary>The size of the @Name parameter of Diocese.usp_SupportData_Manage: the longest name of any list (GeneralListNameMaxLength; a role name is at most RoleNameMaxLength).</summary>
        public const int NameParameterLength = GeneralListNameMaxLength;
    }
}
