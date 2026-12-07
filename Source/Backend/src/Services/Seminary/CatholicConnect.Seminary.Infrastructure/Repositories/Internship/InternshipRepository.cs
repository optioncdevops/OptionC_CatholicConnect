namespace CatholicConnect.Seminary.Infrastructure.Repositories.Internship
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInternshipRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Internship_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class InternshipRepository(IDapperHandler dapperHandler, UserContextData userContext): IInternshipRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the lists of the Internships pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement and site forms and the rating lists.
        /// Request Flow: InternshipService.GetLookupsAsync() -> InternshipRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller and the seminary come from the token.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (five result sets).
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<InternshipLookupsResult> GetLookupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InternshipManage, parameters, async grid => new InternshipLookupsResult { Caller = await grid.ReadSingleAsync<InternshipCallerResult>(), Seminarians = [.. await grid.ReadAsync<SeminarianOptionResult>()], Sites = [.. await grid.ReadAsync<SiteOptionResult>()], PlacementTypes = [.. await grid.ReadAsync<AdmissionOptionResult>()], RatingScale = [.. await grid.ReadAsync<AdmissionOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the internship sites.
        /// </summary>
        /// <remarks>
        /// Purpose: The sites list.
        /// Request Flow: InternshipService.GetSitesAsync() -> InternshipRepository.GetSitesAsync() -> SQL Server.
        /// Validation Details: SiteQueryDTOValidator ran before the action.
        /// Business Logic: The caller and the seminary come from the token; the page values are passed as given.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<SiteResult>> GetSitesAsync(SiteQueryDTO query)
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
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InternshipManage, parameters, async grid => new PagedResult<SiteResult> { Items = [.. await grid.ReadAsync<SiteResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the placements the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The placements list.
        /// Request Flow: InternshipService.GetPlacementsAsync() -> InternshipRepository.GetPlacementsAsync() -> SQL Server.
        /// Validation Details: PlacementQueryDTOValidator ran before the action.
        /// Business Logic: The caller and the seminary come from the token; the page values and filters are passed as given.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<PlacementListResult>> GetPlacementsAsync(PlacementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.SeminarianId, query.SeminarianId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InternshipManage, parameters, async grid => new PagedResult<PlacementListResult> { Items = [.. await grid.ReadAsync<PlacementListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one placement with its parts.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement page.
        /// Request Flow: InternshipService.GetPlacementAsync() -> InternshipRepository.GetPlacementAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The first result set is the outcome; a refusal is the only result set, so the other grids are read only when the outcome is 1.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome and, when found, the placement and its parts.
        /// </remarks>
        /// <param name="id">The placement.</param>
        /// <returns>The outcome and the placement.</returns>
        public async Task<PlacementDetailResult> GetPlacementAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InternshipManage, parameters, async grid => await grid.ReadSingleAsync<int>() is var outcome && outcome != InternshipLimits.ResultFound ? new PlacementDetailResult { Result = outcome } : new PlacementDetailResult { Result = outcome, Placement = await grid.ReadFirstOrDefaultAsync<PlacementResult>(), Logs = [.. await grid.ReadAsync<WeeklyLogResult>()], Evaluations = [.. await grid.ReadAsync<SupervisorEvaluationResult>()], Items = [.. await grid.ReadAsync<SupervisorItemResult>()], History = [.. await grid.ReadAsync<SeminarianHistoryResult>()] }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a site.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Site and Edit Site (Administration group).
        /// Request Flow: InternshipService.SaveSiteAsync() -> InternshipRepository.SaveSiteAsync() -> SQL Server.
        /// Validation Details: SiteDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; id 0 makes the procedure add; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Five through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The site id, or a negative result code.
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <param name="id">The site to change, or 0 to add.</param>
        /// <returns>The site id, or a negative result code.</returns>
        public async Task<int> SaveSiteAsync(SiteDTO input, int id)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: InternshipLimits.SiteNameMaxLength);
            parameters.Add(Params.Internship.PlacementTypeId, input.PlacementTypeId, DbType.Int32);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: InternshipLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: InternshipLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City?.Trim(), DbType.String, size: InternshipLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: InternshipLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Internship.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Internship.SupervisorName, input.SupervisorName?.Trim(), DbType.String, size: InternshipLimits.PersonNameMaxLength);
            parameters.Add(Params.Internship.SupervisorEmail, input.SupervisorEmail?.Trim(), DbType.String, size: InternshipLimits.EmailMaxLength);
            parameters.Add(Params.Internship.SupervisorPhone, input.SupervisorPhone?.Trim(), DbType.String, size: InternshipLimits.PhoneMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InternshipManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Adds or changes a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Placement and Edit Placement (Administration group).
        /// Request Flow: InternshipService.SavePlacementAsync() -> InternshipRepository.SavePlacementAsync() -> SQL Server.
        /// Validation Details: PlacementDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; id 0 makes the procedure add; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Six through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The placement id, or a negative result code.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <param name="id">The placement to change, or 0 to add.</param>
        /// <returns>The placement id, or a negative result code.</returns>
        public async Task<int> SavePlacementAsync(PlacementDTO input, int id)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.SeminarianId, input.SeminarianId, DbType.Int32);
            parameters.Add(Params.Internship.SiteId, input.SiteId, DbType.Int32);
            parameters.Add(Params.Internship.PlacementTypeId, input.PlacementTypeId, DbType.Int32);
            parameters.Add(Params.Internship.SupervisorName, input.SupervisorName?.Trim(), DbType.String, size: InternshipLimits.PersonNameMaxLength);
            parameters.Add(Params.Internship.SupervisorEmail, input.SupervisorEmail?.Trim(), DbType.String, size: InternshipLimits.EmailMaxLength);
            parameters.Add(Params.Internship.SupervisorPhone, input.SupervisorPhone?.Trim(), DbType.String, size: InternshipLimits.PhoneMaxLength);
            parameters.Add(Params.Internship.EvaluationMethod, input.EvaluationMethod, DbType.Byte);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Common.EndDate, input.EndDate, DbType.Date);
            parameters.Add(Params.Common.Term, input.Term, DbType.Byte);
            parameters.Add(Params.Internship.HoursPerWeek, input.HoursPerWeek, DbType.Decimal, precision: 4, scale: 1);
            parameters.Add(Params.Common.Goals, input.Goals?.Trim(), DbType.String, size: InternshipLimits.LongTextMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InternshipManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Records the sponsor's approval of the site.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Site Approval (Administration group).
        /// Request Flow: InternshipService.RecordSiteApprovalAsync() -> InternshipRepository.RecordSiteApprovalAsync() -> SQL Server.
        /// Validation Details: SiteApprovalDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the name is trimmed.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The placement and the approval.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> RecordSiteApprovalAsync(SiteApprovalDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.SponsorApprovedBy, input.SponsorApprovedBy.Trim(), DbType.String, size: InternshipLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.SponsorApprovedOn, input.SponsorApprovedOn, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InternshipManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Starts a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Start Placement (Administration group).
        /// Request Flow: InternshipService.StartAsync() -> InternshipRepository.StartAsync() -> SQL Server.
        /// Validation Details: PlacementRefDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> StartAsync(PlacementRefDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InternshipManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Confirms a week for the supervisor.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm Week (Administration group).
        /// Request Flow: InternshipService.ConfirmWeekAsync() -> InternshipRepository.ConfirmWeekAsync() -> SQL Server.
        /// Validation Details: ConfirmWeekDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Nine through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The placement and the weekly log.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> ConfirmWeekAsync(ConfirmWeekDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Internship.LogId, input.LogId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InternshipManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a supervisor evaluation received outside the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Supervisor Evaluation (Administration group).
        /// Request Flow: InternshipService.RecordSupervisorEvaluationAsync() -> InternshipRepository.RecordSupervisorEvaluationAsync() -> SQL Server.
        /// Validation Details: SupervisorEvaluationDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the items are sent as JSON with the DTO property names.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Ten through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The placement and the evaluation.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> RecordSupervisorEvaluationAsync(SupervisorEvaluationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Internship.EvaluationType, input.EvaluationType, DbType.Byte);
            parameters.Add(Params.Internship.SubmittedByName, input.SubmittedByName.Trim(), DbType.String, size: InternshipLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.Comment, input.OverallComment?.Trim(), DbType.String, size: InternshipLimits.LongTextMaxLength);
            parameters.Add(Params.Internship.ItemsJson, CommonMethods.SerializeObject(input.Items), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InternshipManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Marks the final supervisor evaluation reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark Reviewed (Administration group).
        /// Request Flow: InternshipService.ReviewAsync() -> InternshipRepository.ReviewAsync() -> SQL Server.
        /// Validation Details: PlacementReviewDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the comment is trimmed.
        /// Repository Interaction: Runs StoredProcedure.InternshipManage with ActionId DefaultNumber.Eleven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The placement, the comment and whether to attach.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> ReviewAsync(PlacementReviewDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Comment, input.Comment.Trim(), DbType.String, size: InternshipLimits.CommentMaxLength);
            parameters.Add(Params.Internship.AttachToEvaluation, input.AttachToEvaluation, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InternshipManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
