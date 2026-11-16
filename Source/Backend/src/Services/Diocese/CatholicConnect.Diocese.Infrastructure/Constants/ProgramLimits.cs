namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the program form: the column sizes of Diocese.Program and the rules of the legacy form. The validators use them; the frontend mirrors them.
    /// </summary>
    public static class ProgramLimits
    {
        /// <summary>The longest program name (Diocese.Program.Name; the legacy form checked 50 and the input allowed 100).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest vision, mission or description.</summary>
        public const int TextMaxLength = 500;

        /// <summary>The first program status: Pending.</summary>
        public const int StatusMin = 1;

        /// <summary>The last program status: Completed (1 Pending, 2 In Progress, 3 Completed).</summary>
        public const int StatusMax = 3;
    }
}
