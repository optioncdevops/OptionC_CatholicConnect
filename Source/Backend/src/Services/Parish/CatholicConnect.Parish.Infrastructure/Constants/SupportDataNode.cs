namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The seven lists of the Data Acquisition screen, the value of SupportDataId (the legacy node ids of the tree). The values are passed to
    /// Parish.usp_SupportData_Manage and never change.
    /// </summary>
    public enum SupportDataNode
    {
        /// <summary>Song Category (Parish.SongCategory).</summary>
        SongCategory = 1,

        /// <summary>User Role: the parish's own roles (dbo.Role, role type 2, with the parish), shown with the read-only global roles.</summary>
        UserRole = 2,

        /// <summary>Study Level (Parish.StudyLevel).</summary>
        StudyLevel = 3,

        /// <summary>Program (Parish.Program); every program belongs to a study level.</summary>
        Program = 4,

        /// <summary>Occupation (Parish.Occupation).</summary>
        Occupation = 5,

        /// <summary>Blogs and Forums Category (Parish.PostCategory).</summary>
        PostCategory = 6,

        /// <summary>Blogs and Forums Tag (Parish.PostTag).</summary>
        PostTag = 7,

        /// <summary>Newsletter Category: the parish's own rows of dbo.NewsletterPublication, shown with the read-only system and diocese publications (script 702).</summary>
        NewsletterCategory = 8
    }

    /// <summary>
    /// Limits of the Data Acquisition forms. The lengths equal the column types of the lookup tables (script 058) and of dbo.Role; the validator is
    /// authoritative and the frontend schema mirrors these values.
    /// </summary>
    public static class SupportDataLimits
    {
        /// <summary>The longest role name (dbo.Role.Name nvarchar(50)); the legacy form allowed 25 for a parish role.</summary>
        public const int RoleNameMaxLength = 50;

        /// <summary>The longest name of a lookup row (nvarchar(100), the legacy limit of the form).</summary>
        public const int NameMaxLength = 100;
    }
}
