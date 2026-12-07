namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.OwnerSeminary
{
    /// <summary>
    /// Data access of the Seminaries page of the Diocese and Congregation portals (Seminary.usp_OwnerSeminary_Manage, script 625). The owner is always the caller's diocese or congregation,
    /// read from UserContextData.
    /// </summary>
    public interface IOwnerSeminaryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the caller's seminaries (and, for a diocese, those standing in it).
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminaries list.
        /// Request Flow: OwnerSeminaryService.GetListAsync() -> IOwnerSeminaryRepository.GetListAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryQueryDTOValidator ran before the action.
        /// Business Logic: Paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.OwnerSeminaryManage, ActionId DefaultNumber.Five.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<OwnerSeminaryListResult>> GetListAsync(OwnerSeminaryQueryDTO query);

        /// <summary>
        /// Reads one seminary the caller owns or that stands in the caller's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Seminary form and the seminary details.
        /// Request Flow: OwnerSeminaryService.GetByIdAsync() -> IOwnerSeminaryRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Owner scope in SQL Server; the stages come from the second result set.
        /// Repository Interaction: StoredProcedure.OwnerSeminaryManage, ActionId DefaultNumber.Four.
        /// Response Details: The seminary, or null.
        /// </remarks>
        /// <param name="id">The seminary.</param>
        /// <returns>The seminary, or null when the caller may not see it.</returns>
        Task<OwnerSeminaryResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the Add and Edit Seminary form: dioceses, states and countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Located In Diocese, State and Country selects.
        /// Request Flow: OwnerSeminaryService.GetOptionsAsync() -> IOwnerSeminaryRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read only, by name.
        /// Repository Interaction: StoredProcedure.OwnerSeminaryManage, ActionId DefaultNumber.Six.
        /// Response Details: The three lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<OwnerSeminaryOptionsResult> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Seminary.
        /// Request Flow: OwnerSeminaryService.AddAsync() -> IOwnerSeminaryRepository.AddAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryDTOValidator ran before the action.
        /// Business Logic: One transaction in SQL Server (seminary, stages, settings, year levels, Administrator account and staff row); the password is encrypted there.
        /// Repository Interaction: StoredProcedure.OwnerSeminaryManage, ActionId DefaultNumber.One.
        /// Response Details: The new id, or an OwnerSeminaryLimits result code (negative).
        /// </remarks>
        /// <param name="input">The seminary and its Administrator.</param>
        /// <returns>The new id or a negative result code.</returns>
        Task<int> AddAsync(OwnerSeminaryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Seminary.
        /// Request Flow: OwnerSeminaryService.UpdateAsync() -> IOwnerSeminaryRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryUpdateDTOValidator ran before the action.
        /// Business Logic: Owner scope in SQL Server; the stages are replaced.
        /// Repository Interaction: StoredProcedure.OwnerSeminaryManage, ActionId DefaultNumber.Two.
        /// Response Details: 1, or an OwnerSeminaryLimits result code (negative).
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> UpdateAsync(OwnerSeminaryUpdateDTO input);

        /// <summary>
        /// Activates or deactivates a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list.
        /// Request Flow: OwnerSeminaryService.SetStatusAsync() -> IOwnerSeminaryRepository.SetStatusAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryStatusDTOValidator ran before the action.
        /// Business Logic: Owner scope in SQL Server.
        /// Repository Interaction: StoredProcedure.OwnerSeminaryManage, ActionId DefaultNumber.Three.
        /// Response Details: 1, or OwnerSeminaryLimits.ResultNotFound.
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>1 or OwnerSeminaryLimits.ResultNotFound.</returns>
        Task<int> SetStatusAsync(OwnerSeminaryStatusDTO input);

        #endregion PUT Methods
    }
}
