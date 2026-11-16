namespace CatholicConnect.DPCommon.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the DPCommon library (SQL Server), shared by the Diocese and Parish services. A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name; never the sp_ prefix. The schema of the objects of this library is an open item
    ///   (Platform database note); settle it before the first procedure is added.
    /// - The read/write procedure of a feature is {Schema}.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is {Schema}.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose}, with the feature's XML doc that lists the ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    public static class StoredProcedure
    {
    }
}
