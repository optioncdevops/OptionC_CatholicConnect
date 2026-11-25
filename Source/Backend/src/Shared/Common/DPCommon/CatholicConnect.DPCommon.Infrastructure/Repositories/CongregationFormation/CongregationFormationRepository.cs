namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationFormation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationFormationRepository for the DPCommon library (the formation of the members of a congregation present in a diocese).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationFormation_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the request;
    ///   only Result DTOs leave this layer. Read only: the formation rows are written by the person forms.
    /// </summary>
    public class CongregationFormationRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members of a presence who are in formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Formation tab of the Congregation Details page.
        /// Request Flow: ICongregationFormationService.GetListAsync() -> ICongregationFormationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The procedure applies the in-formation rule (status In Formation, or Active and neither perpetually professed nor ordained; pastors left out);
        /// a presence of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationFormationManage with ActionId DefaultNumber.One (formation list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationFormationListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and stage filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationFormationListResult>> GetListAsync(CongregationType type, CongregationFormationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationFormation.FormationStageId, query.FormationStageId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationFormationManage, parameters, async grid => new PagedResult<CongregationFormationListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationFormationListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the formation history of one member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Formation tab of the Member Details page.
        /// Request Flow: ICongregationFormationService.GetMemberHistoryAsync() -> ICongregationFormationRepository.GetMemberHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member of another diocese or type gives no member row (null); the rows of a religious person come from dbo.ReligiousPersonFormation, those of a
        /// pastor from Diocese.PersonFormation, in date order.
        /// Repository Interaction: Runs StoredProcedure.CongregationFormationManage with ActionId DefaultNumber.Two (member history) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The member with its formation rows, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member with the formation rows, or null.</returns>
        public async Task<CongregationMemberFormationResult?> GetMemberHistoryAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Two, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationFormationManage, parameters, async grid =>
            {
                var member = await grid.ReadFirstOrDefaultAsync<CongregationMemberFormationResult>();
                var stages = await grid.ReadAsync<CongregationFormationStageResult>();
                member?.Stages = [.. stages];
                return member;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active formation stages of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The stage filter of the Formation tab.
        /// Request Flow: ICongregationFormationService.GetStageOptionsAsync() -> ICongregationFormationRepository.GetStageOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Men: the men's stages (1 to 7, 15 Temporary Professed, 16 Perpetually Professed, 17 Diaconate); Women: the women's stages (8 to 14).
        /// Repository Interaction: Runs StoredProcedure.CongregationFormationManage with ActionId DefaultNumber.Three (stage options) through IDapperHandler.QueryAsync.
        /// Response Details: The stages ordered by id.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The stages.</returns>
        public async Task<IReadOnlyList<CongregationLookupOptionResult>> GetStageOptionsAsync(CongregationType type)
        {
            var parameters = Scope(DefaultNumber.Three, type);
            return [.. await dapperHandler.QueryAsync<CongregationLookupOptionResult>(StoredProcedure.CongregationFormationManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user and the type of the menu.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, CongregationType type)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, (byte)type, DbType.Byte);
            return parameters;
        }

        #endregion Helpers
    }
}
