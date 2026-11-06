namespace CatholicConnect.Donor.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the Donor microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: Donor.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example DonorGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string DonorGetByStatus = "SELECT Id, Name, Status FROM Donor.Donor WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;DonorResult&gt;(QueryText.DonorGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
    }
}
