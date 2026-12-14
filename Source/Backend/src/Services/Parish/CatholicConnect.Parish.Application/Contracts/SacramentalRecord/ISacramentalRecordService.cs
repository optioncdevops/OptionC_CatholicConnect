namespace CatholicConnect.Parish.Application.Contracts.SacramentalRecord
{
    /// <summary>
    /// Business logic of the Sacramental Records page of the Member Portal: the signed-in member's own register entries, or the whole family's for its head
    /// (owner decision F4), in every parish, read only.
    /// </summary>
    public interface ISacramentalRecordService
    {
        /// <summary>
        /// Returns the members whose records the signed-in member may see.
        /// </summary>
        /// <returns>ResultArgs containing the viewable members.</returns>
        Task<ResultArgs> GetViewableMembersAsync();

        /// <summary>
        /// Returns the register entries of the viewable members.
        /// </summary>
        /// <param name="query">The member filter.</param>
        /// <returns>ResultArgs containing the entries.</returns>
        Task<ResultArgs> GetRecordsAsync(SacramentalRecordQueryDTO query);

        /// <summary>
        /// Returns whether each member the signed-in member may see has received Baptism, First Communion, Confirmation and Marriage.
        /// </summary>
        /// <returns>ResultArgs containing the status per member.</returns>
        Task<ResultArgs> GetSacramentStatusAsync();
    }
}
