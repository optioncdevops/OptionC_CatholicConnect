namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIDataTool
{
    /// <summary>
    /// The sizes of the parameters of the data tool procedures (they equal the parameter types of scripts 075 to 077) and the text of the refusal of a procedure that is not a data tool.
    /// </summary>
    public static class AIDataToolLimits
    {
        /// <summary>The length of the portal code parameter (varchar(10)).</summary>
        public const int PortalCodeMaxLength = 10;

        /// <summary>The length of the feature list parameter (varchar(200)).</summary>
        public const int FeatureIdsMaxLength = 200;

        /// <summary>The length of the period parameter (varchar(10)).</summary>
        public const int PeriodMaxLength = 10;

        /// <summary>The length of the search parameter (nvarchar(100)).</summary>
        public const int SearchMaxLength = 100;

        /// <summary>The length of the tool code of the audit (varchar(60)).</summary>
        public const int ToolCodeMaxLength = 60;

        /// <summary>The text of the exception for a procedure name that is not a data tool procedure.</summary>
        public const string UnknownProcedure = "The procedure is not a data tool procedure.";
    }

    /// <summary>
    /// The scope of a data tool call: who asks and for which diocese or parish. Every value comes from the signed-in user's token (UserContextData), never from the model or the request body.
    /// </summary>
    public class AIDataToolScopeDTO
    {
        /// <summary>
        /// Gets or sets the diocese of the signed-in user (the token's DioceseId).
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the parish of the signed-in user on the Parish portal (the token's ParishId); 0 on the Diocese portal.
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the role the user is signed in with (the token's RoleId).
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// Input DTO of the right check: the scope, the portal and the features whose Read right is asked.
    /// </summary>
    public class AIDataToolRightsDTO: AIDataToolScopeDTO
    {
        /// <summary>
        /// Gets or sets the portal code of the token: diocese or parish.
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the features whose Read right is asked, as a comma list of numbers (built from the tool catalog, never from the model).
        /// </summary>
        public string FeatureIds { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of one data tool run: the scope and the validated arguments of the tool. The procedure name is one of <see cref="StoredProcedure.DataToolProcedures"/>.
    /// </summary>
    public class AIDataToolRunDTO: AIDataToolScopeDTO
    {
        /// <summary>
        /// Gets or sets the stored procedure of the tool (a name from the data tool catalog).
        /// </summary>
        public string Procedure { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the period (today, week, month, next7, next30), or null for the default of the tool.
        /// </summary>
        public string? Period { get; set; }

        /// <summary>
        /// Gets or sets the most rows wanted (the service already limited it to the setting DataToolMaxRows).
        /// </summary>
        public int Limit { get; set; }

        /// <summary>
        /// Gets or sets the search text of a tool that searches, or null.
        /// </summary>
        public string? Search { get; set; }
    }

    /// <summary>
    /// Input DTO of the audit of one data tool run. It holds ids, codes and counts only: never the data, an argument or a name.
    /// </summary>
    public class AIDataToolAuditDTO
    {
        /// <summary>
        /// Gets or sets the AI account the chat belongs to.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the portal code: diocese or parish.
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code of the tool (letters only).
        /// </summary>
        public string ToolCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the outcome: 1 success, 2 denied, 3 error.
        /// </summary>
        public int Outcome { get; set; }

        /// <summary>
        /// Gets or sets the number of rows the tool returned to the service.
        /// </summary>
        public int ResultRows { get; set; }

        /// <summary>
        /// Gets or sets how long the tool took, in milliseconds.
        /// </summary>
        public int DurationMs { get; set; }

        /// <summary>
        /// Gets or sets the conversation, or null when it did not exist yet.
        /// </summary>
        public long? ConversationId { get; set; }
    }
}
