namespace CatholicConnect.Diocese.Application.Contracts.AssociationProcess
{
    /// <summary>
    /// Service contract for the process tracking of an association in the Diocese microservice.
    /// Service Responsibility:
    /// - Declares the business operations AssociationProcessController calls; every operation is limited to the signed-in user's diocese.
    /// </summary>
    public interface IAssociationProcessService
    {
        #region GET Methods

        /// <summary>
        /// Returns the processes of an association.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the process tab of an association.
        /// Request Flow: Controller GET -> IAssociationProcessService.GetProcessesAsync() -> IAssociationProcessRepository.GetProcessesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The active process comes first; an association of another diocese gives an empty list.
        /// Repository Interaction: Calls IAssociationProcessRepository.GetProcessesAsync().
        /// Response Details: Success with the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <returns>ResultArgs containing the processes.</returns>
        Task<ResultArgs> GetProcessesAsync(int associationId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a process to an association.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add process form.
        /// Request Flow: Controller POST -> IAssociationProcessService.AddProcessAsync() -> IAssociationProcessRepository.AddProcessAsync().
        /// Validation Details: AssociationProcessDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created); a duplicate title is Conflict; an unknown association is NotFound.
        /// Repository Interaction: Calls IAssociationProcessRepository.AddProcessAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new process.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddProcessAsync(AssociationProcessDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the title and the description of a process.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit process form.
        /// Request Flow: Controller PUT -> IAssociationProcessService.UpdateProcessAsync() -> IAssociationProcessRepository.UpdateProcessAsync().
        /// Validation Details: AssociationProcessUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate title is Conflict.
        /// Repository Interaction: Calls IAssociationProcessRepository.UpdateProcessAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateProcessAsync(AssociationProcessUpdateDTO input);

        /// <summary>
        /// Makes a process the active one of its association.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active button of a process.
        /// Request Flow: Controller PUT -> IAssociationProcessService.ActivateProcessAsync() -> IAssociationProcessRepository.SetActiveAsync().
        /// Validation Details: AssociationProcessSwitchDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The other processes of the association are switched off in the same transaction.
        /// Repository Interaction: Calls IAssociationProcessRepository.SetActiveAsync() with active true.
        /// Response Details: Success with "Activated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The association and the process.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ActivateProcessAsync(AssociationProcessSwitchDTO input);

        /// <summary>
        /// Switches a process off, leaving the association with no active process.
        /// </summary>
        /// <remarks>
        /// Purpose: The In Active button of a process.
        /// Request Flow: Controller PUT -> IAssociationProcessService.DeactivateProcessAsync() -> IAssociationProcessRepository.SetActiveAsync().
        /// Validation Details: AssociationProcessSwitchDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the scope check.
        /// Repository Interaction: Calls IAssociationProcessRepository.SetActiveAsync() with active false.
        /// Response Details: Success with "Deactivated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The association and the process.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeactivateProcessAsync(AssociationProcessSwitchDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a process that is not the active one.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a process card.
        /// Request Flow: Controller DELETE -> IAssociationProcessService.DeleteProcessAsync() -> IAssociationProcessRepository.DeleteProcessAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; the active process is refused; NotFound is "No Record Found.".
        /// Repository Interaction: Calls IAssociationProcessRepository.DeleteProcessAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <param name="id">The process identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteProcessAsync(int associationId, int id);

        #endregion DELETE Methods
    }
}
