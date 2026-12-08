namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Applicant
{
    /// <summary>
    /// Dapper implementation of IApplicantRepository: JobPortal.usp_Applicant_Manage on optionccom_parish. The account is always UserContextData.UserId; the
    /// procedure derives the posting unit from it and reaches an application only through a job of that unit.
    /// </summary>
    public class ApplicantRepository(IDapperHandler dapperHandler, UserContextData userContext): IApplicantRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the job and the count of each status.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Applicant_Manage with ActionId 3 (DefaultNumber.Three) through QueryMultipleAsync: the job, then the five counts.
        /// No job row means the job is not of the unit.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>The counts, or null.</returns>
        public async Task<ApplicantCountsResult?> GetApplicantCountsAsync(int jobId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.JobId, jobId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicantManage, parameters, async grid =>
            {
                var job = await grid.ReadFirstOrDefaultAsync<ApplicantCountsResult>();
                List<ApplicantStatusCountResult> counts = [.. await grid.ReadAsync<ApplicantStatusCountResult>()];
                job?.Counts = counts;
                return job;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the applicants of a job with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Applicant_Manage with ActionId 5 (DefaultNumber.Five) through QueryMultipleAsync: the Result, the page, the total.
        /// The search and the sort are passed as typed parameters; the procedure maps the sort to fixed statements.
        /// </remarks>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>The Result and the page.</returns>
        public async Task<HiringPageResult<ApplicantRowResult>> GetApplicantsAsync(ApplicantQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.JobId, query.JobId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.NotQualified, query.NotQualified, DbType.Boolean);
            parameters.Add(Params.Applicant.NotViewed, query.NotViewed, DbType.Boolean);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: HiringLimits.SearchMaxLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicantManage, parameters, async grid => new HiringPageResult<ApplicantRowResult>
            {
                Result = await grid.ReadSingleAsync<int>(),
                Page = new PagedResult<ApplicantRowResult>
                {
                    Items = [.. await grid.ReadAsync<ApplicantRowResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                }
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one applicant; the procedure marks it viewed on the first open.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Applicant_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the application, the résumé,
        /// the answers, the chosen options (put under their answer), the history, the notes, the interviews. A file answer's id and name are put into its File.
        /// No application row means it is not of the unit.
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>The applicant, or null.</returns>
        public async Task<ApplicantResult?> GetApplicantAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicantManage, parameters, async grid =>
            {
                var applicant = await grid.ReadFirstOrDefaultAsync<ApplicantResult>();
                var resume = await grid.ReadFirstOrDefaultAsync<ApplicantResumeResult>();
                List<ApplicantAnswerResult> answers = [.. await grid.ReadAsync<ApplicantAnswerResult>()];
                var options = (await grid.ReadAsync<ApplicantOptionResult>()).ToLookup(option => option.QuestionId);
                answers.ForEach(answer =>
                {
                    answer.Options = [.. options[answer.QuestionId]];
                    answer.File = answer.FileId is null ? null : new ApplicantFileRefResult { FileId = answer.FileId.Value, DisplayName = answer.FileDisplayName ?? string.Empty };
                });
                List<ApplicantHistoryResult> history = [.. await grid.ReadAsync<ApplicantHistoryResult>()];
                List<ApplicantNoteResult> notes = [.. await grid.ReadAsync<ApplicantNoteResult>()];
                List<PosterInterviewResult> interviews = [.. await grid.ReadAsync<PosterInterviewResult>()];
                if (applicant is not null)
                {
                    applicant.Resume = resume;
                    applicant.Answers = answers;
                    applicant.History = history;
                    applicant.Notes = notes;
                    applicant.Interviews = interviews;
                }

                return applicant;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored file of an applicant; the procedure marks the application viewed when the file is served.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Applicant_Manage with ActionId 6 (DefaultNumber.Six): one row or none (another unit, another application's file,
        /// a withdrawn application).
        /// </remarks>
        /// <param name="applicationId">The application id.</param>
        /// <param name="fileId">The file id.</param>
        /// <returns>The file row, or null.</returns>
        public async Task<ApplicantFileResult?> GetApplicantFileAsync(int applicationId, int fileId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, applicationId, DbType.Int32);
            parameters.Add(Params.Applicant.FileId, fileId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ApplicantFileResult>(StoredProcedure.ApplicantManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a standalone note of the unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Applicant_Manage with ActionId 1 (DefaultNumber.One) with the limits of HiringLimits (note length, 200 notes).
        /// </remarks>
        /// <param name="input">The application and the note.</param>
        /// <returns>The new note id, or a HiringStatus code.</returns>
        public async Task<HiringResult> AddApplicantNoteAsync(ApplicantNoteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.ApplicationId, DbType.Int32);
            parameters.Add(Params.Common.Note, input.Note, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.NoteMaxLength, HiringLimits.NoteMaxLength, DbType.Int32);
            parameters.Add(Params.Applicant.NotesMax, HiringLimits.NotesMax, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.ApplicantManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the status of an application of the unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Applicant_Manage with ActionId 2 (DefaultNumber.Two): under the Application row lock, against the expected status;
        /// the history, the note, the interview cancellations and the seeker's notice in one transaction.
        /// </remarks>
        /// <param name="input">The application, the expected and the new status, the optional note.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        public async Task<HiringResult> ChangeApplicantStatusAsync(ApplicantStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.ApplicationId, DbType.Int32);
            parameters.Add(Params.Applicant.ExpectedStatus, input.ExpectedStatus, DbType.Byte);
            parameters.Add(Params.Common.Status, input.NewStatus, DbType.Byte);
            parameters.Add(Params.Common.Note, input.Note, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.NoteMaxLength, HiringLimits.NoteMaxLength, DbType.Int32);
            parameters.Add(Params.Applicant.NotesMax, HiringLimits.NotesMax, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.ApplicantManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
