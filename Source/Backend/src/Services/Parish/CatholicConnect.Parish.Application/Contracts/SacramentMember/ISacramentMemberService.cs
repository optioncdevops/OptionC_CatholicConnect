namespace CatholicConnect.Parish.Application.Contracts.SacramentMember
{
    /// <summary>
    /// The member picker of the sacramental register forms, shared by the register controllers (each action carries its register's feature right).
    /// </summary>
    public interface ISacramentMemberService
    {
        /// <summary>
        /// Returns one page of the live members of the parish.
        /// </summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> SearchMembersAsync(SacramentMemberQueryDTO query);

        /// <summary>
        /// Returns one live member of the parish with the baptism data, to prefill a register form.
        /// </summary>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        Task<ResultArgs> GetMemberAsync(int memberId);
    }
}
