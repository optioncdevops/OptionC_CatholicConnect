namespace CatholicConnect.Parish.Infrastructure.Interfaces.SacramentalRecord
{
    /// <summary>
    /// Data access of the Sacramental Records page of the Member Portal: the register entries the signed-in member may see.
    /// </summary>
    public interface ISacramentalRecordRepository
    {
        /// <summary>
        /// Reads the members whose records the signed-in member may see: the member, or the whole family for its head.
        /// </summary>
        /// <returns>The viewable members, the signed-in member first; empty when the account is not linked to a member.</returns>
        Task<List<SacramentalRecordMemberResult>> GetViewableMembersAsync();

        /// <summary>
        /// Reads the register entries of the viewable members, in every parish.
        /// </summary>
        /// <param name="query">The member filter.</param>
        /// <returns>The entries, oldest first.</returns>
        Task<List<SacramentalRecordResult>> GetRecordsAsync(SacramentalRecordQueryDTO query);

        /// <summary>
        /// Reads whether each viewable member has received Baptism, First Communion, Confirmation and Marriage.
        /// </summary>
        /// <returns>The status per viewable member, the signed-in member first.</returns>
        Task<List<SacramentStatusResult>> GetSacramentStatusAsync();
    }
}
