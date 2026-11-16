namespace CatholicConnect.Diocese.Infrastructure.Repositories.AssociationProcess
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAssociationProcessRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_AssociationProcess_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class AssociationProcessRepository(IDapperHandler dapperHandler, UserContextData userContext): IAssociationProcessRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the processes of an association of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the process tab of an association.
        /// Request Flow: IAssociationProcessService.GetProcessesAsync() -> IAssociationProcessRepository.GetProcessesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so the processes of an association of another diocese are not returned.
        /// Repository Interaction: Runs StoredProcedure.AssociationProcessManage with ActionId DefaultNumber.Four (list) through IDapperHandler.QueryAsync.
        /// Response Details: The processes, the active one first; empty when the association is not found.
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <returns>The processes.</returns>
        public async Task<List<AssociationProcessResult>> GetProcessesAsync(int associationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.MinistryId, associationId, DbType.Int32);
            var processes = await dapperHandler.QueryAsync<AssociationProcessResult>(StoredProcedure.AssociationProcessManage, parameters, CommandType.StoredProcedure);
            return [.. processes];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a process to an association.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add process form.
        /// Request Flow: IAssociationProcessService.AddProcessAsync() -> IAssociationProcessRepository.AddProcessAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CreatedBy; a new process is inactive.
        /// Repository Interaction: Runs StoredProcedure.AssociationProcessManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id, or an AssociationProcessSaveStatus code.
        /// </remarks>
        /// <param name="input">The values of the new process.</param>
        /// <returns>The new id or a negative code.</returns>
        public async Task<int> AddProcessAsync(AssociationProcessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.MinistryId, input.AssociationId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: MinistryLimits.ProcessTitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: MinistryLimits.ProcessDescriptionMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AssociationProcessManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the title and the description of a process.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit process form.
        /// Request Flow: IAssociationProcessService.UpdateProcessAsync() -> IAssociationProcessRepository.UpdateProcessAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.AssociationProcessManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: An AssociationProcessSaveStatus code.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The code.</returns>
        public async Task<int> UpdateProcessAsync(AssociationProcessUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.MinistryId, input.AssociationId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: MinistryLimits.ProcessTitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: MinistryLimits.ProcessDescriptionMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AssociationProcessManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        /// <summary>
        /// Makes one process the active one of its association (the others are switched off), or switches it off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active / In Active button of a process.
        /// Request Flow: IAssociationProcessService.ActivateProcessAsync() / DeactivateProcessAsync() -> IAssociationProcessRepository.SetActiveAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Activating runs in one transaction so exactly one process is active; deactivating leaves the association with none.
        /// Repository Interaction: Runs StoredProcedure.AssociationProcessManage with ActionId DefaultNumber.Five (activate) or DefaultNumber.Six (deactivate) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: An AssociationProcessSaveStatus code (Done or NotFound).
        /// </remarks>
        /// <param name="input">The association and the process.</param>
        /// <param name="active">True to activate the process, false to switch it off.</param>
        /// <returns>The code.</returns>
        public async Task<int> SetActiveAsync(AssociationProcessSwitchDTO input, bool active)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, active ? (int)DefaultNumber.Five : (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.MinistryId, input.AssociationId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AssociationProcessManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a process that is not the active one (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a process card.
        /// Request Flow: IAssociationProcessService.DeleteProcessAsync() -> IAssociationProcessRepository.DeleteProcessAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the active process is refused.
        /// Repository Interaction: Runs StoredProcedure.AssociationProcessManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: An AssociationProcessSaveStatus code.
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <param name="id">The process identifier.</param>
        /// <returns>The code.</returns>
        public async Task<int> DeleteProcessAsync(int associationId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.MinistryId, associationId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AssociationProcessManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion DELETE Methods
    }
}
