namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the roles of an organisation (script 161), shared by the validators and the repository; the length equals the column Event.Role.RoleName (nvarchar(50)).
    /// The frontend validator mirrors these values.
    /// </summary>
    public static class RoleLimits
    {
        /// <summary>The longest role name (Event.Role.RoleName).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The characters a role name may hold: letters, digits, spaces, apostrophes, hyphens, dots, ampersands and parentheses.</summary>
        public const string NamePattern = @"^[\p{L}\p{N} '\-.&()]+$";
    }
}
