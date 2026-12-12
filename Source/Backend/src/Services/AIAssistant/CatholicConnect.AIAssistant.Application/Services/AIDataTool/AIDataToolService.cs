namespace CatholicConnect.AIAssistant.Application.Services.AIDataTool
{
    /// <summary>
    /// Business-logic implementation of IAIDataToolService.
    /// Service Responsibility:
    /// - The diocese, parish, user and role come only from UserContextData (the verified token). The model never supplies a scope; it supplies only a tool name and validated arguments.
    /// - Offers a tool only when the role holds a Read right on a page that shows the same data (the portal's own rule, read fresh from the database through AIAssistant.usp_DataTool_Rights); fails closed.
    /// - Runs a tool through its stored procedure (the only names the repository accepts), with the rows limited and a timeout; the procedure checks the right again.
    /// - Records an audit row per run with ids, code, outcome, row count and duration. The data, the arguments and any name never reach the audit row or the log.
    /// </summary>
    public class AIDataToolService(IAIDataToolRepository repository, UserContextData userContext, IOptions<AIChatSetting> options, ILogger<AIDataToolService> logger): IAIDataToolService
    {
        #region GET Methods

        /// <summary>
        /// Returns the tools of the portal that the signed-in user's role may use.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide which tools the model is told about, so a role never sees a tool it cannot read.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIDataToolService.GetOfferedToolsAsync() -> IAIDataToolRepository.GetDataToolReadableFeatureListAsync().
        /// Validation Details: The portal must be diocese or parish and the token must carry a user, a role and a diocese (and a parish on the Parish portal).
        /// Business Logic: The features that open the tools of the portal are asked in one read; a tool is offered when at least one of its features is readable. A failed read offers nothing and is logged.
        /// Repository Interaction: AIAssistant.usp_DataTool_Rights.
        /// Response Details: The tools; empty for an unknown portal, an incomplete token, a role with no right or a failed read.
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The offered tools; empty when none.</returns>
        public async Task<IReadOnlyList<AIDataToolDefinition>> GetOfferedToolsAsync(string portal)
        {
            var tools = AIDataToolCatalog.ForPortal(portal);
            bool isParish = portal == AIChatLimits.ParishPortal;
            if (tools.Count == 0 || userContext.UserId <= 0 || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0))
            {
                return [];
            }

            try
            {
                var readable = await repository.GetDataToolReadableFeatureListAsync(new AIDataToolRightsDTO
                {
                    PortalCode = portal,
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    FeatureIds = string.Join(',', AIDataToolCatalog.FeatureIdsFor(portal))
                });
                return AIDataToolCatalog.Offered(portal, readable);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.DataToolRightsFailed, userContext.UserId);
                return [];
            }
        }

        /// <summary>
        /// Runs one validated tool request for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Read the data a tool gives, as the portal would show it, for the data answer of the chat.
        /// Request Flow: AIDataAnswerService.RunAsync() -> AIDataToolService.RunToolAsync() -> IAIDataToolRepository.RunDataToolAsync().
        /// Validation Details: The request was validated by AIDataToolRouter against the tools offered to this user; the tool must belong to the portal.
        /// Business Logic: The scope is built from UserContextData. The limit is the lower of the request and the setting DataToolMaxRows, and the wait is DataToolTimeoutSeconds. The procedure returns Denied when the role holds
        /// no Read right (checked again); a failure or the timeout is an Error result. Only the tool code, the outcome, the rows and the duration are logged.
        /// Repository Interaction: the stored procedure of the tool (script 076 or 077).
        /// Response Details: Success with the header and rows, Denied, or Error; the duration in milliseconds.
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="request">The validated request.</param>
        /// <returns>How the run ended and what it returned.</returns>
        public async Task<AIDataToolRunResult> RunToolAsync(string portal, AIDataToolRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = options.Value;
            var watch = Stopwatch.StartNew();
            bool isParish = portal == AIChatLimits.ParishPortal;
            var run = new AIDataToolRunResult { Status = AIDataToolRunStatus.Error };
            if (!string.Equals(request.Tool.Portal, portal, StringComparison.Ordinal) || userContext.UserId <= 0 || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0))
            {
                run.Status = AIDataToolRunStatus.Denied;
                return run;
            }

            try
            {
                var result = await repository.RunDataToolAsync(new AIDataToolRunDTO
                {
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    Procedure = request.Tool.Procedure,
                    Period = request.Period ?? request.Tool.DefaultPeriod,
                    Limit = Math.Min(request.Limit ?? setting.DataToolMaxRows, setting.DataToolMaxRows),
                    Search = request.Search
                }).WaitAsync(TimeSpan.FromSeconds(setting.DataToolTimeoutSeconds));
                run.Result = result;
                run.Status = result.Header.Outcome == AIDataToolProcedureOutcome.Ok ? AIDataToolRunStatus.Success : result.Header.Outcome == AIDataToolProcedureOutcome.Denied ? AIDataToolRunStatus.Denied : AIDataToolRunStatus.Error;
                if (run.Status != AIDataToolRunStatus.Success)
                {
                    run.Result = null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.DataToolFailed, request.Tool.Code, userContext.UserId);
                run.Status = AIDataToolRunStatus.Error;
                run.Result = null;
            }

            run.DurationMs = (int)watch.ElapsedMilliseconds;
            AppLogger.LogInformation(logger, null, AIChatLogMessages.DataToolRan, request.Tool.Code, userContext.UserId, run.Status, run.Result?.Rows.Count ?? 0, run.DurationMs);
            return run;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the audit rows of the tool runs of one chat message.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep a record that a tool ran for a user (who, which tool, how it ended, how many rows, how long) without keeping what it returned.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIDataToolService.RecordRunsAsync() -> IAIDataToolRepository.AddDataToolAuditAsync() per run.
        /// Validation Details: The user comes from the token; the account and conversation come from the chat.
        /// Business Logic: One row per run. A row that cannot be written is logged and the others are still written; the chat never fails because of the audit.
        /// Repository Interaction: AIAssistant.usp_DataToolAudit_Manage ActionId 1.
        /// Response Details: None.
        /// </remarks>
        /// <param name="request">The account, portal, conversation and the runs.</param>
        /// <returns>A task that completes when the rows are written (or the failures are logged).</returns>
        public async Task RecordRunsAsync(AIDataToolAuditRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            foreach (var run in request.Runs)
            {
                try
                {
                    await repository.AddDataToolAuditAsync(new AIDataToolAuditDTO
                    {
                        AccountId = request.AccountId,
                        UserId = userContext.UserId,
                        PortalCode = request.Portal,
                        ToolCode = run.ToolCode,
                        Outcome = (int)run.Status,
                        ResultRows = run.ResultRows,
                        DurationMs = run.DurationMs,
                        ConversationId = request.ConversationId
                    });
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, AIChatLogMessages.DataToolAuditFailed, run.ToolCode, userContext.UserId);
                }
            }
        }

        #endregion POST Methods
    }
}
