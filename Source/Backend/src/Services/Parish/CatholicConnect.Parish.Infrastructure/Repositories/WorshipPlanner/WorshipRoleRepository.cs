namespace CatholicConnect.Parish.Infrastructure.Repositories.WorshipPlanner
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IWorshipRoleRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_WorshipRole_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class WorshipRoleRepository(IDapperHandler dapperHandler, UserContextData userContext): IWorshipRoleRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the worship roles of the signed-in user's parish with their usage.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Roles grid of the Teams and Roles page.
        /// Request Flow: IWorshipRoleService.GetRolesAsync() -> IWorshipRoleRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live roles of the parish by name, with InUse (a handful, unpaged).
        /// Repository Interaction: Runs StoredProcedure.WorshipRoleManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The roles.
        /// </remarks>
        /// <returns>The roles.</returns>
        public async Task<List<WorshipRoleResult>> GetListAsync()
        {
            var roles = await dapperHandler.QueryAsync<WorshipRoleResult>(StoredProcedure.WorshipRoleManage, Scope(DefaultNumber.Five), CommandType.StoredProcedure);
            return [.. roles];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds (Id 0) or renames a worship role of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the role dialog.
        /// Request Flow: IWorshipRoleService.SaveRoleAsync() -> IWorshipRoleRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Id 0 inserts (CreatedBy), a positive id renames (UpdatedBy); the name is unique in the parish (T-1 fixed).
        /// Repository Interaction: Runs StoredProcedure.WorshipRoleManage with ActionId DefaultNumber.One (insert) or DefaultNumber.Two (update) through
        /// IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier of an add, or a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> SaveAsync(WorshipRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(input.Id > 0 ? DefaultNumber.Two : DefaultNumber.One);
            parameters.Add(Params.Common.Id, input.Id > 0 ? input.Id : null, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: WorshipPlannerLimits.RoleNameMaxLength);
            parameters.Add(input.Id > 0 ? Params.Common.UpdatedBy : Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipRoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a worship role of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Roles grid.
        /// Request Flow: IWorshipRoleService.DeleteRoleAsync() -> IWorshipRoleRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; refused while a member of a live team uses the role.
        /// Repository Interaction: Runs StoredProcedure.WorshipRoleManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipRoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
