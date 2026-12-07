namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Seminary
{
    /// <summary>
    /// Repository interface of the Acutis Seminaries page of the ParishAcutis microservice (every seminary of every owner, URD 1.3 and 7.1).
    /// Repository Responsibility:
    /// - Declares the Seminary.usp_AcutisSeminary_Manage calls used by SeminaryService; only Result DTOs and procedure outcomes leave this layer.
    /// </summary>
    public interface ISeminaryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the seminaries of every owner.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Acutis Seminaries list.
        /// Request Flow: ISeminaryService.GetSeminaryListAsync() -> ISeminaryRepository.GetSeminaryListAsync() -> SQL Server.
        /// Validation Details: None; AcutisSeminaryQueryDTOValidator ran before the action.
        /// Business Logic: Passes paging, search, sort and the owner type and status filters as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of AcutisSeminaryListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<AcutisSeminaryListResult>> GetSeminaryListAsync(AcutisSeminaryQueryDTO query);

        /// <summary>
        /// Reads one seminary with its stages and its ownership transfers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Seminary form and the seminary details.
        /// Request Flow: ISeminaryService.GetSeminaryByIdAsync() -> ISeminaryRepository.GetSeminaryByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted or unknown seminary gives null.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Two (get) through IDapperHandler.QueryMultipleAsync (three result sets).
        /// Response Details: The seminary with its stage ids and transfers, or null.
        /// </remarks>
        /// <param name="id">The seminary identifier.</param>
        /// <returns>The seminary or null.</returns>
        Task<AcutisSeminaryResult?> GetSeminaryByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the Add, Edit and Transfer Ownership forms.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the owner, province, Located In Diocese, State and Country selects.
        /// Request Flow: ISeminaryService.GetSeminaryOptionsAsync() -> ISeminaryRepository.GetSeminaryOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read only, by name.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Seven (options) through IDapperHandler.QueryMultipleAsync (five result sets).
        /// Response Details: The five lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<AcutisSeminaryOptionsResult> GetSeminaryOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary for the owner chosen on the form, with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Seminary form.
        /// Request Flow: ISeminaryService.AddSeminaryAsync() -> ISeminaryRepository.AddSeminaryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId (CreatedBy); the procedure checks the owner, the name, the Administrator e-mail and the stages.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Three (add) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative AcutisSeminaryLimits result code.
        /// </remarks>
        /// <param name="input">The owner, the seminary and its Administrator.</param>
        /// <returns>The new identifier or a negative result code.</returns>
        Task<int> AddSeminaryAsync(AcutisSeminaryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details and stages of a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Edit Seminary form.
        /// Request Flow: ISeminaryService.UpdateSeminaryAsync() -> ISeminaryRepository.UpdateSeminaryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryUpdateDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId (UpdatedBy); owner, Administrator and status are unchanged.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Four (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative AcutisSeminaryLimits result code.
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> UpdateSeminaryAsync(AcutisSeminaryUpdateDTO input);

        /// <summary>
        /// Activates or deactivates a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list.
        /// Request Flow: ISeminaryService.SetSeminaryStatusAsync() -> ISeminaryRepository.SetSeminaryStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryStatusDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId (UpdatedBy).
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Five (set status) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or AcutisSeminaryLimits.ResultNotFound.
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> SetSeminaryStatusAsync(AcutisSeminaryStatusDTO input);

        /// <summary>
        /// Moves a seminary to a new owner and records the transfer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Transfer Ownership form.
        /// Request Flow: ISeminaryService.TransferSeminaryOwnershipAsync() -> ISeminaryRepository.TransferSeminaryOwnershipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryTransferDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId (CreatedBy of the transfer, UpdatedBy of the seminary); the procedure writes both in one transaction.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Six (transfer) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative AcutisSeminaryLimits result code.
        /// </remarks>
        /// <param name="input">The seminary, the new owner, the reason and the effective date.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> TransferSeminaryOwnershipAsync(AcutisSeminaryTransferDTO input);

        #endregion PUT Methods
    }
}
