namespace CatholicConnect.Event.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the Event microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: Event.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example EventGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string EventGetByStatus = "SELECT Id, Name, Status FROM Event.Event WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;EventResult&gt;(QueryText.EventGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
        /// <summary>
        /// The money an event has raised, as the legacy budget page showed it ("Fund Raised"): the donations entered for the event plus the amounts of its sponsors that are money (a sponsor of the
        /// Amount type, DonationType 1; an in-kind sponsor has no amount) and not deleted. One scalar of two seeks on the EventId indexes; run only for an event the parish owns.
        /// </summary>
        public const string BudgetFundRaised = "SELECT (SELECT ISNULL(SUM(d.Amount), 0) FROM Event.Donation AS d WHERE d.EventId = @EventId) + (SELECT ISNULL(SUM(s.Amount), 0) FROM Event.Sponsor AS s WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND s.DonationType = 1)";
    }
}
