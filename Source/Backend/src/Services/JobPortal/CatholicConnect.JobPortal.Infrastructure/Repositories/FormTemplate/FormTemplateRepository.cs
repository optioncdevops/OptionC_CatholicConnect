namespace CatholicConnect.JobPortal.Infrastructure.Repositories.FormTemplate
{
    /// <summary>
    /// Dapper implementation of IFormTemplateRepository: JobPortal.usp_FormTemplate_Manage on optionccom_parish. The account is always UserContextData.UserId (the
    /// validated token); the procedure derives the poster's unit from it and scopes every action to that unit.
    /// </summary>
    public class FormTemplateRepository(IDapperHandler dapperHandler, UserContextData userContext): IFormTemplateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the form templates of the poster's unit with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_FormTemplate_Manage with ActionId 5 (DefaultNumber.Five) through QueryMultipleAsync: the page (with the question
        /// counts), then the total count. The search is a name prefix (the procedure escapes the wildcards); the sort name is matched against the procedure's
        /// whitelist (Name, UpdatedAt).
        /// </remarks>
        /// <param name="query">The paging, name search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<FormTemplateListResult>> GetFormTemplatesAsync(FormTemplateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormTemplateManage, parameters, async grid => new PagedResult<FormTemplateListResult>
            {
                Items = [.. await grid.ReadAsync<FormTemplateListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one form template of the poster's unit with its questions and options.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_FormTemplate_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the template, then its
        /// questions in order, then their options in order, which are put under their question. No template row means it is not a live template of the unit.
        /// </remarks>
        /// <param name="id">The template id.</param>
        /// <returns>The template, or null.</returns>
        public async Task<FormTemplateResult?> GetFormTemplateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.FormTemplateManage, parameters, async grid =>
            {
                var template = await grid.ReadFirstOrDefaultAsync<FormTemplateResult>();
                List<FormQuestionResult> questions = [.. await grid.ReadAsync<FormQuestionResult>()];
                var options = (await grid.ReadAsync<FormOptionResult>()).ToLookup(option => option.QuestionId);
                questions.ForEach(question => question.Options = [.. options[question.Id]]);
                template?.Questions = questions;
                return template;
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a template with its questions in one procedure call and one transaction.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_FormTemplate_Manage with ActionId 1 (DefaultNumber.One). The name is trimmed like the procedure trims it
        /// (ConversionHelper.TrimSqlWhitespace); the questions travel as one JSON array (FormQuestionsDTO.ToSqlJson, the same names as the job's form). The
        /// procedure refuses a set over its length limit before parsing it (script 695), ignores the ids in it, and checks every rule and the unique name again.
        /// </remarks>
        /// <param name="input">The name, modes and questions.</param>
        /// <returns>The outcome: the new id, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> SaveFormTemplateAsync(FormTemplateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Name, ConversionHelper.TrimSqlWhitespace(input.Name), DbType.String, size: FormLimits.TemplateNameMaxLength);
            parameters.Add(Params.Common.ResumeMode, input.ResumeMode, DbType.Byte);
            parameters.Add(Params.Common.CoverLetterMode, input.CoverLetterMode, DbType.Byte);
            parameters.Add(Params.Common.Questions, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.FormTemplateManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a template and replaces its questions in one procedure call and one transaction.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_FormTemplate_Manage with ActionId 2 (DefaultNumber.Two) and the template id. The name and the questions are sent
        /// as for the insert (trimmed name, FormQuestionsDTO.ToSqlJson); the procedure refuses a set over its length limit before parsing it, writes the set again
        /// (a template's question ids are its own) and checks the unique name.
        /// </remarks>
        /// <param name="input">The template id, name, modes and questions.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> UpdateFormTemplateAsync(FormTemplateUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, ConversionHelper.TrimSqlWhitespace(input.Name), DbType.String, size: FormLimits.TemplateNameMaxLength);
            parameters.Add(Params.Common.ResumeMode, input.ResumeMode, DbType.Byte);
            parameters.Add(Params.Common.CoverLetterMode, input.CoverLetterMode, DbType.Byte);
            parameters.Add(Params.Common.Questions, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.FormTemplateManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a form template of the poster's unit (soft).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_FormTemplate_Manage with ActionId 3 (DefaultNumber.Three).
        /// </remarks>
        /// <param name="id">The template id.</param>
        /// <returns>The outcome: 1, or a negative JobManageStatus.</returns>
        public async Task<JobManageResult> DeleteFormTemplateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.FormTemplateManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
