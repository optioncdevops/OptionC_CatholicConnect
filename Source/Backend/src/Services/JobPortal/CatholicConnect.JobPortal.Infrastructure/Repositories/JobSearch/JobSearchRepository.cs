namespace CatholicConnect.JobPortal.Infrastructure.Repositories.JobSearch
{
    /// <summary>
    /// Dapper implementation of IJobSearchRepository: JobPortal.usp_JobSearch_Manage on optionccom_parish. The account is always UserContextData.UserId; the
    /// procedure reads every job through JobPortal.fn_VisibleJob of that account.
    /// </summary>
    public class JobSearchRepository(IDapperHandler dapperHandler, UserContextData userContext): IJobSearchRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the filter choices of Find Jobs.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobSearch_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: the categories, the employment
        /// types, the workplace types, the dioceses (each Id and Name).
        /// </remarks>
        /// <returns>The filter choices.</returns>
        public async Task<JobFiltersResult> GetJobFiltersAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobSearchManage, parameters, async grid => new JobFiltersResult
            {
                Categories = [.. await grid.ReadAsync<OptionResult>()],
                EmploymentTypes = [.. await grid.ReadAsync<OptionResult>()],
                WorkplaceTypes = [.. await grid.ReadAsync<OptionResult>()],
                Dioceses = [.. await grid.ReadAsync<OptionResult>()]
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of Find Jobs with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobSearch_Manage with ActionId 2 (DefaultNumber.Two) through QueryMultipleAsync: the page of cards, then the total
        /// count. The id lists travel as JSON arrays; the sort value is matched against the procedure's CASE whitelist ("1", "2", "3").
        /// </remarks>
        /// <param name="query">The search, the filters, the paging and the sort.</param>
        /// <returns>The page of job cards.</returns>
        public async Task<PagedResult<JobCardResult>> FindJobsAsync(FindJobsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: JobSearchLimits.SearchMaxLength);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.EmploymentTypeIds, query.EmploymentTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.WorkplaceTypeIds, query.WorkplaceTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.HiringKind, query.HiringKind, DbType.Byte);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.JobSearch.PostedWithinDays, query.PostedWithinDays, DbType.Int32);
            parameters.Add(Params.JobSearch.ClosingWithinDays, query.ClosingWithinDays, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobSearchManage, parameters, async grid => new PagedResult<JobCardResult>
            {
                Items = [.. await grid.ReadAsync<JobCardResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the job page of a visible job and records Recently Viewed.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobSearch_Manage with ActionId 3 (DefaultNumber.Three) through QueryMultipleAsync: the job, the employer, the apply
        /// information, the seeker's marks, the skills, the languages, the requirements, the similar jobs. No job row means the job is out of reach.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The job page, or null.</returns>
        public async Task<JobDetailResult?> GetJobDetailAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobSearchManage, parameters, async grid =>
            {
                var job = await grid.ReadFirstOrDefaultAsync<JobDetailResult>();
                var employer = await grid.ReadFirstOrDefaultAsync<EmployerProfileResult>();
                var apply = await grid.ReadFirstOrDefaultAsync<JobApplyInfoResult>();
                var mine = await grid.ReadFirstOrDefaultAsync<JobMineResult>();
                List<OptionResult> skills = [.. await grid.ReadAsync<OptionResult>()];
                List<string> languages = [.. await grid.ReadAsync<string>()];
                List<string> requirements = [.. await grid.ReadAsync<string>()];
                List<JobCardResult> similarJobs = [.. await grid.ReadAsync<JobCardResult>()];
                if (job is not null)
                {
                    job.Employer = employer ?? new EmployerProfileResult();
                    job.Apply = apply ?? new JobApplyInfoResult();
                    job.Mine = mine ?? new JobMineResult();
                    job.Skills = skills;
                    job.Languages = languages;
                    job.Requirements = requirements;
                    job.SimilarJobs = similarJobs;
                }

                return job;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads an employer that has a job the seeker may see.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobSearch_Manage with ActionId 4 (DefaultNumber.Four); no row when the unit has no job the seeker may see.
        /// </remarks>
        /// <param name="key">The posting unit.</param>
        /// <returns>The employer, or null.</returns>
        public async Task<EmployerProfileResult?> GetEmployerAsync(EmployerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.JobSearch.UnitKind, key.UnitKind, DbType.Byte);
            parameters.Add(Params.JobSearch.UnitId, key.UnitId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<EmployerProfileResult>(StoredProcedure.JobSearchManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the jobs of an employer the seeker may see with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobSearch_Manage with ActionId 5 (DefaultNumber.Five) through QueryMultipleAsync: the page of cards (newest
        /// first), then the total count.
        /// </remarks>
        /// <param name="query">The posting unit and the paging.</param>
        /// <returns>The page of job cards.</returns>
        public async Task<PagedResult<JobCardResult>> GetEmployerJobsAsync(EmployerJobsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.JobSearch.UnitKind, query.UnitKind, DbType.Byte);
            parameters.Add(Params.JobSearch.UnitId, query.UnitId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobSearchManage, parameters, async grid => new PagedResult<JobCardResult>
            {
                Items = [.. await grid.ReadAsync<JobCardResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored files of a visible job.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobSearch_Manage with ActionId 6 (DefaultNumber.Six); no row when the job is out of reach.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The stored names, or null.</returns>
        public async Task<JobFilesResult?> GetJobFilesAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<JobFilesResult>(StoredProcedure.JobSearchManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored logo of an employer that has a job the seeker may see.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobSearch_Manage with ActionId 7 (DefaultNumber.Seven); no row when the unit has no job the seeker may see, a row
        /// with a null name when it has no logo.
        /// </remarks>
        /// <param name="key">The posting unit.</param>
        /// <returns>The stored name, or null.</returns>
        public async Task<EmployerLogoResult?> GetEmployerLogoAsync(EmployerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.JobSearch.UnitKind, key.UnitKind, DbType.Byte);
            parameters.Add(Params.JobSearch.UnitId, key.UnitId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<EmployerLogoResult>(StoredProcedure.JobSearchManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of Jobs for You with the reasons of each job.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobForYou_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: HasSignals, the page (the card
        /// columns and the flat reason columns, put into each row's Reasons here), the total count. The order is the ranking of the procedure.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>HasSignals and the page.</returns>
        public async Task<JobsForYouResult> GetJobsForYouAsync(SeekerPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobForYouManage, parameters, async grid =>
            {
                var result = new JobsForYouResult { HasSignals = await grid.ReadSingleAsync<bool>() };
                List<JobForYouCardResult> items = [.. await grid.ReadAsync<JobForYouCardResult>()];
                items.ForEach(item => item.Reasons = new JobForYouReasonsResult
                {
                    SkillMatches = item.SkillMatches,
                    EmploymentType = item.EmploymentTypeMatch,
                    WorkplaceType = item.WorkplaceTypeMatch,
                    Place = item.PlaceMatch,
                    IsNew = item.IsNew
                });
                result.Page = new PagedResult<JobForYouCardResult> { Items = items, TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize };
                return result;
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods
    }
}
