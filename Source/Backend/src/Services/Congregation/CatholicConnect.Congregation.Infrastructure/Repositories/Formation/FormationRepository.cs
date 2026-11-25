namespace CatholicConnect.Congregation.Infrastructure.Repositories.Formation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFormationRepository for the Congregation microservice (Congregation portal, RC7).
    /// Infrastructure Responsibility:
    /// - Calls Congregation.usp_Formation_Manage through IDapperHandler with the scope of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class FormationRepository(IDapperHandler dapperHandler, UserContextData userContext): IFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members in formation in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation page of the portal.
        /// Request Flow: FormationService.GetFormationListAsync() -> FormationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; FormationQueryDTOValidator ran before the action.
        /// Business Logic: The RC3 in-formation rule; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FormationListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence and stage values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FormationListResult>> GetListAsync(FormationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Formation.FormationStageId, query.FormationStageId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormationManage, parameters, async grid => new PagedResult<FormationListResult>
            {
                Items = [.. await grid.ReadAsync<FormationListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the formation rows of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation tab of the Member Details page.
        /// Request Flow: FormationService.GetMemberFormationAsync() -> FormationRepository.GetMemberHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets: the member, then its rows; a member outside the scope gives none.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The member with its rows, or null.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member with its rows, or null when it is not in scope.</returns>
        public async Task<CongregationMemberFormationResult?> GetMemberHistoryAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormationManage, parameters, async grid =>
            {
                var member = await grid.ReadFirstOrDefaultAsync<CongregationMemberFormationResult>();
                var stages = await grid.ReadAsync<CongregationFormationStageResult>();
                member?.Stages = [.. stages];
                return member;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active formation stages of the congregation's type.
        /// </summary>
        /// <remarks>
        /// Purpose: The stage select of the formation dialog and the stage filter.
        /// Request Flow: FormationService.GetStageOptionsAsync() -> FormationRepository.GetStageOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Men's or women's stages by the token's congregation.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Three through IDapperHandler.QueryAsync.
        /// Response Details: The stages.
        /// </remarks>
        /// <returns>The stages.</returns>
        public async Task<IReadOnlyList<CongregationLookupOptionResult>> GetStageOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Three);
            return [.. await dapperHandler.QueryAsync<CongregationLookupOptionResult>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a formation row of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The formation dialog of the Member Details page.
        /// Request Flow: FormationService.SaveMemberFormationAsync() -> FormationRepository.SaveRowAsync() -> SQL Server.
        /// Validation Details: None; FormationRowDTOValidator ran before the action.
        /// Business Logic: A pastor's formation is read only (-5); the stage must be of the type (-6); DateTo not before DateFrom (-7).
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The row identifier or a FormationOutcome.
        /// </remarks>
        /// <param name="input">The member, the row (null for a new one) and its fields.</param>
        /// <returns>The row identifier, or a FormationOutcome.</returns>
        public async Task<int> SaveRowAsync(FormationRowDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Formation.FormationStageId, input.FormationStageId, DbType.Int32);
            parameters.Add(Params.Formation.Institution, input.Institution, DbType.String, size: CongregationPortalLimits.InstitutionMaxLength);
            parameters.Add(Params.Formation.HeadOfInstitution, input.HeadOfInstitution, DbType.String, size: CongregationPortalLimits.HeadOfInstitutionMaxLength);
            parameters.Add(Params.Common.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Common.DateTo, input.DateTo, DbType.Date);
            parameters.Add(Params.Formation.Place, input.Place, DbType.String, size: CongregationPortalLimits.PlaceMaxLength);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a formation row of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the formation rows.
        /// Request Flow: FormationService.DeleteMemberFormationAsync() -> FormationRepository.DeleteRowAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A row of a member outside the scope answers 0.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Five through IDapperHandler.QuerySingleAsync.
        /// Response Details: A FormationOutcome.
        /// </remarks>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>A FormationOutcome.</returns>
        public async Task<int> DeleteRowAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Builds the parameters every call of the procedure takes: the action and the token's scope.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
