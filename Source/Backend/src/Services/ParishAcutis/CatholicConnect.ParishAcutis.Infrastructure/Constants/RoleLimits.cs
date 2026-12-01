namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Role Details form. The length equals the column type of ParishAcutis.Role (script 051); the validator is authoritative and the frontend schema mirrors it.
    /// </summary>
    public static class RoleLimits
    {
        /// <summary>The longest role name (ParishAcutis.Role.Name nvarchar(50)).</summary>
        public const int NameMaxLength = 50;
    }
}
