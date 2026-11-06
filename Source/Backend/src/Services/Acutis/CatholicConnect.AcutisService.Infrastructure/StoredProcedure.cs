namespace CatholicConnect.Acutis.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Acutis microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Acutis schema (Acutis.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Acutis.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Acutis.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example AcutisManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Acutis operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string AcutisManage = "Acutis.usp_Acutis_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;AcutisResult&gt;(StoredProcedure.AcutisManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
    }
}