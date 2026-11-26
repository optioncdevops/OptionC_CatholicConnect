namespace CatholicConnect.Report.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IReportService for the Report microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, the access checks (signed in, scope claim, format, parameters, row limit) and the logging of failures.
    /// - Hands the build to the report definition and the export to IReportRenderer.
    /// </summary>
    public class ReportService(IReportCatalog catalog, IReportParameterBinder parameterBinder, IReportGate gate, IReportRenderer renderer, IReportRepository repository, UserContextData userContext, IOptions<ReportSetting> options, ILogger<ReportService> logger): IReportService
    {
        #region GET Methods

        /// <summary>
        /// Lists the reports the signed-in user may run.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the report menu and the filter form of the client.
        /// Request Flow: ReportController -> ReportService.GetReportsAsync() -> IReportCatalog.GetDefinitions().
        /// Validation Details: A request without a user (UserId 0) or with an inactive user answers UnAuthorized.
        /// Business Logic: Keeps the reports whose scope claim (ReportScopeResolver) is above 0 in the token, ordered by title, with their formats and parameters.
        /// Repository Interaction: None; the catalog is in memory.
        /// Response Details: Success with "Data Retrieved Successfully." and the list (possibly empty); UnAuthorized; InternalServerError with the failure logged.
        /// </remarks>
        /// <returns>ResultArgs containing the reports.</returns>
        public Task<ResultArgs> GetReportsAsync()
        {
            var result = new ResultArgs();
            try
            {
                var user = userContext.UserDetails.FirstOrDefault();
                if (userContext.UserId <= 0 || user is null || !user.IsActive)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return Task.FromResult(result);
                }

                List<ReportCatalogResult> reports = [.. catalog.GetDefinitions().Where(definition => ReportScopeResolver.GetScopeId(definition.Scope, userContext) > 0).Select(definition => new ReportCatalogResult { Key = definition.Key, Title = definition.Title, Scope = definition.Scope, Formats = [.. definition.Formats], Parameters = [.. definition.Parameters] })];
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = reports;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetReportsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return Task.FromResult(result);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Runs one report in the signed-in user's scope and returns it as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Download, show or print a report.
        /// Request Flow: ReportController -> ReportService.ExportReportAsync() -> IReportDefinition.BuildAsync() -> IReportRepository -> IReportRenderer.RenderAsync().
        /// Validation Details: In order: no or inactive user answers UnAuthorized; an unknown key NotFound (ReportNotFound); a token without the report's
        /// scope claim Forbidden (ReportScopeMissing, logged as a warning); a format the report does not offer UnprocessableEntity (ReportFormatNotAllowed);
        /// a refused parameter value UnprocessableEntity with the binder's message.
        /// Business Logic: The scope value is taken from the token (ReportScopeResolver), never from the request. The definition reads its rows with the
        /// scope parameter; more rows than Report:MaxRows answer UnprocessableEntity (ReportTooManyRows, logged as a warning) and nothing is rendered.
        /// The report is printed with the user's first and last name (else the user name) and the UTC time. An inline request sends no file name, so the
        /// browser shows the file (print preview); otherwise the file is named {Key}_{yyyyMMdd_HHmmss} with the format's extension. The read, the build and
        /// the export run inside one IReportGate slot (Report:MaxConcurrentRenders), so the host never holds more reports in memory than that.
        /// Repository Interaction: The definition calls IReportRepository.GetReportRowsAsync() once.
        /// Response Details: Success with "Data Retrieved Successfully." and a FileDownloadResult; the codes above; RequestTimeOut (ReportCancelled, not
        /// logged as an error) when the client went away; InternalServerError with the failure logged.
        /// </remarks>
        /// <param name="input">Report key, format, inline flag and parameter values.</param>
        /// <param name="cancellationToken">Cancels the render when the client goes away.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportReportAsync(ReportExportDTO input, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var user = userContext.UserDetails.FirstOrDefault();
                if (userContext.UserId <= 0 || user is null || !user.IsActive)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var definition = catalog.FindDefinition(input.ReportKey);
                if (definition is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ReportMessages.ReportNotFound;
                    return result;
                }

                int scopeId = ReportScopeResolver.GetScopeId(definition.Scope, userContext);
                if (scopeId <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.ReportScopeRefused, definition.Key, userContext.UserId, definition.Scope);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ReportMessages.ReportScopeMissing;
                    return result;
                }

                if (!definition.Formats.Contains(input.Format))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = ReportMessages.ReportFormatNotAllowed;
                    return result;
                }

                var parameters = parameterBinder.Bind(definition, input.Parameters);
                if (!parameters.IsValid)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = parameters.ErrorMessage;
                    return result;
                }

                string fullName = (user.FirstName + " " + user.LastName).Trim();
                var context = new ReportRequestContext { ScopeId = scopeId, Parameters = parameters.Values, PrintedBy = fullName.Length > 0 ? fullName : user.UserName, PrintedAtUtc = DateTime.UtcNow, MaxRows = options.Value.MaxRows };
                using var slot = await gate.EnterAsync(cancellationToken);
                var build = await definition.BuildAsync(context, repository);
                if (build.RowLimitExceeded || build.Report is null)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.ReportRowLimitExceeded, definition.Key, build.RowCount, context.MaxRows, userContext.UserId);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = ReportMessages.ReportTooManyRows;
                    return result;
                }

                using var report = build.Report;
                string fileName = input.Inline ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"{definition.Key}_{context.PrintedAtUtc:yyyyMMdd_HHmmss}");
                var file = await renderer.RenderAsync(new ReportRenderRequest { Report = report, Format = input.Format, FileName = fileName }, cancellationToken);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = file;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                result.StatusCode = ErrorCodes.RequestTimeOut;
                result.StatusMessage = ReportMessages.ReportCancelled;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.ExportReportFailed, input.ReportKey, input.Format, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
