namespace CatholicConnect.Seminary.Infrastructure.Repositories.Evaluation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEvaluationRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Evaluation_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class EvaluationRepository(IDapperHandler dapperHandler, UserContextData userContext): IEvaluationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the evaluations the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Evaluations list.
        /// Request Flow: EvaluationService.GetListAsync() -> EvaluationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: EvaluationQueryDTOValidator ran before the action.
        /// Business Logic: The caller (who sees what) and the seminary come from the token; the page values and the filters are passed as given.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<EvaluationListResult>> GetListAsync(EvaluationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Evaluation.CycleId, query.CycleId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.EvaluationManage, parameters, async grid => new PagedResult<EvaluationListResult> { Items = [.. await grid.ReadAsync<EvaluationListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one evaluation with its parts.
        /// </summary>
        /// <remarks>
        /// Purpose: The evaluation page.
        /// Request Flow: EvaluationService.GetByIdAsync() -> EvaluationRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The first result set is the outcome; a refusal (-6, -23) is the only result set, so the other grids are read only when the outcome is 1.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (ten result sets).
        /// Response Details: The outcome and, when found, the evaluation and its parts.
        /// </remarks>
        /// <param name="id">The evaluation.</param>
        /// <returns>The outcome and the evaluation.</returns>
        public async Task<EvaluationDetailResult> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.EvaluationManage, parameters, async grid => await grid.ReadSingleAsync<int>() is var outcome && outcome != EvaluationLimits.ResultFound ? new EvaluationDetailResult { Result = outcome } : new EvaluationDetailResult { Result = outcome, Evaluation = await grid.ReadFirstOrDefaultAsync<EvaluationResult>(), Criteria = [.. await grid.ReadAsync<CriterionResult>()], Dimensions = [.. await grid.ReadAsync<DimensionResult>()], Answers = [.. await grid.ReadAsync<AnswerResult>()], Votes = [.. await grid.ReadAsync<VoteResult>()], Versions = [.. await grid.ReadAsync<EvaluationVersionResult>()], History = [.. await grid.ReadAsync<SeminarianHistoryResult>()], Courses = [.. await grid.ReadAsync<CompletedCourseResult>()], Pastoral = [.. await grid.ReadAsync<PastoralResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the lists of the Evaluations pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters, Open Evaluation Cycle and the banner.
        /// Request Flow: EvaluationService.GetLookupsAsync() -> EvaluationRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller and the seminary come from the token.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (nine result sets).
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<EvaluationLookupsResult> GetLookupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.EvaluationManage, parameters, async grid => new EvaluationLookupsResult { Caller = await grid.ReadSingleAsync<FormationCallerResult>(), Cycles = [.. await grid.ReadAsync<CycleOptionResult>()], Templates = [.. await grid.ReadAsync<TemplateOptionResult>()], RatingScale = [.. await grid.ReadAsync<AdmissionOptionResult>()], AcademicYears = [.. await grid.ReadAsync<AcademicYearOptionResult>()], Stages = [.. await grid.ReadAsync<AdmissionOptionResult>()], YearLevels = [.. await grid.ReadAsync<YearLevelOptionResult>()], Seminarians = [.. await grid.ReadAsync<SeminarianOptionResult>()], Missing = [.. await grid.ReadAsync<AdmissionOptionResult>()] }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Opens an evaluation cycle with a draft per chosen Active seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Evaluation Cycle (Formation Decisions group).
        /// Request Flow: EvaluationService.OpenCycleAsync() -> EvaluationRepository.OpenCycleAsync() -> SQL Server.
        /// Validation Details: OpenCycleDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the name is trimmed; the stage, year level and picked seminarians are sent only for their scope.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Four through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of drafts created, or a negative result code.
        /// </remarks>
        /// <param name="input">The cycle and who it covers.</param>
        /// <returns>The number of drafts created, or a negative result code.</returns>
        public async Task<int> OpenCycleAsync(OpenCycleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: EvaluationLimits.CycleNameMaxLength);
            parameters.Add(Params.Common.AcademicYearId, input.AcademicYearId, DbType.Int32);
            parameters.Add(Params.Evaluation.CycleType, input.CycleType, DbType.Byte);
            parameters.Add(Params.Evaluation.TemplateId, input.TemplateId, DbType.Int32);
            parameters.Add(Params.Evaluation.SelfTemplateId, input.SelfTemplateId, DbType.Int32);
            parameters.Add(Params.Evaluation.SelfEvaluationDue, input.SelfEvaluationDue, DbType.Date);
            parameters.Add(Params.Evaluation.DraftDue, input.DraftDue, DbType.Date);
            parameters.Add(Params.Evaluation.FacultyReviewDue, input.FacultyReviewDue, DbType.Date);
            parameters.Add(Params.Evaluation.ReleaseDue, input.ReleaseDue, DbType.Date);
            parameters.Add(Params.Evaluation.Scope, input.Scope, DbType.Byte);
            parameters.Add(Params.Common.StageId, input.Scope == EvaluationLimits.ScopeStage ? input.StageId : null, DbType.Byte);
            parameters.Add(Params.Common.YearLevelId, input.Scope == EvaluationLimits.ScopeYearLevel ? input.YearLevelId : null, DbType.Int32);
            parameters.Add(Params.Common.SeminarianIdsJson, input.Scope == EvaluationLimits.ScopePick ? CommonMethods.SerializeObject(input.SeminarianIds) : null, DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Starts a correction: a new Draft version of a released evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Correction (Formation Decisions group).
        /// Request Flow: EvaluationService.CreateCorrectionAsync() -> EvaluationRepository.CreateCorrectionAsync() -> SQL Server.
        /// Validation Details: EvaluationRefDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Thirteen through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new evaluation id, or a negative result code.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>The new evaluation id, or a negative result code.</returns>
        public async Task<int> CreateCorrectionAsync(EvaluationRefDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Thirteen, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Formator's draft, or saves and submits it.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Draft and Submit.
        /// Request Flow: EvaluationService.SaveDraftAsync() / SubmitAsync() -> EvaluationRepository.SaveDraftAsync() -> SQL Server.
        /// Validation Details: EvaluationDraftDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the narratives and answers are sent as JSON with the DTO property names.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Five (save) or DefaultNumber.Six (submit) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The draft.</param>
        /// <param name="submit">True to submit after saving.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SaveDraftAsync(EvaluationDraftDTO input, bool submit)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, submit ? (int)DefaultNumber.Six : (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Evaluation.DimensionsJson, CommonMethods.SerializeObject(input.Dimensions), DbType.String);
            parameters.Add(Params.Evaluation.AnswersJson, CommonMethods.SerializeObject(input.Answers), DbType.String);
            parameters.Add(Params.Common.Goals, input.Goals?.Trim(), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Waives the self-evaluation.
        /// </summary>
        /// <remarks>
        /// Purpose: Waive Self-Evaluation (Formation Decisions group).
        /// Request Flow: EvaluationService.WaiveSelfEvaluationAsync() -> EvaluationRepository.WaiveSelfEvaluationAsync() -> SQL Server.
        /// Validation Details: WaiveSelfEvaluationDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the reason is trimmed.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The evaluation and the reason.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> WaiveSelfEvaluationAsync(WaiveSelfEvaluationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Reason, input.Reason.Trim(), DbType.String, size: EvaluationLimits.NoteMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records or replaces the caller's vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote (Formators and Faculty).
        /// Request Flow: EvaluationService.VoteAsync() -> EvaluationRepository.VoteAsync() -> SQL Server.
        /// Validation Details: VoteDTOValidator ran before the action.
        /// Business Logic: The seminary and the voting account come from the token; the comment is trimmed.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The evaluation, the vote and the comment.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> VoteAsync(VoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Vote, input.Vote, DbType.Byte);
            parameters.Add(Params.Common.Comment, input.Comment?.Trim(), DbType.String, size: EvaluationLimits.CommentMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Closes the faculty review.
        /// </summary>
        /// <remarks>
        /// Purpose: Close Review (Formation Decisions group).
        /// Request Flow: EvaluationService.CloseReviewAsync() -> EvaluationRepository.CloseReviewAsync() -> SQL Server.
        /// Validation Details: EvaluationRefDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Nine through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> CloseReviewAsync(EvaluationRefDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sends the evaluation back to the Formator with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Back (Formation Decisions group).
        /// Request Flow: EvaluationService.SendBackAsync() -> EvaluationRepository.SendBackAsync() -> SQL Server.
        /// Validation Details: SendBackDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the note is trimmed and sent as the reason.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Ten through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The evaluation and the note.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SendBackAsync(SendBackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Reason, input.Note.Trim(), DbType.String, size: EvaluationLimits.NoteMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the Admin's recommendation and signature.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign (Formation Decisions group).
        /// Request Flow: EvaluationService.SignAsync() -> EvaluationRepository.SignAsync() -> SQL Server.
        /// Validation Details: SignEvaluationDTOValidator ran before the action.
        /// Business Logic: The seminary and the signing account come from the token; the conditions are sent only with Advance With Conditions.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Eleven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The evaluation, the recommendation and the conditions.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SignAsync(SignEvaluationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Recommendation, input.Recommendation, DbType.Byte);
            parameters.Add(Params.Evaluation.Conditions, input.Recommendation == EvaluationLimits.RecommendationWithConditions ? input.Conditions?.Trim() : null, DbType.String, size: EvaluationLimits.NoteMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Releases the evaluation to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release (Formation Decisions group).
        /// Request Flow: EvaluationService.ReleaseAsync() -> EvaluationRepository.ReleaseAsync() -> SQL Server.
        /// Validation Details: EvaluationRefDTOValidator ran before the action.
        /// Business Logic: The seminary and the releasing account come from the token.
        /// Repository Interaction: Runs StoredProcedure.EvaluationManage with ActionId DefaultNumber.Twelve through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The evaluation.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> ReleaseAsync(EvaluationRefDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.EvaluationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
