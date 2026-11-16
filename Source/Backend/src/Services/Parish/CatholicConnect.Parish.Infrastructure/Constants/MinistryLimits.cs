namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the councils, associations and communities (the columns of Parish.Ministry and Parish.MinistryMember, script 083).
    /// </summary>
    public static class MinistryLimits
    {
        /// <summary>The longest name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest vision, mission or description (nvarchar(500)).</summary>
        public const int TextMaxLength = 500;
    }

    /// <summary>
    /// The status of a member of a ministry (Parish.MinistryMember.Status, the legacy values).
    /// </summary>
    public static class MinistryMemberStatus
    {
        /// <summary>An active member.</summary>
        public const byte Active = 1;

        /// <summary>An inactive member.</summary>
        public const byte Inactive = 2;

        /// <summary>A member who left; the exit date is set.</summary>
        public const byte Exit = 3;
    }
}
