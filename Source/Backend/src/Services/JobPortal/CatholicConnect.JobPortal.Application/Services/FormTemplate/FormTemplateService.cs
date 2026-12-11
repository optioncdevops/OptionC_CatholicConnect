namespace CatholicConnect.JobPortal.Application.Services.FormTemplate
{
    /// <summary>
    /// The application form templates of the poster's unit (phase JP1b, PHASE.md section 2).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the Form Templates page and of Save as Template: maps the procedure outcomes (JobManageStatus) to catalog messages and status codes.
    /// - The account is the token's (UserContextData.UserId); the procedure derives the poster's unit from it and scopes every action to that unit, so a template
    ///   of another unit answers "Form template not found.".
    /// </summary>
    public class FormTemplateService(IFormTemplateRepository repository, UserContextData userContext, ILogger<FormTemplateService> logger): IFormTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the form templates of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Form Templates page and the template picker of the Application Form step.
        /// Request Flow: FormTemplateController.GetFormTemplates() -> FormTemplateService.GetFormTemplatesAsync() -> IFormTemplateRepository.GetFormTemplatesAsync().
        /// Validation Details: FormTemplateQueryDTOValidator ran before the action (paging and the sort whitelist Name, UpdatedAt).
        /// Business Logic: Paged, sorted and searched (name prefix) in SQL with the total count.
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult of FormTemplateListResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, name search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetFormTemplatesAsync(FormTemplateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetFormTemplatesAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.FormTemplateListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one form template of the poster's unit with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Template, and Use Template on the Application Form step.
        /// Request Flow: FormTemplateController.GetFormTemplate() -> FormTemplateService.GetFormTemplateAsync() -> IFormTemplateRepository.GetFormTemplateAsync().
        /// Business Logic: A template of another unit, a deleted template or an unknown id answers NotFound.
        /// Response Details: Success with "Data retrieved successfully." and the FormTemplateResult; NotFound with "Form template not found."; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="id">The template id.</param>
        /// <returns>ResultArgs with the FormTemplateResult, or NotFound.</returns>
        public async Task<ResultArgs> GetFormTemplateAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var template = await repository.GetFormTemplateAsync(id);
                (result.StatusCode, result.StatusMessage) = template is null ? (ErrorCodes.NotFound, JobPortalMessages.FormTemplateNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = template;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.FormTemplateFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new template.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Add Template, and Save as Template on the Application Form step.
        /// Request Flow: FormTemplateController.SaveFormTemplate() -> FormTemplateService.SaveFormTemplateAsync() -> IFormTemplateRepository.SaveFormTemplateAsync().
        /// Validation Details: FormTemplateDTOValidator ran before the action; the procedure checks every rule again.
        /// Business Logic: The name is unique among the live templates of the unit (checked under a range lock).
        /// Response Details: Created with "Saved successfully." and the new id; Forbidden; Conflict for a name taken; UnprocessableEntity for an invalid form;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The name, modes and questions.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        public async Task<ResultArgs> SaveFormTemplateAsync(FormTemplateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveFormTemplateAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.FormInvalid),
                    JobManageStatus.NameTaken => (ErrorCodes.Conflict, JobPortalMessages.FormTemplateNameTaken),
                    JobManageStatus.Done or JobManageStatus.NotFound or JobManageStatus.HiringNotAllowed or JobManageStatus.WrongState or JobManageStatus.ClosingDatePassed or JobManageStatus.FormLocked or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result > 0 ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.FormTemplateSaveFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a template and replaces its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Edit Template.
        /// Request Flow: FormTemplateController.UpdateFormTemplate() -> FormTemplateService.UpdateFormTemplateAsync() -> IFormTemplateRepository.UpdateFormTemplateAsync().
        /// Validation Details: FormTemplateUpdateDTOValidator ran before the action; the procedure checks every rule again.
        /// Business Logic: Only a live template of the poster's unit; the name stays unique among the unit's live templates; the questions are written again.
        /// Response Details: Success with "Updated successfully." and the template id; Forbidden; NotFound; Conflict for a name taken; UnprocessableEntity for an
        /// invalid form; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The template id, name, modes and questions.</param>
        /// <returns>ResultArgs with the template id, or the refusal.</returns>
        public async Task<ResultArgs> UpdateFormTemplateAsync(FormTemplateUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UpdateFormTemplateAsync(input);
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)saved.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.FormTemplateNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.FormInvalid),
                    JobManageStatus.NameTaken => (ErrorCodes.Conflict, JobPortalMessages.FormTemplateNameTaken),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.WrongState or JobManageStatus.ClosingDatePassed or JobManageStatus.FormLocked or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)JobManageStatus.Done ? input.Id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.FormTemplateFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a template of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on the Form Templates page.
        /// Request Flow: FormTemplateController.DeleteFormTemplate() -> FormTemplateService.DeleteFormTemplateAsync() -> IFormTemplateRepository.DeleteFormTemplateAsync().
        /// Business Logic: The row is soft-deleted; the jobs whose forms were copied from it keep their own copies.
        /// Response Details: Success with "Deleted successfully."; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The template id.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> DeleteFormTemplateAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                var deleted = await repository.DeleteFormTemplateAsync(id);
                (result.StatusCode, result.StatusMessage) = (JobManageStatus)deleted.Result switch
                {
                    JobManageStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                    JobManageStatus.NotFound => (ErrorCodes.NotFound, JobPortalMessages.FormTemplateNotFound),
                    JobManageStatus.NotPoster => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    JobManageStatus.HiringNotAllowed or JobManageStatus.WrongState or JobManageStatus.ClosingDatePassed or JobManageStatus.LookupInvalid or JobManageStatus.FormLocked or JobManageStatus.NameTaken or JobManageStatus.AudienceMissing or JobManageStatus.AudienceNotAllowed or JobManageStatus.AudienceGroupNotAllowed or JobManageStatus.AudienceChanged => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                };
                result.ResultData = deleted.Result == (int)JobManageStatus.Done ? id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.FormTemplateFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
