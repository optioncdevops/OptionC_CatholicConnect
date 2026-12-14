namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Role ids of dbo.Role that the Parish service treats in a special way. The values are stored and never change.
    /// </summary>
    public static class ParishRoleIds
    {
        /// <summary>
        /// The parish Admin (dbo.Role 1): with the Pastor, the only role that may change the Document Library (decision D1).
        /// </summary>
        public const int Admin = 1;

        /// <summary>
        /// The Pastor (dbo.Role 6): with the Admin, the only role that may change the Document Library (decision D1).
        /// </summary>
        public const int Pastor = 6;

        /// <summary>
        /// The role of a parishioner with sign-in (dbo.Role 10, owner decision O6): sees the own family's register entries and the own mass
        /// requests only, never decides a request and may not search the people of the parish.
        /// </summary>
        public const int Member = 10;
    }
}
