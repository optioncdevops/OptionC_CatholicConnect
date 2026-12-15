namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// Field limits and sort columns of the Job Roles page (decision IN32, Institutions phase IN3). The lengths equal Institution.JobRole (script 621) and the parameters of
    /// Institution.usp_JobRole_Manage (script 825); the validator and the repository read them and the frontend validator mirrors them.
    /// </summary>
    public static class JobRoleLimits
    {
        /// <summary>Institution.JobRole.Name.</summary>
        public const int NameMaxLength = 100;

        /// <summary>The highest display order the page accepts.</summary>
        public const int DisplayOrderMax = 9999;

        /// <summary>The list sort column of the name.</summary>
        public const string SortByName = "name";

        /// <summary>The list sort column of the category.</summary>
        public const string SortByCategory = "category";

        /// <summary>The list sort column of the display order (the default).</summary>
        public const string SortByDisplayOrder = "displayOrder";

        /// <summary>The list sort column of the status.</summary>
        public const string SortByStatus = "status";
    }

    /// <summary>
    /// The Result of the writes of Institution.usp_JobRole_Manage (ActionIds 1 to 3; a positive insert result is the new identifier). Fixed by the procedure (script 825).
    /// </summary>
    public enum JobRoleOutcome
    {
        /// <summary>The category Head was asked for a role that more than one person currently holds (-8, script 927).</summary>
        HeadRoleShared = -8,

        /// <summary>The role is held by a current staff row or an open congregation assignment: deactivate it instead (-7).</summary>
        InUse = -7,

        /// <summary>The category is unknown or inactive (-3).</summary>
        CategoryInvalid = -3,

        /// <summary>Another live role of the institution has the name (-2).</summary>
        NameExists = -2,

        /// <summary>The role (or the institution) was not found (0).</summary>
        NotFound = 0,

        /// <summary>Done (1, for an update or a delete).</summary>
        Done = 1
    }
}
