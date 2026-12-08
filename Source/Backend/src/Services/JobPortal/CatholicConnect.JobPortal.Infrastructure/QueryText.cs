namespace CatholicConnect.JobPortal.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the JobPortal microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: JobPortal.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example JobPortalGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string JobPortalGetByStatus = "SELECT Id, Name, Status FROM JobPortal.JobPortal WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;JobPortalResult&gt;(QueryText.JobPortalGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
        /// <summary>
        /// Run on the Donor and Event database (optionccom_ed, IEdDapperHandler), read only: the organization users of an e-mail with Donor or Event access,
        /// their Donor role (DMSRoleId), their organization and whether they are 18 or over (an unknown date of birth counts as adult). Seeks IX_UserDetails_Email.
        /// </summary>
        public const string OrganizationUsersByEmail =
            "SELECT u.UserId AS SourceId, ISNULL(u.FirstName, '') AS FirstName, ISNULL(u.LastName, '') AS LastName, u.DMSRoleId AS RoleId, u.OrgId AS OrganizationId, " +
            "o.OrganizationName, CAST(CASE WHEN u.DOB IS NOT NULL AND u.DOB > DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date)) THEN 0 ELSE 1 END AS bit) AS IsAdult " +
            "FROM dbo.UserDetails AS u LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = u.OrgId " +
            "WHERE u.Email = @Email AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND (u.IsDMSAccess = 1 OR u.IsEMSAccess = 1)";

        /// <summary>
        /// The name of the signed-in poster's unit (JobPortal.fn_PosterUnit, the first title line of a report export, phase JP9 D9-12); no row when the account
        /// is not a current Poster. Read on optionccom_parish.
        /// </summary>
        public const string ReportUnitName = "SELECT ISNULL(u.UnitName, N'') AS UnitName FROM JobPortal.fn_PosterUnit(@AccountId) AS u";
    }
}
