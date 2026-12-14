namespace CatholicConnect.Parish.Application.Contracts.MyHousehold
{
    /// <summary>
    /// Service contract of the household information of the Member Portal (script 882): every member sees the household of the own family on the Family Profile;
    /// the Head of Household also sees the families of the household and their members on My Household. Read only.
    /// </summary>
    public interface IMyHouseholdService
    {
        #region GET Methods

        /// <summary>
        /// Returns the household of the signed-in member's family.
        /// </summary>
        /// <returns>ResultArgs containing the household, or no data when the family is in no household.</returns>
        Task<ResultArgs> GetMyHouseholdAsync();

        /// <summary>
        /// Returns the families of the household and their members, for the Head of Household only.
        /// </summary>
        /// <returns>ResultArgs containing the families and the members, or Forbidden for a member who is not the head.</returns>
        Task<ResultArgs> GetMyHouseholdFamiliesAsync();

        #endregion GET Methods
    }
}
