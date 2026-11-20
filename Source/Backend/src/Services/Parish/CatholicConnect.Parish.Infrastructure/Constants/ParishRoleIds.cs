namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Role ids of dbo.Role that the Parish service treats in a special way. The values are stored and never change.
    /// </summary>
    public static class ParishRoleIds
    {
        /// <summary>
        /// The role of a parishioner with sign-in (dbo.Role 10, owner decision O6): sees the own family's register entries and the own mass
        /// requests only, never decides a request and may not search the people of the parish.
        /// </summary>
        public const int Member = 10;
    }
}
