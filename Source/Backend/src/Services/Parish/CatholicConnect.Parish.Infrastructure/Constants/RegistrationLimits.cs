namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the online registration (the columns of Parish.Registration, script 082).
    /// </summary>
    public static class RegistrationLimits
    {
        /// <summary>The longest reason of a rejection (nvarchar(500)).</summary>
        public const int ReasonMaxLength = 500;

        /// <summary>The highest kind (2 a member).</summary>
        public const byte KindMax = 2;

        /// <summary>The highest status (3 rejected).</summary>
        public const byte StatusMax = 3;
    }
}
