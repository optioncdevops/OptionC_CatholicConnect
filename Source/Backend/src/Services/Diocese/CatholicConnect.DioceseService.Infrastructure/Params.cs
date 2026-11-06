namespace CatholicConnect.Diocese.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Diocese microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber); share a constant between
    ///   queries and procedures that use the same parameter name.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
        public const string ActionId = "@ActionId";
    }
}