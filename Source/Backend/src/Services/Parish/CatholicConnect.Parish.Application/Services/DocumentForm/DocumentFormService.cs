namespace CatholicConnect.Parish.Application.Services.DocumentForm
{
    /// <summary>
    /// Business-logic implementation of IDocumentFormService for the Parish microservice (phase DC3).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the online forms of the Document Library: only the parish Admin (role 1) and the Pastor (role 6) of the token may
    ///   read or change a form and its submissions (decision D1, on top of the right on feature 320: the submissions hold parishioners' answers); maps the
    ///   typed procedure outcomes to catalog messages and explicit status codes; turns the stored options into lists; builds the Excel export with the shared
    ///   ExcelListWriter (one column per field); logs failures. The parish and the user are the token's.
    /// </summary>
    public class DocumentFormService(IDocumentFormRepository repository, IReportRepository reportRepository, UserContextData userContext, ILogger<DocumentFormService> logger): IDocumentFormService
    {
        #region GET Methods

        /// <summary>
        /// Returns an Online Form document of the parish with every field.
        /// </summary>
        /// <remarks>
        /// Purpose: The form editor of the Document Library.
        /// Request Flow: DocumentFormController.GetDocumentForm() -> DocumentFormService.GetFormAsync() -> IDocumentFormRepository.GetFormAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user whose role is the Admin or the Pastor.
        /// Business Logic: A document of another parish, a deleted one or one that is not an Online Form is not found; the stored options become lists.
        /// Repository Interaction: Calls IDocumentFormRepository.GetFormAsync().
        /// Response Details: Success with the form; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetFormAsync(int documentId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    var form = documentId > 0 ? await repository.GetFormAsync(documentId) : null;
                    if (form is not null)
                    {
                        FillOptions(form.Fields);
                    }

                    result.ResultData = form;
                    (result.StatusCode, result.StatusMessage) = form is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentFormFailed, documentId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the submissions of an online form of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The submissions grid of the Form Submissions page (/document-form-submissions).
        /// Request Flow: DocumentFormController.GetFormSubmissions() -> DocumentFormService.GetSubmissionsAsync() -> IDocumentFormRepository.GetSubmissionListAsync().
        /// Validation Details: DocumentFormSubmissionQueryDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor.
        /// Business Logic: A form of another parish or a document that is not an Online Form is not found.
        /// Repository Interaction: Calls IDocumentFormRepository.GetSubmissionListAsync().
        /// Response Details: Success with the page; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The form, the status filter and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSubmissionsAsync(DocumentFormSubmissionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    var page = await repository.GetSubmissionListAsync(query);
                    result.ResultData = page;
                    (result.StatusCode, result.StatusMessage) = page is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentFormFailed, query.DocumentId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one submission of the parish with its answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The submission detail of the Form Submissions page.
        /// Request Flow: DocumentFormController.GetFormSubmission() -> DocumentFormService.GetSubmissionAsync() -> IDocumentFormRepository.GetSubmissionAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user whose role is the Admin or the Pastor.
        /// Business Logic: A submission of another parish is not found; a Multiple Choice answer is sent as the joined text of its options (AnswerText, the
        /// join the Excel export uses), so the page shows the value unchanged (phase DC4).
        /// Repository Interaction: Calls IDocumentFormRepository.GetSubmissionAsync().
        /// Response Details: Success with the submission; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The submission.</param>
        /// <returns>ResultArgs containing the submission.</returns>
        public async Task<ResultArgs> GetSubmissionAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    var submission = id > 0 ? await repository.GetSubmissionAsync(id) : null;
                    foreach (var answer in submission?.Answers ?? [])
                    {
                        answer.Value = AnswerText(answer.FieldType, answer.Value);
                    }

                    result.ResultData = submission;
                    (result.StatusCode, result.StatusMessage) = submission is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentFormFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the submissions of an online form of the parish as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Form Submissions page.
        /// Request Flow: DocumentFormController.ExportFormSubmissions() -> DocumentFormService.ExportSubmissionsAsync() -> IDocumentFormRepository.GetExportAsync(),
        /// IReportRepository.GetHeaderAsync().
        /// Validation Details: DocumentFormSubmissionQueryDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor.
        /// Business Logic: Reads page 1 of ReportLimits.ExportRowsMax rows with the grid's filters and sort; more rows are refused (UnprocessableEntity); the
        /// workbook is built by the shared ExcelListWriter with the parish letterhead, the filter lines and the footer: Submitted At, Submitted By, Family Name,
        /// Family Code, Status, then one column per field (every active field and every field with an answer); a Multiple Choice answer lists its options.
        /// Repository Interaction: Calls IDocumentFormRepository.GetExportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with the FileDownloadResult; UnprocessableEntity "Too Many Rows To Export. Narrow The Filters."; NotFound (no such form, or
        /// no parish letterhead); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The form, the status filter, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportSubmissionsAsync(DocumentFormSubmissionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    query.PageNumber = Constant.Paging.DefaultPageNumber;
                    query.PageSize = ReportLimits.ExportRowsMax;
                    var export = await repository.GetExportAsync(query);
                    var header = export is null || export.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (export is not null && export.TotalCount > ReportLimits.ExportRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToExport;
                    }
                    else if (export is null || header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var answers = export.Answers.ToDictionary(answer => (answer.SubmissionId, answer.FieldId), answer => answer.Value);
                        var definition = new ExcelListDefinition
                        {
                            SheetName = ReportTexts.FormSubmissionsSheet,
                            TitleLines = ReportTexts.TitleLines(header, string.Format(CultureInfo.InvariantCulture, ReportTexts.FormSubmissionsTitle, export.Title),
                            [
                                ReportTexts.ChoiceLine(ReportTexts.StatusHeader, query.Status is null ? null : ReportTexts.FormSubmissionStatusText(query.Status.Value)),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.SubmittedAtHeader, Kind = ExcelListValueKind.DateTime },
                                new ExcelListColumn { Header = ReportTexts.SubmittedByHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyCodeHeader },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader },
                                .. export.Columns.Select(column => new ExcelListColumn { Header = column.Label })
                            ],
                            Rows = [.. export.Rows.Select(row => (IReadOnlyList<object?>)[row.SubmittedAt, row.UserName, row.FamilyName, row.FamilyCode, ReportTexts.FormSubmissionStatusText(row.Status),
                                .. export.Columns.Select(column => (object?)AnswerText(column.FieldType, answers.GetValueOrDefault((row.Id, column.Id))))])],
                            FooterLine = ReportTexts.FooterLine(DateTime.UtcNow, header.PrintedBy)
                        };
                        result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentFormFailed, query.DocumentId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the whole form of an Online Form document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the form editor.
        /// Request Flow: DocumentFormController.SaveDocumentForm() -> DocumentFormService.SaveFormAsync() -> IDocumentFormRepository.SaveFieldsAsync().
        /// Validation Details: DocumentFormDTOValidator ran before the action (labels, types, options, sizes, counts); the request must carry a user whose role
        /// is the Admin or the Pastor.
        /// Business Logic: The procedure updates the fields with an Id, adds the others, deletes a left-out field without answers and deactivates one with
        /// answers; it refuses a field of another form, a type change of a field with answers, more than 40 active fields and a published form without an
        /// active field.
        /// Repository Interaction: Calls IDocumentFormRepository.SaveFieldsAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity (the refusals); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveFormAsync(DocumentFormDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    var status = (DocumentFormStatus)(await repository.SaveFieldsAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        DocumentFormStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DocumentFormStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DocumentFormStatus.FieldInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormFieldInvalid),
                        DocumentFormStatus.TypeLocked => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormTypeLocked),
                        DocumentFormStatus.TooManyFields => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormFieldsTooMany),
                        DocumentFormStatus.NoActiveField => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentOnlineFormNoField),
                        DocumentFormStatus.RequiredMissing => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentFormFailed, input.DocumentId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks one submission of the parish Reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Reviewed action of the Form Submissions page.
        /// Request Flow: DocumentFormController.ReviewFormSubmission() -> DocumentFormService.ReviewSubmissionAsync() -> IDocumentFormRepository.ReviewAsync().
        /// Validation Details: DocumentFormReviewDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor.
        /// Business Logic: The reviewer is the token's user; reviewing a reviewed submission changes nothing and succeeds.
        /// Repository Interaction: Calls IDocumentFormRepository.ReviewAsync().
        /// Response Details: Success with "Submission Marked As Reviewed."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The submission.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReviewSubmissionAsync(DocumentFormReviewDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    bool reviewed = (await repository.ReviewAsync(input.Id)).Result == (int)DocumentFormStatus.Done;
                    (result.StatusCode, result.StatusMessage) = reviewed ? (ErrorCodes.Success, ParishMessages.DocumentFormReviewed) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentFormFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Turns the stored options (a JSON array) of each field into its Options list; a field without options, or with text that is not a JSON array of
        /// texts, gets an empty list.
        /// </summary>
        /// <param name="fields">The fields read from the database.</param>
        public static void FillOptions(IEnumerable<DocumentFormFieldBaseResult> fields)
        {
            ArgumentNullException.ThrowIfNull(fields);
            foreach (var field in fields)
            {
                field.Options = CommonMethods.TryDeserializeObject(field.OptionsJson, out List<string>? options) ? options! : [];
            }
        }

        /// <summary>
        /// The text of one stored answer in the export and the submission detail: a Multiple Choice answer lists its options separated by DocumentFormLimits.ExportOptionSeparator; any
        /// other answer is shown as stored.
        /// </summary>
        /// <param name="fieldType">The field type.</param>
        /// <param name="value">The stored answer, or null.</param>
        /// <returns>The text, or null when there is no answer.</returns>
        public static string? AnswerText(byte fieldType, string? value)
        {
            return fieldType == DocumentFormLimits.FieldMultipleChoice && CommonMethods.TryDeserializeObject(value, out List<string>? options)
                ? string.Join(DocumentFormLimits.ExportOptionSeparator, options!)
                : value;
        }

        #endregion Helpers
    }
}
