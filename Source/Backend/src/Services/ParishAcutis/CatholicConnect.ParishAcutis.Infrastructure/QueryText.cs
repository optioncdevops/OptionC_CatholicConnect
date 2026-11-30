namespace CatholicConnect.ParishAcutis.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the ParishAcutis microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: ParishAcutis.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example ParishAcutisGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string ParishAcutisGetByStatus = "SELECT Id, Name, Status FROM ParishAcutis.ParishAcutis WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;ParishAcutisResult&gt;(QueryText.ParishAcutisGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
        /// <summary>
        /// The stored logo file name of one organisation (dbo.Organizations.Logo of optionccom_ed, run through IEdDapperHandler), or no value when it has none. Parameter:
        /// @OrganizationId. Seek on the primary key.
        /// </summary>
        public const string OrganizationLogoGet = "SELECT NULLIF(o.Logo, '') AS Logo FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrganizationId;";

        /// <summary>
        /// Stores the logo file name of one organisation in dbo.Organizations.Logo (optionccom_ed, through IEdDapperHandler) and stamps LastUpdatedDate, as Donor's own logo
        /// save does. One row: Outcome 1 with PreviousFileName (the replaced file, which the API deletes), or Outcome 2 for an unknown organisation. Parameters:
        /// @OrganizationId, @FileName. One atomic statement (the OUTPUT clause reads the old value of the row it changes).
        /// </summary>
        public const string OrganizationLogoSet = "SET NOCOUNT ON; DECLARE @Changed TABLE (PreviousFileName varchar(100) NULL); "
            + "UPDATE dbo.Organizations SET Logo = @FileName, LastUpdatedDate = CAST(GETDATE() AS date) OUTPUT NULLIF(deleted.Logo, '') INTO @Changed "
            + "WHERE OrganizationId = @OrganizationId; "
            + "SELECT CASE WHEN EXISTS (SELECT 1 FROM @Changed) THEN 1 ELSE 2 END AS Outcome, (SELECT TOP (1) c.PreviousFileName FROM @Changed AS c) AS PreviousFileName;";

        /// <summary>
        /// Clears the logo file name of one organisation (dbo.Organizations.Logo set to NULL, optionccom_ed, through IEdDapperHandler) and stamps LastUpdatedDate. One row:
        /// Outcome 1 with PreviousFileName (the removed file, which the API deletes), or Outcome 2 when the organisation is unknown or has no logo. Parameter:
        /// @OrganizationId.
        /// </summary>
        public const string OrganizationLogoClear = "SET NOCOUNT ON; DECLARE @Changed TABLE (PreviousFileName varchar(100) NULL); "
            + "UPDATE dbo.Organizations SET Logo = NULL, LastUpdatedDate = CAST(GETDATE() AS date) OUTPUT deleted.Logo INTO @Changed "
            + "WHERE OrganizationId = @OrganizationId AND Logo IS NOT NULL AND Logo <> ''; "
            + "SELECT CASE WHEN EXISTS (SELECT 1 FROM @Changed) THEN 1 ELSE 2 END AS Outcome, (SELECT TOP (1) c.PreviousFileName FROM @Changed AS c) AS PreviousFileName;";
    }
}
