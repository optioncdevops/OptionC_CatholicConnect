namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the programs (the columns of Parish.ParishProgram, script 084).
    /// </summary>
    public static class ParishProgramLimits
    {
        /// <summary>The longest name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest vision, mission or description (nvarchar(500)).</summary>
        public const int TextMaxLength = 500;
    }

    /// <summary>
    /// The status of a program (Parish.ParishProgram.Status, the legacy values).
    /// </summary>
    public static class ParishProgramStatus
    {
        /// <summary>A program that has not started.</summary>
        public const byte Pending = 1;

        /// <summary>A program under way.</summary>
        public const byte InProgress = 2;

        /// <summary>A finished program.</summary>
        public const byte Completed = 3;
    }
}
