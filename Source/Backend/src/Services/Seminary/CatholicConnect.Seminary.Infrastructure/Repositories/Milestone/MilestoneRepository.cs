namespace CatholicConnect.Seminary.Infrastructure.Repositories.Milestone
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMilestoneRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Milestone_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class MilestoneRepository(IDapperHandler dapperHandler, UserContextData userContext): IMilestoneRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the lists of the Milestones pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and Add Petition.
        /// Request Flow: MilestoneService.GetLookupsAsync() -> MilestoneRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller and the seminary come from the token.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (two result sets).
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<MilestoneLookupsResult> GetLookupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.MilestoneManage, parameters, async grid => new MilestoneLookupsResult { Caller = await grid.ReadSingleAsync<FormationCallerResult>(), Seminarians = [.. await grid.ReadAsync<SeminarianOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the petitions the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Milestones list.
        /// Request Flow: MilestoneService.GetListAsync() -> MilestoneRepository.GetListAsync() -> SQL Server.
        /// Validation Details: PetitionQueryDTOValidator ran before the action.
        /// Business Logic: The caller and the seminary come from the token; the page values and filters are passed as given.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<PetitionListResult>> GetListAsync(PetitionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Milestone.MilestoneId, query.Milestone, DbType.Byte);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.MilestoneManage, parameters, async grid => new PagedResult<PetitionListResult> { Items = [.. await grid.ReadAsync<PetitionListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one petition with its parts.
        /// </summary>
        /// <remarks>
        /// Purpose: The petition page.
        /// Request Flow: MilestoneService.GetByIdAsync() -> MilestoneRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The first result set is the outcome; a refusal is the only result set, so the other grids are read only when the outcome is 1.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome and, when found, the petition, its checks, votes and history.
        /// </remarks>
        /// <param name="id">The petition.</param>
        /// <returns>The outcome and the petition.</returns>
        public async Task<PetitionDetailResult> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.MilestoneManage, parameters, async grid => await grid.ReadSingleAsync<int>() is var outcome && outcome != MilestoneLimits.ResultFound ? new PetitionDetailResult { Result = outcome } : new PetitionDetailResult { Result = outcome, Petition = await grid.ReadFirstOrDefaultAsync<PetitionResult>(), Checks = [.. await grid.ReadAsync<MilestoneCheckResult>()], Votes = [.. await grid.ReadAsync<VoteResult>()], History = [.. await grid.ReadAsync<SeminarianHistoryResult>()] }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Enters a paper petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Petition (Formation Decisions group).
        /// Request Flow: MilestoneService.AddAsync() -> MilestoneRepository.AddAsync() -> SQL Server.
        /// Validation Details: AddPetitionDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the letter is trimmed.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Four through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id, or a negative result code.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>The new id, or a negative result code.</returns>
        public async Task<int> AddAsync(AddPetitionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.SeminarianId, input.SeminarianId, DbType.Int32);
            parameters.Add(Params.Milestone.MilestoneId, input.Milestone, DbType.Byte);
            parameters.Add(Params.Milestone.PetitionDate, input.PetitionDate, DbType.Date);
            parameters.Add(Params.Milestone.PlannedDate, input.PlannedDate, DbType.Date);
            parameters.Add(Params.Milestone.PetitionLetter, input.PetitionLetter?.Trim(), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MilestoneManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the facts the canonical checks need.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Petition Details (Formation Decisions group).
        /// Request Flow: MilestoneService.SaveFactsAsync() -> MilestoneRepository.SaveFactsAsync() -> SQL Server.
        /// Validation Details: PetitionFactsDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Five through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The petition and its facts.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SaveFactsAsync(PetitionFactsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Milestone.PlannedDate, input.PlannedDate, DbType.Date);
            parameters.Add(Params.Milestone.PetitionLetter, input.PetitionLetter?.Trim(), DbType.String);
            parameters.Add(Params.Milestone.DeclarationOfFreedomOn, input.DeclarationOfFreedomOn, DbType.Date);
            parameters.Add(Params.Milestone.RetreatDate, input.RetreatDate, DbType.Date);
            parameters.Add(Params.Milestone.RetreatPlace, input.RetreatPlace?.Trim(), DbType.String, size: MilestoneLimits.PlaceMaxLength);
            parameters.Add(Params.Milestone.CertificatesReceivedOn, input.CertificatesReceivedOn, DbType.Date);
            parameters.Add(Params.Milestone.ScrutinyOn, input.ScrutinyOn, DbType.Date);
            parameters.Add(Params.Milestone.CelibacyPromiseOn, input.CelibacyPromiseOn, DbType.Date);
            parameters.Add(Params.Milestone.PerpetualVowsOn, input.PerpetualVowsOn, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MilestoneManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Opens the vote on a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Voting (Formation Decisions group).
        /// Request Flow: MilestoneService.OpenVotingAsync() -> MilestoneRepository.OpenVotingAsync() -> SQL Server.
        /// Validation Details: PetitionRefDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Six through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> OpenVotingAsync(PetitionRefDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MilestoneManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records or replaces the caller's vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote (Formators and Faculty).
        /// Request Flow: MilestoneService.VoteAsync() -> MilestoneRepository.VoteAsync() -> SQL Server.
        /// Validation Details: PetitionVoteDTOValidator ran before the action.
        /// Business Logic: The seminary and the voting account come from the token; the comment is trimmed.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The petition, the vote and the comment.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> VoteAsync(PetitionVoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Vote, input.Vote, DbType.Byte);
            parameters.Add(Params.Common.Comment, input.Comment?.Trim(), DbType.String, size: MilestoneLimits.CommentMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MilestoneManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the recommendation and sends the petition to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Send To Sponsor (Formation Decisions group).
        /// Request Flow: MilestoneService.SendToSponsorAsync() -> MilestoneRepository.SendToSponsorAsync() -> SQL Server.
        /// Validation Details: SendToSponsorDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the note is trimmed.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The petition, the recommendation and the note.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SendToSponsorAsync(SendToSponsorDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Recommendation, input.Recommendation, DbType.Byte);
            parameters.Add(Params.Common.Note, input.Note?.Trim(), DbType.String, size: MilestoneLimits.NoteMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MilestoneManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the sponsor's decision.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Decision (Formation Decisions group).
        /// Request Flow: MilestoneService.RecordDecisionAsync() -> MilestoneRepository.RecordDecisionAsync() -> SQL Server.
        /// Validation Details: PetitionDecisionDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the decision is sent as the new status; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Nine through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The petition and the decision.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> RecordDecisionAsync(PetitionDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Status, input.Decision, DbType.Byte);
            parameters.Add(Params.Milestone.AuthorityName, input.AuthorityName.Trim(), DbType.String, size: MilestoneLimits.NameMaxLength);
            parameters.Add(Params.Milestone.AuthorityOffice, input.AuthorityOffice, DbType.Byte);
            parameters.Add(Params.Milestone.DecisionDate, input.DecisionDate, DbType.Date);
            parameters.Add(Params.Common.Note, input.Note?.Trim(), DbType.String, size: MilestoneLimits.NoteMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MilestoneManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the ceremony: the milestone is received.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Ceremony (Formation Decisions group).
        /// Request Flow: MilestoneService.RecordCeremonyAsync() -> MilestoneRepository.RecordCeremonyAsync() -> SQL Server.
        /// Validation Details: CeremonyDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.MilestoneManage with ActionId DefaultNumber.Ten through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The petition and the ceremony.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> RecordCeremonyAsync(CeremonyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Milestone.CeremonyDate, input.CeremonyDate, DbType.Date);
            parameters.Add(Params.Milestone.CeremonyPlace, input.CeremonyPlace?.Trim(), DbType.String, size: MilestoneLimits.PlaceMaxLength);
            parameters.Add(Params.Milestone.BishopName, input.BishopName?.Trim(), DbType.String, size: MilestoneLimits.NameMaxLength);
            parameters.Add(Params.Milestone.BishopSee, input.BishopSee?.Trim(), DbType.String, size: MilestoneLimits.NameMaxLength);
            parameters.Add(Params.Milestone.OtherBishop, input.OtherBishop, DbType.Boolean);
            parameters.Add(Params.Milestone.DimissorialIssuedBy, input.DimissorialIssuedBy?.Trim(), DbType.String, size: MilestoneLimits.NameMaxLength);
            parameters.Add(Params.Milestone.DimissorialDate, input.DimissorialDate, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MilestoneManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
