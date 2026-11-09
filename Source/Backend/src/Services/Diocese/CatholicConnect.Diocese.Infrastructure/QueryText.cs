namespace CatholicConnect.Diocese.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the Diocese microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: Diocese.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example DioceseGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string DioceseGetByStatus = "SELECT Id, Name, Status FROM Diocese.Diocese WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;DioceseResult&gt;(QueryText.DioceseGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
    }
}
