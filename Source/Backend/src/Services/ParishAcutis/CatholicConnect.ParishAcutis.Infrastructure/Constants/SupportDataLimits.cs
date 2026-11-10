namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Data Acquisition forms. The lengths equal the column types of dbo.Role, dbo.Country and dbo.State (scripts 002 and 004); the
    /// validator is authoritative and the frontend schema mirrors these values.
    /// </summary>
    public static class SupportDataLimits
    {
        /// <summary>The longest role name (dbo.Role.Name nvarchar(50)); the legacy form allowed 100 and the column silently refused more.</summary>
        public const int RoleNameMaxLength = 50;

        /// <summary>The longest country name (dbo.Country.Name nvarchar(60)).</summary>
        public const int CountryNameMaxLength = 60;

        /// <summary>The longest state name (dbo.State.Name nvarchar(60)).</summary>
        public const int StateNameMaxLength = 60;

        /// <summary>The length of the @Name procedure parameter: the longest of the three columns (the validator applies the limit of the node).</summary>
        public const int NameParameterLength = 60;
    }
}
