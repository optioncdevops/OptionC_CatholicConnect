namespace CatholicConnect.Event.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the Event microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: Event.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example EventGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string EventGetByStatus = "SELECT Id, Name, Status FROM Event.Event WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;EventResult&gt;(QueryText.EventGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
    }
}
