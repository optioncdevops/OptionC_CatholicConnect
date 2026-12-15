namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// The user-facing messages of the Job Roles page (decision IN32, Institutions phase IN3): the service answers and the validator messages. Title Case, ending with a period.
    /// </summary>
    public static class JobRoleMessages
    {
        /// <summary>Another live role of the institution has the name.</summary>
        public const string NameExists = "A Job Role With This Name Already Exists.";

        /// <summary>The category is unknown or inactive.</summary>
        public const string CategoryInvalid = "Select A Valid Category.";

        /// <summary>The role is held by current staff: it can only be deactivated.</summary>
        public const string InUse = "This Job Role Is Held By Current Staff. Deactivate It Instead.";

        /// <summary>The category Head for a role more than one person holds now (one current holder per Head role).</summary>
        public const string HeadRoleShared = "More Than One Person Holds This Role Now. End All But One Before Making It A Head Role.";

        /// <summary>Validation: the role identifier is not positive.</summary>
        public const string JobRoleRequired = "Job Role Is Required.";

        /// <summary>Validation: the name is missing.</summary>
        public const string NameRequired = "Name Is Required.";

        /// <summary>Validation: the name is too long.</summary>
        public const string NameTooLong = "Name Must Be At Most 100 Characters.";

        /// <summary>Validation: the category is missing.</summary>
        public const string CategoryRequired = "Category Is Required.";

        /// <summary>Validation: the display order is out of range.</summary>
        public const string DisplayOrderInvalid = "Display Order Must Be Between 0 And 9999.";
    }

    /// <summary>
    /// Log templates of the Job Roles page. Identifiers only.
    /// </summary>
    public static class JobRoleLogMessages
    {
        /// <summary>An exception while reading job roles or categories.</summary>
        public const string GetJobRolesFailed = "Error while reading the job roles of institution {InstitutionId}";

        /// <summary>An exception while saving a job role.</summary>
        public const string SaveJobRoleFailed = "Error while saving job role {JobRoleId} of institution {InstitutionId} by user {UserId}";

        /// <summary>An exception while deleting a job role.</summary>
        public const string DeleteJobRoleFailed = "Error while deleting job role {JobRoleId} of institution {InstitutionId} by user {UserId}";
    }
}
