namespace CatholicConnect.DPCommon.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the DPCommon library (SQL Server, T-SQL), shared by the Diocese and Parish services, for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema. The schema of the objects of this library is an open item (Platform database note); settle it before the first query is added.
    /// - One constant per query, named {Feature}{Purpose}, with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    public static class QueryText
    {
    }
}
