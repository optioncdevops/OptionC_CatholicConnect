namespace CatholicConnect.ParishAcutis.Application.Contracts.Seminary
{
    /// <summary>
    /// Service contract of the Acutis Seminaries page of the ParishAcutis microservice (every seminary of every diocese and congregation, URD 1.3 and 7.1).
    /// Service Responsibility:
    /// - Answers every operation with a ResultArgs whose StatusCode and StatusMessage come from the catalogs; maps the procedure outcomes; logs failures.
    /// </summary>
    public interface ISeminaryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminaries of every owner.
        /// </summary>
        /// <remarks>
        /// Purpose: The Acutis Seminaries list (server-side paging, search, sort, owner type and status filters).
        /// Request Flow: SeminaryController.GetSeminaries() -> ISeminaryService.GetSeminaryListAsync() -> ISeminaryRepository.GetSeminaryListAsync().
        /// Validation Details: AcutisSeminaryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given (the validator owns the limits).
        /// Repository Interaction: Calls ISeminaryRepository.GetSeminaryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSeminaryListAsync(AcutisSeminaryQueryDTO query);

        /// <summary>
        /// Returns one seminary with its stages and ownership transfers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Seminary form and the seminary details.
        /// Request Flow: SeminaryController.GetSeminary() -> ISeminaryService.GetSeminaryByIdAsync() -> ISeminaryRepository.GetSeminaryByIdAsync().
        /// Validation Details: The request must carry a user; an identifier that is not positive answers BadRequest.
        /// Business Logic: A deleted or unknown seminary answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISeminaryRepository.GetSeminaryByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; BadRequest; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The seminary identifier.</param>
        /// <returns>ResultArgs containing the seminary.</returns>
        Task<ResultArgs> GetSeminaryByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Add, Edit and Transfer Ownership forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The owner, province, Located In Diocese, State and Country selects.
        /// Request Flow: SeminaryController.GetSeminaryOptions() -> ISeminaryService.GetSeminaryOptionsAsync() -> ISeminaryRepository.GetSeminaryOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls ISeminaryRepository.GetSeminaryOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetSeminaryOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary for the owner chosen on the form, with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Seminary form.
        /// Request Flow: SeminaryController.SaveSeminary() -> ISeminaryService.AddSeminaryAsync() -> ISeminaryRepository.AddSeminaryAsync().
        /// Validation Details: AcutisSeminaryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id, Conflict for a name or Administrator e-mail in use, UnprocessableEntity for stages that do not fit
        /// the type or an owner that is not valid.
        /// Repository Interaction: Calls ISeminaryRepository.AddSeminaryAsync().
        /// Response Details: Created with "Saved Successfully."; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The owner, the seminary and its Administrator.</param>
        /// <returns>ResultArgs with the outcome and the new id.</returns>
        Task<ResultArgs> AddSeminaryAsync(AcutisSeminaryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Edit Seminary form.
        /// Request Flow: SeminaryController.UpdateSeminary() -> ISeminaryService.UpdateSeminaryAsync() -> ISeminaryRepository.UpdateSeminaryAsync().
        /// Validation Details: AcutisSeminaryUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success, Conflict for a name in use, UnprocessableEntity for stages that do not fit, NotFound.
        /// Repository Interaction: Calls ISeminaryRepository.UpdateSeminaryAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSeminaryAsync(AcutisSeminaryUpdateDTO input);

        /// <summary>
        /// Activates or deactivates a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list.
        /// Request Flow: SeminaryController.SetSeminaryStatus() -> ISeminaryService.SetSeminaryStatusAsync() -> ISeminaryRepository.SetSeminaryStatusAsync().
        /// Validation Details: AcutisSeminaryStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success or NotFound.
        /// Repository Interaction: Calls ISeminaryRepository.SetSeminaryStatusAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetSeminaryStatusAsync(AcutisSeminaryStatusDTO input);

        /// <summary>
        /// Moves a seminary to a new owner and records the transfer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Transfer Ownership form.
        /// Request Flow: SeminaryController.TransferSeminaryOwnership() -> ISeminaryService.TransferSeminaryOwnershipAsync() -> ISeminaryRepository.TransferSeminaryOwnershipAsync().
        /// Validation Details: AcutisSeminaryTransferDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success, NotFound, Conflict when the owner does not change, UnprocessableEntity for an owner that is not valid.
        /// Repository Interaction: Calls ISeminaryRepository.TransferSeminaryOwnershipAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminary, the new owner, the reason and the effective date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> TransferSeminaryOwnershipAsync(AcutisSeminaryTransferDTO input);

        #endregion PUT Methods
    }
}
