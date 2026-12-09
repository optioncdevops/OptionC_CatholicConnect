namespace CatholicConnect.DPCommon.Infrastructure.Repositories.Institution
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionParishRepository for the DPCommon library (the supporting parishes of an institution, decision IN12).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_InstitutionParish_Manage through IDapperHandler with the diocese and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class InstitutionParishRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the supporting parishes of an institution, current ones first.
        /// </summary>
        /// <remarks>
        /// Purpose: The Supporting Parishes tab of the Institution Details page.
        /// Request Flow: IInstitutionParishService.GetListAsync() -> IInstitutionParishRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A handful of rows per institution (bounded, not paged); an institution of another diocese gives no rows.
        /// Repository Interaction: Runs StoredProcedure.InstitutionParishManage with ActionId DefaultNumber.Four (get list) through IDapperHandler.QueryAsync.
        /// Response Details: The links.
        /// </remarks>
        /// <param name="institutionId">The institution identifier.</param>
        /// <returns>The links.</returns>
        public async Task<List<InstitutionParishResult>> GetListAsync(int institutionId)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.InstitutionParish.InstitutionId, institutionId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<InstitutionParishResult>(StoredProcedure.InstitutionParishManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a supporting parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Supporting Parish dialog.
        /// Request Flow: IInstitutionParishService.AddAsync() -> IInstitutionParishRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the dialog was validated before the action ran.
        /// Business Logic: The procedure refuses an institution the diocese does not own (-3), a parish outside the diocese (-5), the owner parish (-6) and an open link to
        /// the same parish (-99); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="input">The institution, the parish, the start date and the notes.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(InstitutionParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.InstitutionParish.InstitutionId, input.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: InstitutionRegisterLimits.NotesMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionParishManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Ends the support of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The End Support dialog of the Supporting Parishes tab.
        /// Request Flow: IInstitutionParishService.EndAsync() -> IInstitutionParishRepository.EndAsync() -> SQL Server.
        /// Validation Details: None; the dialog was validated before the action ran.
        /// Business Logic: An ended link is not found (0); an end date before the start date is refused (-7); the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionParishManage with ActionId DefaultNumber.Two (end) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 ended, or the refusal code.
        /// </remarks>
        /// <param name="input">The link and the end date.</param>
        /// <returns>1 ended, or a refusal code.</returns>
        public async Task<int> EndAsync(InstitutionParishEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.EndedOn, input.EndedOn, DbType.Date);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionParishManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a supporting parish entered by mistake.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Supporting Parishes tab.
        /// Request Flow: IInstitutionParishService.DeleteAsync() -> IInstitutionParishRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A link of an institution the diocese does not own is refused (-3); the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionParishManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, or the refusal code.
        /// </remarks>
        /// <param name="id">The link identifier.</param>
        /// <returns>1 deleted, or a refusal code.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionParishManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the portal of the signed-in user (diocese, parish or congregation), all from the token.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, ConversionHelper.ToPositiveIdOrNull(userContext.DioceseId), DbType.Int32);
            parameters.Add(Params.InstitutionParish.UserParishId, ConversionHelper.ToPositiveIdOrNull(userContext.ParishId), DbType.Int32);
            parameters.Add(Params.Common.CongregationId, ConversionHelper.ToPositiveIdOrNull(userContext.CongregationId), DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, ConversionHelper.ToPositiveIdOrNull(userContext.ProvinceId), DbType.Int32);
            parameters.Add(Params.Common.HouseId, ConversionHelper.ToPositiveIdOrNull(userContext.HouseId), DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
