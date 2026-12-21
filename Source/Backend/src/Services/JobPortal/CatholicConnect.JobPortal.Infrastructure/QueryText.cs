namespace CatholicConnect.JobPortal.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the JobPortal microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: JobPortal.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example JobPortalGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string JobPortalGetByStatus = "SELECT Id, Name, Status FROM JobPortal.JobPortal WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;JobPortalResult&gt;(QueryText.JobPortalGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
        /// <summary>
        /// The name of the signed-in poster's unit (JobPortal.fn_PosterUnit, the first title line of a report export, phase JP9 D9-12); no row when the account
        /// is not a current Poster. Read on CFRSaaSApps.
        /// </summary>
        public const string ReportUnitName = "SELECT ISNULL(u.UnitName, N'') AS UnitName FROM JobPortal.fn_PosterUnit(@AccountId) AS u";
    }
}
