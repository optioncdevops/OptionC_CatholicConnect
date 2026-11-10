namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the User Rights screen. The validator is authoritative and the frontend schema mirrors these values.
    /// </summary>
    public static class UserRightLimits
    {
        /// <summary>The most rights one save can carry: more than the 43 features of the largest portal menu, with room to grow.</summary>
        public const int MaxRights = 200;

        /// <summary>The largest AccessRight value (2 Read Only); 0 is Deny and 1 is Read/Write.</summary>
        public const int MaxAccessRight = 2;
    }
}
