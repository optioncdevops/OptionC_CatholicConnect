namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Talent
{
    /// <summary>
    /// Dapper implementation of ITalentRepository: JobPortal.usp_TalentSearch_Manage (scripts 751 and 753) and the poster actions of usp_Invitation_Manage
    /// (script 752) on optionccom_parish. The account is always UserContextData.UserId; the procedures derive the posting unit and the reach from it, and a
    /// refusal answers the Result only, so the other result sets are read only when the Result is done.
    /// </summary>
    public class TalentRepository(IDapperHandler dapperHandler, UserContextData userContext): ITalentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the filters of Talent Search.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_TalentSearch_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: the Result, AnyPlace, the own
        /// places, the skills, the employment types, the workplace types.
        /// </remarks>
        /// <returns>The Result and the filters (null when refused).</returns>
        public async Task<TalentReadResult<TalentFiltersResult>> GetTalentFiltersAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.TalentSearchManage, parameters, async grid =>
            {
                var read = new TalentReadResult<TalentFiltersResult> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)TalentStatus.Done)
                {
                    read.Data = new TalentFiltersResult
                    {
                        AnyPlace = await grid.ReadSingleAsync<bool>(),
                        OwnPlaces = [.. await grid.ReadAsync<TalentPlaceOptionResult>()],
                        Skills = [.. await grid.ReadAsync<OptionResult>()],
                        EmploymentTypes = [.. await grid.ReadAsync<OptionResult>()],
                        WorkplaceTypes = [.. await grid.ReadAsync<OptionResult>()]
                    };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the people in reach with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_TalentSearch_Manage with ActionId 2 (DefaultNumber.Two) through QueryMultipleAsync: the Result, the page, the
        /// skills of the page, the wanted employment and workplace types of the page (each put under its person), the total. The lists are JSON arrays and the
        /// sort a typed parameter; the procedure maps the sort to fixed expressions. InvitationLimits.SearchMaxRows is passed as the deepest row (script 759).
        /// </remarks>
        /// <param name="query">The keywords, the filters, the sort and the paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        public async Task<TalentReadResult<PagedResult<TalentRowResult>>> SearchTalentAsync(TalentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: InvitationLimits.SearchMaxLength);
            parameters.Add(Params.Common.PlaceKind, query.PlaceKind, DbType.Byte);
            parameters.Add(Params.Talent.PlaceId, query.PlaceId, DbType.Int32);
            parameters.Add(Params.Common.SkillIds, query.SkillsJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.EmploymentTypeIds, query.EmploymentTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.WorkplaceTypeIds, query.WorkplaceTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Talent.SkillsMax, InvitationLimits.SearchSkillsMax, DbType.Int32);
            parameters.Add(Params.Talent.SearchMaxRows, InvitationLimits.SearchMaxRows, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.TalentSearchManage, parameters, async grid =>
            {
                var read = new TalentReadResult<PagedResult<TalentRowResult>> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)TalentStatus.Done)
                {
                    List<TalentRowResult> rows = [.. await grid.ReadAsync<TalentRowResult>()];
                    var skills = (await grid.ReadAsync<TalentNameRowResult>()).ToLookup(row => row.AccountId, row => row.Name);
                    var employmentTypes = (await grid.ReadAsync<TalentNameRowResult>()).ToLookup(row => row.AccountId, row => row.Name);
                    var workplaceTypes = (await grid.ReadAsync<TalentNameRowResult>()).ToLookup(row => row.AccountId, row => row.Name);
                    rows.ForEach(row =>
                    {
                        row.Skills = [.. skills[row.Id]];
                        row.EmploymentTypeNames = [.. employmentTypes[row.Id]];
                        row.WorkplaceTypeNames = [.. workplaceTypes[row.Id]];
                    });
                    read.Data = new PagedResult<TalentRowResult> { Items = rows, TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the profile of one person in reach; the procedure records the opening and counts the caps under the unit's lock and the poster's row lock.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_TalentSearch_Manage with ActionId 3 (DefaultNumber.Three) with the caps of InvitationLimits (per account and per unit) through
        /// QueryMultipleAsync: the Result, the person with the profile JSON, the wanted employment and workplace types, the Places I Would Work, the unit's
        /// invitations to the person.
        /// </remarks>
        /// <param name="id">The person's account id.</param>
        /// <returns>The Result and the profile (null when refused).</returns>
        public async Task<TalentReadResult<TalentProfileResult>> GetTalentProfileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Talent.ViewsMax, InvitationLimits.ProfileViewsMax, DbType.Int32);
            parameters.Add(Params.Talent.UnitViewsMax, InvitationLimits.ProfileViewsUnitMax, DbType.Int32);
            parameters.Add(Params.Talent.ViewWindowHours, InvitationLimits.ProfileViewWindowHours, DbType.Int32);
            parameters.Add(Params.Talent.ViewRetentionDays, InvitationLimits.ProfileViewRetentionDays, DbType.Int32);
            parameters.Add(Params.Talent.ViewCleanupBatch, InvitationLimits.ProfileViewCleanupBatch, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.TalentSearchManage, parameters, async grid =>
            {
                var read = new TalentReadResult<TalentProfileResult> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)TalentStatus.Done)
                {
                    var person = await grid.ReadFirstOrDefaultAsync<TalentPersonRowResult>();
                    var preferences = new TalentPreferencesResult
                    {
                        EmploymentTypes = [.. await grid.ReadAsync<string>()],
                        WorkplaceTypes = [.. await grid.ReadAsync<string>()],
                        Places = [.. await grid.ReadAsync<TalentPlaceResult>()]
                    };
                    List<InvitationRowResult> invitations = [.. await grid.ReadAsync<InvitationRowResult>()];
                    read.Data = person is null ? null : new TalentProfileResult
                    {
                        Id = person.Id,
                        Reach = person.Reach,
                        ProfileUpdatedAt = person.ProfileUpdatedAt,
                        ProfileJson = person.Profile,
                        Preferences = preferences,
                        Invitations = invitations
                    };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the invite form of one person.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the Result, the person's name,
        /// one page of the unit's Open jobs with CanInvite and Reason, the total.
        /// </remarks>
        /// <param name="query">The person, the title search and the paging.</param>
        /// <returns>The Result and the form (null when refused).</returns>
        public async Task<TalentReadResult<InviteJobsResult>> GetInviteJobsAsync(TalentInviteJobQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Talent.SeekerId, query.SeekerId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: InvitationLimits.SearchMaxLength);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InvitationManage, parameters, async grid =>
            {
                var read = new TalentReadResult<InviteJobsResult> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)TalentStatus.Done)
                {
                    read.Data = new InviteJobsResult
                    {
                        SeekerName = await grid.ReadFirstOrDefaultAsync<string>() ?? string.Empty,
                        Page = new PagedResult<InviteJobResult> { Items = [.. await grid.ReadAsync<InviteJobResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }
                    };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the unit's invitations with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 5 (DefaultNumber.Five) through QueryMultipleAsync: the Result, the page, the
        /// total. The search and the sort are typed parameters; the procedure maps the sort to fixed expressions.
        /// </remarks>
        /// <param name="query">The job, the status, the search, the sort and the paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        public async Task<TalentReadResult<PagedResult<SentInvitationResult>>> GetSentInvitationsAsync(TalentSentInvitationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.JobId, query.JobId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: InvitationLimits.SearchMaxLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InvitationManage, parameters, async grid =>
            {
                var read = new TalentReadResult<PagedResult<SentInvitationResult>> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)TalentStatus.Done)
                {
                    read.Data = new PagedResult<SentInvitationResult> { Items = [.. await grid.ReadAsync<SentInvitationResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a person in reach to apply for an Open job of the unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 1 (DefaultNumber.One) with the limits of InvitationLimits: the unit lock, the
        /// person's rows, the checks, the invitation and the kind-10 notice in one transaction.
        /// </remarks>
        /// <param name="input">The person, the job and the note.</param>
        /// <returns>The new invitation id, or a TalentStatus code.</returns>
        public async Task<TalentResult> InviteToApplyAsync(InvitationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Talent.SeekerId, input.SeekerId, DbType.Int32);
            parameters.Add(Params.Common.JobId, input.JobId, DbType.Int32);
            parameters.Add(Params.Talent.Message, input.Message, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Talent.MessageMaxLength, InvitationLimits.MessageMaxLength, DbType.Int32);
            parameters.Add(Params.Talent.PerPosterMax, InvitationLimits.PerPosterMax, DbType.Int32);
            parameters.Add(Params.Talent.PerUnitMax, InvitationLimits.PerUnitMax, DbType.Int32);
            parameters.Add(Params.Talent.RateWindowHours, InvitationLimits.RateWindowHours, DbType.Int32);
            parameters.Add(Params.Talent.PerPersonUnitMax, InvitationLimits.PerPersonUnitMax, DbType.Int32);
            parameters.Add(Params.Talent.PersonUnitWindowDays, InvitationLimits.PersonUnitWindowDays, DbType.Int32);
            parameters.Add(Params.Talent.PerPersonMax, InvitationLimits.PerPersonMax, DbType.Int32);
            parameters.Add(Params.Talent.PersonWindowDays, InvitationLimits.PersonWindowDays, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<TalentResult>(StoredProcedure.InvitationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a Pending invitation of the unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 3 (DefaultNumber.Three): under the invitation row lock; the person's unread
        /// kind-10 notice of the job is deleted in the same transaction.
        /// </remarks>
        /// <param name="id">The invitation id.</param>
        /// <returns>1, or a TalentStatus code.</returns>
        public async Task<TalentResult> WithdrawInvitationAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<TalentResult>(StoredProcedure.InvitationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
