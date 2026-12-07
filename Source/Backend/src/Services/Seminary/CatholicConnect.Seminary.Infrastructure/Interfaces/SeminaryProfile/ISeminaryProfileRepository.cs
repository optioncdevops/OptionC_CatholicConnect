namespace CatholicConnect.Seminary.Infrastructure.Interfaces.SeminaryProfile
{
    /// <summary>
    /// Data access of Administration > Seminary Profile (Seminary.usp_SeminaryProfile_Manage, script 628). The seminary and the caller always come from UserContextData.
    /// </summary>
    public interface ISeminaryProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the entered seminary with its stages.
        /// </summary>
        /// <remarks>
        /// Purpose: Seminary Profile.
        /// Request Flow: SeminaryProfileService.GetAsync() -> ISeminaryProfileRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary of the token.
        /// Repository Interaction: StoredProcedure.SeminaryProfileManage, ActionId DefaultNumber.One.
        /// Response Details: The seminary, or null.
        /// </remarks>
        /// <returns>The seminary, or null.</returns>
        Task<SeminaryProfileResult?> GetAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Seminary Profile > Save.
        /// Request Flow: SeminaryProfileService.UpdateAsync() -> ISeminaryProfileRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: SeminaryProfileDTOValidator ran before the action.
        /// Business Logic: In SQL Server: the name is unique among active seminaries, the stages fit the type, the current academic year is created when missing.
        /// Repository Interaction: StoredProcedure.SeminaryProfileManage, ActionId DefaultNumber.Two.
        /// Response Details: 1, or a SetupLimits result code.
        /// </remarks>
        /// <param name="input">The details.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> UpdateAsync(SeminaryProfileDTO input);

        #endregion PUT Methods
    }
}
