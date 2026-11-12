namespace CatholicConnect.Parish.Infrastructure.Repositories.InstitutionMember
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionMemberRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_InstitutionMember_Manage and Parish.usp_Person_Search through IDapperHandler for the parish of UserContextData; only Result DTOs leave
    ///   this layer.
    /// </summary>
    public class InstitutionMemberRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the office bearers of one institution of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members card of the institution form.
        /// Request Flow: IInstitutionMemberService.GetMembersAsync() -> IInstitutionMemberRepository.GetMembersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An institution of another parish has no rows; the active rows first, by role order and name.
        /// Repository Interaction: Runs StoredProcedure.InstitutionMemberManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The office bearers.
        /// </remarks>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The office bearers.</returns>
        public async Task<List<InstitutionMemberResult>> GetMembersAsync(int institutionId)
        {
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.InstitutionMember.InstitutionId, institutionId, DbType.Int32);
            var members = await dapperHandler.QueryAsync<InstitutionMemberResult>(StoredProcedure.InstitutionMemberManage, parameters, CommandType.StoredProcedure);
            return [.. members];
        }

        /// <summary>
        /// Reads one office bearer of an institution of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog.
        /// Request Flow: IInstitutionMemberService.GetMemberByIdAsync() -> IInstitutionMemberRepository.GetMemberByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A row of another parish's institution is not found.
        /// Repository Interaction: Runs StoredProcedure.InstitutionMemberManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The office bearer, or null.
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The office bearer or null.</returns>
        public async Task<InstitutionMemberResult?> GetMemberByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var member = await dapperHandler.QueryFirstOrDefaultAsync<InstitutionMemberResult>(StoredProcedure.InstitutionMemberManage, parameters, CommandType.StoredProcedure);
            return member;
        }

        /// <summary>
        /// Reads one page of the people of one kind the signed-in user's parish may choose.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the office bearer dialog (server-side search).
        /// Request Flow: IInstitutionMemberService.SearchPeopleAsync() -> IInstitutionMemberRepository.SearchPeopleAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Members and religious people of the parish, pastors of the parish's diocese; prefix search on the last or first name; sorted by name.
        /// Repository Interaction: Runs StoredProcedure.PersonSearch through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PersonSearchResult.
        /// </remarks>
        /// <param name="query">The kind, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PersonSearchResult>> SearchPeopleAsync(PersonSearchQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.InstitutionMember.PersonType, query.PersonType, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PersonSearch, parameters, async grid => new PagedResult<PersonSearchResult>
            {
                Items = [.. await grid.ReadAsync<PersonSearchResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an office bearer to an institution of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog.
        /// Request Flow: IInstitutionMemberService.AddMemberAsync() -> IInstitutionMemberRepository.AddMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the institution, the person, the role, the
        /// dates and the duplicate rule.
        /// Repository Interaction: Runs StoredProcedure.InstitutionMemberManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or an InstitutionMemberSaveStatus.
        /// </remarks>
        /// <param name="input">The dialog values with the institution.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<InstitutionMemberSaveResult> AddMemberAsync(InstitutionMemberDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.InstitutionMember.InstitutionId, input.InstitutionId, DbType.Int32);
            AddMemberParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<InstitutionMemberSaveResult>(StoredProcedure.InstitutionMemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an office bearer of an institution of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog.
        /// Request Flow: IInstitutionMemberService.UpdateMemberAsync() -> IInstitutionMemberRepository.UpdateMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the institution is the row's; the row itself is excluded from the
        /// duplicate rule, so the dates or the status can change.
        /// Repository Interaction: Runs StoredProcedure.InstitutionMemberManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an InstitutionMemberSaveStatus.
        /// </remarks>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<InstitutionMemberSaveResult> UpdateMemberAsync(InstitutionMemberUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddMemberParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<InstitutionMemberSaveResult>(StoredProcedure.InstitutionMemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes (soft delete) an office bearer of an institution of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card.
        /// Request Flow: IInstitutionMemberService.DeleteMemberAsync() -> IInstitutionMemberRepository.DeleteMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; a row of another parish's institution is not found.
        /// Repository Interaction: Runs StoredProcedure.InstitutionMemberManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: an InstitutionMemberSaveStatus.
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<InstitutionMemberSaveResult> DeleteMemberAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<InstitutionMemberSaveResult>(StoredProcedure.InstitutionMemberManage, parameters, CommandType.StoredProcedure);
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

        /// <summary>
        /// Adds the columns an office bearer add and update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The dialog values.</param>
        public static void AddMemberParameters(DynamicParameters parameters, InstitutionMemberBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.InstitutionMember.PersonType, input.PersonType, DbType.Int32);
            parameters.Add(Params.InstitutionMember.PersonId, input.PersonId, DbType.Int32);
            parameters.Add(Params.InstitutionMember.ManagementRoleId, input.ManagementRoleId, DbType.Int32);
            parameters.Add(Params.InstitutionMember.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.InstitutionMember.DateTo, input.DateTo, DbType.Date);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
        }

        #endregion Helpers
    }
}
