namespace CatholicConnect.Seminary.Infrastructure.Repositories.Formation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFormationRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Formation_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class FormationRepository(IDapperHandler dapperHandler, UserContextData userContext): IFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the seminarians in formation the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The formation grid.
        /// Request Flow: FormationService.GetGridAsync() -> FormationRepository.GetGridAsync() -> SQL Server.
        /// Validation Details: FormationQueryDTOValidator ran before the action.
        /// Business Logic: The caller (who sees whom) and the seminary come from the token; the page values and the filters are passed as given.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<FormationRowResult>> GetGridAsync(FormationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.StageId, query.StageId, DbType.Byte);
            parameters.Add(Params.Common.FormatorStaffId, query.FormatorStaffId, DbType.Int32);
            parameters.Add(Params.Common.YearLevelId, query.YearLevelId, DbType.Int32);
            parameters.Add(Params.Formation.PendingOnly, query.PendingOnly, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormationManage, parameters, async grid => new PagedResult<FormationRowResult> { Items = [.. await grid.ReadAsync<FormationRowResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the pending proposals of the seminarians the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Proposals card.
        /// Request Flow: FormationService.GetProposalsAsync() -> FormationRepository.GetProposalsAsync() -> SQL Server.
        /// Validation Details: ProposalQueryDTOValidator ran before the action.
        /// Business Logic: The caller and the seminary come from the token; the page values are passed as given.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<ProposalResult>> GetProposalsAsync(ProposalQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormationManage, parameters, async grid => new PagedResult<ProposalResult> { Items = [.. await grid.ReadAsync<ProposalResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the lists of the Formation page and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the forms of the Formation page.
        /// Request Flow: FormationService.GetLookupsAsync() -> FormationRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller's flags (Admin, Formation Decisions), the stages, and the year levels, Formators and staff of the entered seminary.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (five result sets).
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<FormationLookupsResult> GetLookupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormationManage, parameters, async grid => new FormationLookupsResult { Caller = await grid.ReadSingleAsync<FormationCallerResult>(), Stages = [.. await grid.ReadAsync<AdmissionOptionResult>()], YearLevels = [.. await grid.ReadAsync<YearLevelOptionResult>()], Formators = [.. await grid.ReadAsync<AdmissionOptionResult>()], Staff = [.. await grid.ReadAsync<AdmissionOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the checks of a move of a seminarian to a stage.
        /// </summary>
        /// <remarks>
        /// Purpose: The checks shown in Propose Next Stage.
        /// Request Flow: FormationService.GetChecksAsync() -> FormationRepository.GetChecksAsync() -> SQL Server.
        /// Validation Details: ProposalChecksQueryDTOValidator ran before the action.
        /// Business Logic: The caller (his Formator or an Admin) and the seminary come from the token.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (two result sets).
        /// Response Details: The outcome and the checks.
        /// </remarks>
        /// <param name="query">The seminarian and the stage.</param>
        /// <returns>The outcome and the checks.</returns>
        public async Task<ProposalChecksResult> GetChecksAsync(ProposalChecksQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.SeminarianId, DbType.Int32);
            parameters.Add(Params.Common.StageId, query.StageId, DbType.Byte);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormationManage, parameters, async grid => new ProposalChecksResult { Result = await grid.ReadSingleAsync<int>(), Checks = [.. await grid.ReadAsync<ProposalCheckResult>()] }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a proposal of the next stage.
        /// </summary>
        /// <remarks>
        /// Purpose: Propose Next Stage.
        /// Request Flow: FormationService.ProposeAsync() -> FormationRepository.ProposeAsync() -> SQL Server.
        /// Validation Details: ProposeStageDTOValidator ran before the action.
        /// Business Logic: The seminary and the proposing account come from the token; the note is trimmed and an empty note is sent as NULL.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Five through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> ProposeAsync(ProposeStageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.SeminarianId, DbType.Int32);
            parameters.Add(Params.Common.StageId, input.StageId, DbType.Byte);
            parameters.Add(Params.Common.YearLevelId, input.YearLevelId, DbType.Int32);
            parameters.Add(Params.Common.EffectiveDate, input.EffectiveDate, DbType.Date);
            parameters.Add(Params.Common.Note, string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), DbType.String, size: FormationLimits.NoteMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending proposal: the seminarian moves to the proposed stage.
        /// </summary>
        /// <remarks>
        /// Purpose: Approve (Formation Decisions group).
        /// Request Flow: FormationService.ApproveAsync() -> FormationRepository.ApproveAsync() -> SQL Server.
        /// Validation Details: ProposalDecisionDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Six through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> ApproveAsync(ProposalDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Rejects a pending proposal with a reason.
        /// </summary>
        /// <remarks>
        /// Purpose: Reject (Formation Decisions group).
        /// Request Flow: FormationService.RejectAsync() -> FormationRepository.RejectAsync() -> SQL Server.
        /// Validation Details: RejectProposalDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token; the reason is trimmed.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The proposal and the reason.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> RejectAsync(RejectProposalDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Reason, input.Reason.Trim(), DbType.String, size: FormationLimits.ReasonMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Assigns a Formator to seminarians.
        /// </summary>
        /// <remarks>
        /// Purpose: Assign Formator (Formation Decisions group).
        /// Request Flow: FormationService.AssignFormatorAsync() -> FormationRepository.AssignFormatorAsync() -> SQL Server.
        /// Validation Details: AssignFormatorDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token; the seminarians are sent as a JSON array.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The seminarians, the Formator and the first day.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> AssignFormatorAsync(AssignFormatorDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.StaffId, input.StaffId, DbType.Int32);
            parameters.Add(Params.Common.StartDate, input.FromDate, DbType.Date);
            parameters.Add(Params.Common.SeminarianIdsJson, CommonMethods.SerializeObject(input.SeminarianIds), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a spiritual director (name and dates only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record Spiritual Director (Admin).
        /// Request Flow: FormationService.SaveSpiritualDirectorAsync() -> FormationRepository.SaveSpiritualDirectorAsync() -> SQL Server.
        /// Validation Details: SpiritualDirectorDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the name is sent only when the director is not on the staff (the procedure takes a staff member's name).
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Nine through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The seminarian, the director and the dates.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SaveSpiritualDirectorAsync(SpiritualDirectorDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.SeminarianId, DbType.Int32);
            parameters.Add(Params.Common.StaffId, input.StaffId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.StaffId.HasValue ? null : input.DirectorName?.Trim(), DbType.String, size: FormationLimits.NameMaxLength);
            parameters.Add(Params.Common.StartDate, input.FromDate, DbType.Date);
            parameters.Add(Params.Common.EndDate, input.ToDate, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Saves year level changes, all or nothing.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Year Levels (Admin).
        /// Request Flow: FormationService.SaveYearLevelsAsync() -> FormationRepository.SaveYearLevelsAsync() -> SQL Server.
        /// Validation Details: YearLevelChangesDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the changes are sent as JSON with the property names SeminarianId and YearLevelId.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Ten through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The changes.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SaveYearLevelsAsync(YearLevelChangesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Formation.YearLevelsJson, CommonMethods.SerializeObject(input.Changes), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records an out-of-order stage change with the sponsor's approval.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Stage Out Of Order (Formation Decisions group).
        /// Request Flow: FormationService.SkipStageAsync() -> FormationRepository.SkipStageAsync() -> SQL Server.
        /// Validation Details: SkipStageDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Eleven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The move, the reason and the sponsor's approval.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SkipStageAsync(SkipStageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.SeminarianId, DbType.Int32);
            parameters.Add(Params.Common.StageId, input.StageId, DbType.Byte);
            parameters.Add(Params.Common.YearLevelId, input.YearLevelId, DbType.Int32);
            parameters.Add(Params.Common.EffectiveDate, input.EffectiveDate, DbType.Date);
            parameters.Add(Params.Common.Reason, input.Reason.Trim(), DbType.String, size: FormationLimits.ReasonMaxLength);
            parameters.Add(Params.Common.SponsorApprovedBy, input.SponsorApprovedBy.Trim(), DbType.String, size: FormationLimits.NameMaxLength);
            parameters.Add(Params.Common.SponsorApprovedOn, input.SponsorApprovedOn, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the sponsor's decision on the leave that waits for it.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Sponsor Decision on a leave (Formation Decisions group).
        /// Request Flow: FormationService.DecideLeaveAsync() -> FormationRepository.DecideLeaveAsync() -> SQL Server.
        /// Validation Details: LeaveDecisionDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token; the name is trimmed.
        /// Repository Interaction: Runs StoredProcedure.FormationManage with ActionId DefaultNumber.Twelve through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The seminarian and the decision.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> DecideLeaveAsync(LeaveDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.SeminarianId, DbType.Int32);
            parameters.Add(Params.Formation.IsApproved, input.IsApproved, DbType.Boolean);
            parameters.Add(Params.Common.SponsorApprovedBy, input.SponsorApprovedBy.Trim(), DbType.String, size: FormationLimits.NameMaxLength);
            parameters.Add(Params.Common.SponsorApprovedOn, input.SponsorApprovedOn, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.FormationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
