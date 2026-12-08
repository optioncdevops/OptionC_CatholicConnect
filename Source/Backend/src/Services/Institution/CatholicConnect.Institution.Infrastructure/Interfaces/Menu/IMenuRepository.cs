namespace CatholicConnect.Institution.Infrastructure.Interfaces.Menu
{
    /// <summary>
    /// Data access of the rights and the menu of the Institution portal (decision IN9).
    /// </summary>
    public interface IMenuRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the effective right of the account's row on one menu feature: the role's right, improved by the access the Admin gave a staff member.
        /// </summary>
        /// <param name="query">The institution, the account's row, its role and the feature.</param>
        /// <returns>1 Read/Write, 2 Read Only or 0 Deny.</returns>
        Task<int> GetAccessRightAsync(MenuQueryDTO query);

        /// <summary>
        /// Reads the menu of the account's row: the active features with Read/Write or Read Only, in sidebar order.
        /// </summary>
        /// <param name="query">The institution, the account's row and its role.</param>
        /// <returns>The menu entries.</returns>
        Task<List<MenuFeatureResult>> GetMenuAsync(MenuQueryDTO query);

        #endregion GET Methods
    }
}
