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
        MinistriesRole = 5
    }

    /// <summary>
    /// Limits of the Data Acquisition page. The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class SupportDataLimits
    {
        /// <summary>The longest role name (nvarchar(50) of dbo.Role.Name).</summary>
        public const int RoleNameMaxLength = 50;
    }
}
