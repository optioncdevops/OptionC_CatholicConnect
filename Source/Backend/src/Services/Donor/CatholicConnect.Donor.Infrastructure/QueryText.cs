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
        /// <summary>
        /// Whether a donor is an accepted, not deleted member of an organisation (Donor.fn_UserOrganization, script 012): checked before a card or bank
        /// account is sent to MattMoney under that organisation's OrgKey (PaymentMethodService.AddAsync; security review 2026-11-30). Answers 1 or 0.
        /// </summary>
        public const string PaymentMethodIsMember = "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(@DonorId) AS m WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1) THEN 1 ELSE 0 END AS bit)";
    }
}
