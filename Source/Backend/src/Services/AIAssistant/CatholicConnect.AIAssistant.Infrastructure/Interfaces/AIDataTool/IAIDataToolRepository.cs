namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIDataTool
{
    /// <summary>
    /// Data access of the data tools of the portal chat: the right check, one tool run and the audit row. Every read is a stored procedure with explicit columns; there is no model-written SQL.
    /// </summary>
    public interface IAIDataToolRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the features, among a list, on which the signed-in user's role holds a Read right (AIAssistant.usp_DataTool_Rights).
        /// </summary>
        /// <param name="input">The scope, the portal and the features asked.</param>
        /// <returns>The feature ids the role may read; empty when none.</returns>
        Task<List<int>> GetDataToolReadableFeatureListAsync(AIDataToolRightsDTO input);

        /// <summary>
        /// Runs one data tool procedure and returns its header and rows.
        /// </summary>
        /// <param name="input">The scope, the procedure and the validated arguments.</param>
        /// <returns>The header and the rows of the tool.</returns>
        /// <exception cref="ArgumentException">The procedure is not one of the data tool procedures.</exception>
        Task<AIDataToolResult> RunDataToolAsync(AIDataToolRunDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the audit row of one tool run (AIAssistant.usp_DataToolAudit_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The ids, code, outcome, count and duration of the run.</param>
        /// <returns>The identifier of the audit row.</returns>
        Task<AIChatIdResult> AddDataToolAuditAsync(AIDataToolAuditDTO input);

        #endregion POST Methods
    }
}
