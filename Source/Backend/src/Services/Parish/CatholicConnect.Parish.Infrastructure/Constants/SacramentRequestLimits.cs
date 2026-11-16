namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the register requests (the columns of Parish.SacramentRequest, script 081).
    /// </summary>
    public static class SacramentRequestLimits
    {
        /// <summary>The longest reason of a request or note of a decision (nvarchar(500)).</summary>
        public const int TextMaxLength = 500;

        /// <summary>The highest register kind (5 funeral).</summary>
        public const byte KindMax = 5;

        /// <summary>The highest status (3 rejected).</summary>
        public const byte StatusMax = 3;
    }
}
