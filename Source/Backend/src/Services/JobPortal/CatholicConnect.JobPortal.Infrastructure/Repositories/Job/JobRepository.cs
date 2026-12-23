namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Job
{
    /// <summary>
    /// Dapper implementation of IJobRepository: JobPortal.usp_Job_Manage on optionccom_parish. The account is always UserContextData.UserId (the validated token);
    /// the procedure derives the poster's unit from it and scopes every action to that unit.
    /// </summary>
    public class JobRepository(IDapperHandler dapperHandler, UserContextData userContext): IJobRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the options of the job form.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 12 (DefaultNumber.Twelve) through QueryMultipleAsync: the hiring units, then the categories,
        /// employment types, workplace types, experience levels, education levels and the listed skills (JP1c, script 698).
        /// </remarks>
        /// <returns>The options; HiringUnits is empty when the account is not a current Poster.</returns>
        public async Task<JobOptionsResult> GetJobOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobManage, parameters, async grid => new JobOptionsResult
            {
                HiringUnits = [.. await grid.ReadAsync<HiringUnitResult>()],
                Categories = [.. await grid.ReadAsync<OptionResult>()],
                EmploymentTypes = [.. await grid.ReadAsync<OptionResult>()],
                WorkplaceTypes = [.. await grid.ReadAsync<OptionResult>()],
                ExperienceLevels = [.. await grid.ReadAsync<OptionResult>()],
                EducationLevels = [.. await grid.ReadAsync<OptionResult>()],
                Skills = [.. await grid.ReadAsync<OptionResult>()]
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of My Jobs with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 5 (DefaultNumber.Five) through QueryMultipleAsync: the page, then the total count. The search
        /// is a title prefix (the procedure escapes the wildcards); the sort name is matched against the procedure's whitelist.
        /// </remarks>
        /// <param name="query">The paging, search, sort and state filter.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<JobListResult>> GetMyJobsAsync(JobQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Job.State, query.State, DbType.Byte);
            parameters.Add(Params.Job.UtcOffsetMinutes, query.UtcOffsetMinutes, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobManage, parameters, async grid => new PagedResult<JobListResult>
            {
                Items = [.. await grid.ReadAsync<JobListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one job of the poster's unit with its lists.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the job, then its skills (id, name,
        /// still listed), languages and requirements. No job row means the job is not one of the poster's unit.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The job, or null.</returns>
        public async Task<JobResult?> GetJobAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobManage, parameters, async grid =>
            {
                var job = await grid.ReadFirstOrDefaultAsync<JobResult>();
                var skills = await grid.ReadAsync<JobSkillResult>();
                var languages = await grid.ReadAsync<string>();
                var requirements = await grid.ReadAsync<string>();
                job?.Skills = [.. skills];
                job?.Languages = [.. languages];
                job?.Requirements = [.. requirements];
                job?.HasCover = job.CoverFileName is not null;        // ActionId 4 returns the stored name (kept out of the answer), not the list's HasCover column
                return job;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the application form of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobForm_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: the job (JobId, IsLocked), then its
        /// questions in order, then their options in order, which are put under their question. No job row means the job is not one of the poster's unit.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The form, or null.</returns>
        public async Task<JobFormResult?> GetJobFormAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobFormManage, parameters, async grid =>
            {
                var form = await grid.ReadFirstOrDefaultAsync<JobFormResult>();
                List<FormQuestionResult> questions = [.. await grid.ReadAsync<FormQuestionResult>()];
                var options = (await grid.ReadAsync<FormOptionResult>()).ToLookup(option => option.QuestionId);
                questions.ForEach(question => question.Options = [.. options[question.Id]]);
                form?.Questions = questions;
                return form;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the audience of a job of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAudience_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: the job (JobId, OpenToMovers,
        /// AnyPlace), then its places with their names, sorted by kind, name and id (Everyone is the one row { 0, 0, "Everyone" }), then its groups with their names
        /// (phase JP8; sorted by the kind's order, name and id), then the active kinds of group. No job row means the job is not one of the poster's unit.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The audience, or null.</returns>
        public async Task<JobAudienceResult?> GetJobAudienceAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobAudienceManage, parameters, async grid =>
            {
                var audience = await grid.ReadFirstOrDefaultAsync<JobAudienceResult>();
                List<AudiencePlaceResult> places = [.. await grid.ReadAsync<AudiencePlaceResult>()];
                List<AudienceGroupResult> groups = [.. await grid.ReadAsync<AudienceGroupResult>()];
                List<AudienceGroupKindResult> kinds = [.. await grid.ReadAsync<AudienceGroupKindResult>()];
                audience?.Places = places;
                audience?.Groups = groups;
                audience?.GroupKinds = kinds;
                return audience;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the places the poster may choose for an audience.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAudience_Manage with ActionId 3 (DefaultNumber.Three) through QueryMultipleAsync: the page, then the total count.
        /// The search is a name prefix (the procedure escapes the wildcards); the places are always sorted by name, then id. A Parish Poster gets only its own
        /// diocese, parish and school.
        /// </remarks>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<AudiencePlaceResult>> GetAudiencePlacesAsync(AudiencePlaceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PlaceKind, query.PlaceKind, DbType.Byte);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobAudienceManage, parameters, async grid => new PagedResult<AudiencePlaceResult>
            {
                Items = [.. await grid.ReadAsync<AudiencePlaceResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the groups of one kind the poster may choose for an audience.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAudience_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the Result (1, -2 not a Poster,
        /// -6 a kind without choices), the page, then the total count. The search is a name prefix (a congregation also by its abbreviation; the procedure escapes
        /// the wildcards); the groups are always sorted by name, then id. A Parish Poster gets only the groups of its own diocese.
        /// </remarks>
        /// <param name="query">The kind of group, the optional diocese, the paging and the search.</param>
        /// <returns>The Result code and the page.</returns>
        public async Task<AudienceGroupPageResult> GetAudienceGroupsAsync(AudienceGroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Job.GroupKind, query.GroupKind, DbType.Byte);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobAudienceManage, parameters, async grid => new AudienceGroupPageResult
            {
                Result = await grid.ReadSingleAsync<int>(),
                Page = new PagedResult<AudienceGroupResult> { Items = [.. await grid.ReadAsync<AudienceGroupResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a Draft or updates a job, with its lists, in one procedure call and one transaction.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 1 (DefaultNumber.One) for a JobDTO, or ActionId 2 (DefaultNumber.Two) and the id for a
        /// JobUpdateDTO. The skill ids, languages and requirements travel as JSON arrays (the procedure checks the skill ids: listed, or already on the job on an
        /// update; else -6); the rich text parts are passed as already sanitised by the service.
        /// </remarks>
        /// <param name="input">The job fields; a JobUpdateDTO names the job to update.</param>
        /// <returns>The outcome: the new id or 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> SaveJobAsync(JobDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, input is JobUpdateDTO ? (int)DefaultNumber.Two : (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, (input as JobUpdateDTO)?.Id, DbType.Int32);
            parameters.Add(Params.Common.HiringKind, input.HiringKind, DbType.Byte);
            parameters.Add(Params.Job.HiringId, input.HiringId, DbType.Int32);
            parameters.Add(Params.Job.CuriaOffice, input.CuriaOffice, DbType.String, size: JobLimits.CuriaOfficeMaxLength);
            parameters.Add(Params.Job.Title, input.Title, DbType.String, size: JobLimits.TitleMaxLength);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Job.EmploymentTypeId, input.EmploymentTypeId, DbType.Byte);
            parameters.Add(Params.Job.Openings, input.Openings, DbType.Int16);
            parameters.Add(Params.Job.AboutRole, input.AboutRole, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.Responsibilities, input.Responsibilities, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.RequiredQualifications, input.RequiredQualifications, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.PreferredQualifications, input.PreferredQualifications, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.Benefits, input.Benefits, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.ExperienceLevelId, input.ExperienceLevelId, DbType.Byte);
            parameters.Add(Params.Job.EducationLevelId, input.EducationLevelId, DbType.Byte);
            parameters.Add(Params.Job.WorkplaceTypeId, input.WorkplaceTypeId, DbType.Byte);
            parameters.Add(Params.Common.Location, input.Location, DbType.String, size: JobLimits.LocationMaxLength);
            parameters.Add(Params.Job.SalaryFrom, input.SalaryFrom, DbType.Decimal, precision: JobLimits.SalaryPrecision, scale: JobLimits.SalaryScale);
            parameters.Add(Params.Job.SalaryTo, input.SalaryTo, DbType.Decimal, precision: JobLimits.SalaryPrecision, scale: JobLimits.SalaryScale);
            parameters.Add(Params.Job.CurrencyCode, input.CurrencyCode, DbType.AnsiStringFixedLength, size: JobLimits.DefaultCurrency.Length);
            parameters.Add(Params.Job.SalaryPer, input.SalaryPer, DbType.Byte);
            parameters.Add(Params.Job.ShowSalary, input.ShowSalary, DbType.Boolean);
            parameters.Add(Params.Job.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Job.ClosingDate, input.ClosingDate, DbType.Date);
            parameters.Add(Params.Job.ContactName, input.ContactName, DbType.String, size: JobLimits.ContactNameMaxLength);
            parameters.Add(Params.Job.ContactEmail, input.ContactEmail, DbType.String, size: JobLimits.ContactEmailMaxLength);
            parameters.Add(Params.Job.ContactPhone, input.ContactPhone, DbType.String, size: JobLimits.ContactPhoneMaxLength);
            parameters.Add(Params.Job.ApplyMethod, input.ApplyMethod, DbType.Byte);
            parameters.Add(Params.Job.ApplyUrl, input.ApplyUrl, DbType.String, size: JobLimits.ApplyUrlMaxLength);
            parameters.Add(Params.Common.ResumeMode, input.ResumeMode, DbType.Byte);
            parameters.Add(Params.Common.CoverLetterMode, input.CoverLetterMode, DbType.Byte);
            parameters.Add(Params.Common.SkillIds, CommonMethods.SerializeObject(input.SkillIds), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.Languages, CommonMethods.SerializeObject(input.Languages), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.Requirements, CommonMethods.SerializeObject(input.Requirements), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Publishes a Draft or re-schedules a Scheduled job.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 6 (DefaultNumber.Six); a null or past moment publishes now.
        /// </remarks>
        /// <param name="input">The job and the publish moment.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> PublishJobAsync(JobPublishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Job.PublishAt, input.PublishAt is null ? null : ConversionHelper.ToUtc(input.PublishAt.Value), DbType.DateTime2);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Closes a Scheduled or Open job.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 7 (DefaultNumber.Seven).
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> CloseJobAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reopens a Closed job with a new closing date.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 8 (DefaultNumber.Eight).
        /// </remarks>
        /// <param name="input">The job and the new closing date.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> ReopenJobAsync(JobReopenDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Job.ClosingDate, input.ClosingDate, DbType.Date);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Duplicates a job as a new Draft without its files.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 9 (DefaultNumber.Nine); the source's file names come back for the service to copy.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The new id with the source's file names, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> DuplicateJobAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets or removes the cover photo or the job-description file of a job.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 10 (DefaultNumber.Ten) for the cover photo or ActionId 11 (DefaultNumber.Eleven) for the
        /// job-description file; the replaced name comes back for the service to remove.
        /// </remarks>
        /// <param name="input">The job, the kind of file, the stored name (null removes it) and the shown title.</param>
        /// <returns>The outcome: 1 with the replaced file name, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> SetJobFileAsync(JobStoredFileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, input.IsCover ? (int)DefaultNumber.Ten : (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.JobId, DbType.Int32);
            parameters.Add(Params.Common.FileName, input.FileName, DbType.String, size: JobLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Job.FileTitle, input.FileTitle, DbType.String, size: JobLimits.UploadNameMaxLength);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the application form of a job with the question set sent.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobForm_Manage with ActionId 2 (DefaultNumber.Two). The questions travel as one JSON array built with
        /// System.Text.Json from FormQuestionDTO and FormOptionDTO (FormQuestionsDTO.ToSqlJson, texts trimmed like the procedure trims them); the property names
        /// (Id, Kind, Text, HelpText, IsRequired, Options; Id, Text, IsScreenOut) are the paths JobPortal.fn_FormQuestion and fn_FormQuestionOption read. The
        /// procedure refuses a set over its length limit before parsing it (script 695), then checks every rule again, the job's state and the lock, in one
        /// transaction.
        /// </remarks>
        /// <param name="input">The job and its questions.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> SaveJobFormAsync(JobFormDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.JobId, DbType.Int32);
            parameters.Add(Params.Common.Questions, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobFormManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the audience of a job with the place and group sets sent and stores the OpenToMovers flag.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAudience_Manage with ActionId 2 (DefaultNumber.Two). The places travel as one JSON array built with
        /// System.Text.Json (JobAudienceDTO.ToSqlJson, property names PlaceKind and PlaceId), the groups as a second one (JobAudienceDTO.ToSqlGroupsJson, GroupKind
        /// and GroupId, phase JP8; a group the poster may not choose now answers -11). The procedure refuses a set over its length limit before parsing it,
        /// checks every rule again (an empty set is valid: no audience), the job's state and, for a Parish Poster, its own places, then replaces the set in one
        /// transaction and logs a change of a live job in JobPortal.JobAudienceHistory. The version read by GetJobAudience travels as @Version: a job changed
        /// since then answers -12 (script 778).
        /// </remarks>
        /// <param name="input">The job, the flag, its places, its groups and the version read.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> SaveJobAudienceAsync(JobAudienceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.JobId, DbType.Int32);
            parameters.Add(Params.Job.OpenToMovers, input.OpenToMovers, DbType.Boolean);
            parameters.Add(Params.Common.Places, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.Groups, input.ToSqlGroupsJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Job.Version, input.Version, DbType.Int64);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobAudienceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Draft (soft).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Job_Manage with ActionId 3 (DefaultNumber.Three); the job's file names come back for the service to remove.
        /// </remarks>
        /// <param name="id">The job id.</param>
        /// <returns>The outcome: 1 with the job's file names, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> DeleteJobAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.JobManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
