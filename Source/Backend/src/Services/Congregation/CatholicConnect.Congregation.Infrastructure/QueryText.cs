namespace CatholicConnect.Congregation.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the Congregation microservice (SQL Server, T-SQL), for statements that are not a stored procedure. None so far: every call is a procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: Congregation.{Table} for this service, dbo.{Table} for a table common to several services.
    /// - One constant per query, named {Feature}{Purpose}, with the feature's XML doc; explicit columns, never SELECT *.
    /// </summary>
    public static class QueryText
    {
    }
}
