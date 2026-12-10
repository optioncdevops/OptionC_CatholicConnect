namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIDataTool
{
    /// <summary>
    /// Dapper implementation of IAIDataToolRepository: AIAssistant.usp_DataTool_Rights, the data tool procedures of scripts 076 and 077 (one procedure per tool, the same parameters, two result sets) and
    /// AIAssistant.usp_DataToolAudit_Manage ActionId 1. A procedure name that is not in <see cref="StoredProcedure.DataToolProcedures"/> is refused before anything is sent to the database.
    /// </summary>
    public class AIDataToolRepository(IDapperHandler dapperHandler): IAIDataToolRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the features of a list on which the role of the user holds a Read right by AIAssistant.usp_DataTool_Rights (the portal's own access rule, read fresh from the database).
        /// </summary>
        /// <param name="input">The scope, the portal and the features asked.</param>
        /// <returns>The feature ids the role may read; empty when none.</returns>
        public async Task<List<int>> GetDataToolReadableFeatureListAsync(AIDataToolRightsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIDataToolLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId > 0 ? input.ParishId : null, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.AIDataTool.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.AIDataTool.FeatureIds, input.FeatureIds, DbType.AnsiString, size: AIDataToolLimits.FeatureIdsMaxLength);
            var rows = await dapperHandler.QueryAsync<int>(StoredProcedure.DataToolRights, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Runs one data tool procedure with the forced scope and the validated arguments, and reads its two result sets: the header and the rows.
        /// </summary>
        /// <param name="input">The scope, the procedure and the validated arguments.</param>
        /// <returns>The header and the rows of the tool.</returns>
        /// <exception cref="ArgumentException">The procedure is not one of the data tool procedures.</exception>
        public async Task<AIDataToolResult> RunDataToolAsync(AIDataToolRunDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            if (!StoredProcedure.DataToolProcedures.Contains(input.Procedure))
            {
                throw new ArgumentException(AIDataToolLimits.UnknownProcedure, nameof(input));
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId > 0 ? input.ParishId : null, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.AIDataTool.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.AIDataTool.Period, input.Period, DbType.AnsiString, size: AIDataToolLimits.PeriodMaxLength);
            parameters.Add(Params.AIDataTool.Limit, input.Limit, DbType.Int32);
            parameters.Add(Params.Common.Search, input.Search, DbType.String, size: AIDataToolLimits.SearchMaxLength);
            var result = await dapperHandler.QueryMultipleAsync(input.Procedure, parameters, async grid => new AIDataToolResult
            {
                Header = await grid.ReadSingleAsync<AIDataToolHeaderResult>(),
                Rows = [.. await grid.ReadAsync<AIDataToolRowResult>()]
            }, CommandType.StoredProcedure);
            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds the audit row of one tool run by AIAssistant.usp_DataToolAudit_Manage ActionId 1: ids, the tool code, the outcome, the row count and the duration, never the data or an argument.
        /// </summary>
        /// <param name="input">The ids, code, outcome, count and duration of the run.</param>
        /// <returns>The identifier of the audit row.</returns>
        public async Task<AIChatIdResult> AddDataToolAuditAsync(AIDataToolAuditDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIDataToolLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIDataTool.ToolCode, input.ToolCode, DbType.AnsiString, size: AIDataToolLimits.ToolCodeMaxLength);
            parameters.Add(Params.Common.Outcome, input.Outcome, DbType.Byte);
            parameters.Add(Params.AIDataTool.ResultRows, input.ResultRows, DbType.Int32);
            parameters.Add(Params.AIDataTool.DurationMs, input.DurationMs, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.ConversationId, DbType.Int64);
            var added = await dapperHandler.QuerySingleAsync<AIChatIdResult>(StoredProcedure.DataToolAuditManage, parameters, CommandType.StoredProcedure);
            return added;
        }

        #endregion POST Methods
    }
}
