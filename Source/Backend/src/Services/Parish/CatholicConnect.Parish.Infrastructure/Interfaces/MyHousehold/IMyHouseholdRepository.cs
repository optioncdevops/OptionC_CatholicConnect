namespace CatholicConnect.Parish.Infrastructure.Interfaces.MyHousehold
{
    /// <summary>
    /// Repository contract of the household reads of the Member Portal (Parish.usp_MyHousehold_Manage, script 882) for the signed-in user.
    /// </summary>
    public interface IMyHouseholdRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the household of the signed-in member's family.
        /// </summary>
        /// <returns>The household, or null when the family is in no household.</returns>
        Task<MyHouseholdResult?> GetSummaryAsync();

        /// <summary>
        /// Reads whether the signed-in member is the Head of Household and, for the head, the families of the household and their members.
        /// </summary>
        /// <returns>The flag, the families and the members.</returns>
        Task<MyHouseholdFamiliesResult> GetFamiliesAsync();

        #endregion GET Methods
    }
}
