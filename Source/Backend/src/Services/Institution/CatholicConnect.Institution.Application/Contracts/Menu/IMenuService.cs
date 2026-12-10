namespace CatholicConnect.Institution.Application.Contracts.Menu
{
    /// <summary>
    /// The menu of the Institution portal (decision IN9): the features the signed-in account may open in the institution of its token.
    /// </summary>
    public interface IMenuService
    {
        #region GET Methods

        /// <summary>
        /// Returns the menu of the signed-in account in the institution of its token.
        /// </summary>
        /// <returns>ResultArgs containing the list of MenuFeatureResult.</returns>
        Task<ResultArgs> GetMenuAsync();

        #endregion GET Methods
    }
}
