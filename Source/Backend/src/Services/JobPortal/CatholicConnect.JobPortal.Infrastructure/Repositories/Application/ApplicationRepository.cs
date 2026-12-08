namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Application
{
    /// <summary>
    /// Dapper implementation of IApplicationRepository: JobPortal.usp_Application_Manage and JobPortal.usp_ExternalApply_Manage on optionccom_parish. The account
    /// is always UserContextData.UserId.
    /// </summary>
    public class ApplicationRepository(IDapperHandler dapperHandler, UserContextData userContext): IApplicationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the apply form of a visible job with apply method 1.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Application_Manage with ActionId 3 (DefaultNumber.Three) through QueryMultipleAsync: the job, the questions, their
        /// options (put under their question), the seeker's résumés, the profile completeness items. No job row means the job is out of reach.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>The form, or null.</returns>
        public async Task<ApplyFormResult?> GetApplyFormAsync(int jobId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.JobId, jobId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicationManage, parameters, async grid =>
            {
                var form = await grid.ReadFirstOrDefaultAsync<ApplyFormResult>();
                List<ApplyQuestionResult> questions = [.. await grid.ReadAsync<ApplyQuestionResult>()];
                var options = (await grid.ReadAsync<ApplyOptionResult>()).ToLookup(option => option.QuestionId);
                questions.ForEach(question => question.Options = [.. options[question.Id]]);
                List<ResumeResult> resumes = [.. await grid.ReadAsync<ResumeResult>()];
                List<CompletenessItemResult> items = [.. await grid.ReadAsync<CompletenessItemResult>()];
                if (form is not null)
                {
                    form.Questions = questions;
                    form.Resumes = resumes;
                    form.CompletenessItems = items;
                }

                return form;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of My Applications with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Application_Manage with ActionId 5 (DefaultNumber.Five) through QueryMultipleAsync: the page (both kinds, newest
        /// first), then the total count.
        /// </remarks>
        /// <param name="query">The status filter and the paging.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MyApplicationRowResult>> GetMyApplicationsAsync(MyApplicationsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicationManage, parameters, async grid => new PagedResult<MyApplicationRowResult>
            {
                Items = [.. await grid.ReadAsync<MyApplicationRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one application of the seeker.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Application_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the application, the history,
        /// the answers, the chosen options (put under their answer as texts) and, since script 723 (phase JP5), the interviews. No application row means it is not the
        /// seeker's.
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>The application, or null.</returns>
        public async Task<MyApplicationResult?> GetMyApplicationAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicationManage, parameters, async grid =>
            {
                var application = await grid.ReadFirstOrDefaultAsync<MyApplicationResult>();
                List<ApplicationHistoryResult> history = [.. await grid.ReadAsync<ApplicationHistoryResult>()];
                List<ApplicationAnswerResult> answers = [.. await grid.ReadAsync<ApplicationAnswerResult>()];
                var options = (await grid.ReadAsync<ApplicationAnswerOptionResult>()).ToLookup(option => option.QuestionId, option => option.Text);
                answers.ForEach(answer => answer.Options = [.. options[answer.QuestionId]]);
                List<SeekerInterviewResult> interviews = [.. await grid.ReadAsync<SeekerInterviewResult>()];
                if (application is not null)
                {
                    application.History = history;
                    application.Answers = answers;
                    application.Interviews = interviews;
                }

                return application;
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an application with its answers and the files the service stored.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Application_Manage with ActionId 1 (DefaultNumber.One). The answers and the files travel as JSON arrays
        /// (ApplicationRecordDTO.AnswersJson, FilesJson); the procedure checks their lengths before reading them, then every answer against the job's questions by
        /// id, inside one transaction that holds the job row lock.
        /// </remarks>
        /// <param name="input">The job, the cover letter, the answers and the stored files.</param>
        /// <returns>The outcome.</returns>
        public async Task<ApplyOutcomeResult> ApplyAsync(ApplicationRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.JobId, input.JobId, DbType.Int32);
            parameters.Add(Params.Application.CoverLetter, input.CoverLetter, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Application.Answers, input.AnswersJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Application.Files, input.FilesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<ApplyOutcomeResult>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a click on the employer's link and reads the link.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_ExternalApply_Manage with ActionId 1 (DefaultNumber.One).
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>1 with the link, or a SeekerJobStatus code.</returns>
        public async Task<ExternalApplyResult> OpenExternalLinkAsync(int jobId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.JobId, jobId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ExternalApplyResult>(StoredProcedure.ExternalApplyManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets or clears "I applied".
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_ExternalApply_Manage with ActionId 2 (DefaultNumber.Two).
        /// </remarks>
        /// <param name="input">The job and the mark.</param>
        /// <returns>1, or a SeekerJobStatus code.</returns>
        public async Task<ExternalApplyResult> MarkExternalAppliedAsync(MarkExternalAppliedDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.JobId, input.JobId, DbType.Int32);
            parameters.Add(Params.Application.Applied, input.Applied, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<ExternalApplyResult>(StoredProcedure.ExternalApplyManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Withdraws an application of the seeker.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Application_Manage with ActionId 2 (DefaultNumber.Two), under the application row lock.
        /// </remarks>
        /// <param name="id">The application id.</param>
        /// <returns>1, or a SeekerJobStatus code.</returns>
        public async Task<SeekerResult> WithdrawApplicationAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ApplicationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
