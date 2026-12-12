namespace CatholicConnect.AIAssistant.Application.Contracts.AIDataTool
{
    /// <summary>
    /// Service contract of the data tools of the portal chat: which tools the signed-in user may use, running one tool, and the audit of the runs. The diocese, parish, user and role come only from the verified
    /// token (UserContextData), never from the model or the request. A tool only reads.
    /// </summary>
    public interface IAIDataToolService
    {
        #region GET Methods

        /// <summary>
        /// Returns the tools of the portal that the signed-in user's role may use: a tool is offered only when the role holds a Read right on a page that shows the same data. The answer fails closed: a token without a
        /// user, role or organization, a read that fails, or a role with no right gives no tool.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The offered tools; empty when none.</returns>
        Task<IReadOnlyList<AIDataToolDefinition>> GetOfferedToolsAsync(string portal);

        /// <summary>
        /// Runs one validated tool request for the signed-in user. The scope comes from the token; the rows are limited to the setting DataToolMaxRows and the wait to DataToolTimeoutSeconds; the procedure checks the Read
        /// right again. A denial, a failure and a timeout are results, not exceptions.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="request">The validated request.</param>
        /// <returns>How the run ended and what it returned.</returns>
        Task<AIDataToolRunResult> RunToolAsync(string portal, AIDataToolRequest request);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the audit rows of the tool runs of one chat message: ids, tool code, outcome, row count and duration, never the data. A failure to write is logged and never fails the chat.
        /// </summary>
        /// <param name="request">The account, portal, conversation and the runs.</param>
        /// <returns>A task that completes when the rows are written (or the failure is logged).</returns>
        Task RecordRunsAsync(AIDataToolAuditRequest request);

        #endregion POST Methods
    }
}
