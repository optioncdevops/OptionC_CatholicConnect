namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the User Rights screen. The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class UserRightLimits
    {
        /// <summary>The highest access right value: 0 Deny, 1 Read/Write, 2 Read Only (Diocese.ModuleRight.AccessRight).</summary>
        public const int MaxAccessRight = 2;

        /// <summary>The most rights one save can carry (the Diocese menu has far fewer features; the cap stops an oversized body).</summary>
        public const int MaxRights = 200;
    }
}
