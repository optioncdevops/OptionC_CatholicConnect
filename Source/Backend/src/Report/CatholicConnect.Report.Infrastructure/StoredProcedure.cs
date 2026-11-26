namespace CatholicConnect.Report.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Report microservice (SQL Server). Each report definition names the procedure that reads its rows with one of
    /// these constants; the report repository runs it through IDapperHandler (optionccom_parish) or IEDDapperHandler (optionccom_ed) with
    /// CommandType.StoredProcedure. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name in the Report schema: Report.usp_{Report}_Get, one per report. Never the sp_ prefix.
    /// - The procedure takes the scope parameter of its report (Params.Report.DioceseId, ParishId or OrganizationId) and filters every row by it in
    ///   the WHERE clause: the scope is the tenant boundary, and the engine always passes the value of the signed-in user's token.
    /// - It takes @MaxRows (Params.Report.MaxRows) and returns at most that many rows (SELECT TOP (@MaxRows) ... ORDER BY ...), so an over-broad
    ///   filter never reads more than the limit; the engine refuses the report when the limit is reached.
    /// - It returns PascalCase columns named like the properties of the report's row class, and is optimised as every procedure (rule 0.28).
    /// - The procedure itself is a numbered script in Source/Database/2.Script (or Optionccom_ed for a procedure in that database).
    /// No report is built yet, so the class is empty; the first report adds its constant here.
    /// </summary>
    public static class StoredProcedure
    {
    }
}
