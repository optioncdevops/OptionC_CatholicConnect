namespace CatholicConnect.Report.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the Report microservice (SQL Server, T-SQL), for statements that are not a stored procedure. Reports read their data through
    /// stored procedures (StoredProcedure.cs), so this class is empty until a statement needs it.
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: Report.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose}, with the feature's XML doc; explicit columns, never SELECT *.
    /// </summary>
    public static class QueryText
    {
    }
}
