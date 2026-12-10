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
        /// The funds of an event, the one meaning every page uses (Budgets, Donations, the dashboard): the donations received (DonationAmount), the cash sponsorships (SponsorshipAmount: a sponsor of the Amount
        /// type, DonationType 1, not deleted; an in-kind sponsor has no amount) and the fund raising target of the event (TargetAmount, null when it is not a fund raising event). Funds raised is the first two added;
        /// a pledge is a promise and is not part of it. Three scalars of seeks on the EventId indexes; run only for an event the parish owns.
        /// </summary>
        public const string EventFunds = "SELECT ISNULL((SELECT SUM(d.Amount) FROM Event.Donation AS d WHERE d.EventId = @EventId), 0) AS DonationAmount, ISNULL((SELECT SUM(s.Amount) FROM Event.Sponsor AS s WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND s.DonationType = 1), 0) AS SponsorshipAmount, e.TargetAmount FROM dbo.Event AS e WHERE e.Id = @EventId";

        /// <summary>
        /// Whether the organisation that owns an event can take online payments: its payment settings (dbo.OrganizationPayment, saved in the Acutis portal) hold an organisation key, are active and accept a card or an eCheck.
        /// One seek on the event and one on the primary key of the settings; no row when the event does not exist. Never reads a key value.
        /// </summary>
        public const string EventPaymentReady = "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.OrganizationPayment AS p WHERE p.OrganizationId = e.OrgId AND p.IsActive = 1 AND p.OrgKeyEncrypted IS NOT NULL AND (p.IsCardEnabled = 1 OR p.IsAchEnabled = 1)) THEN 1 ELSE 0 END AS bit) FROM dbo.Event AS e WHERE e.Id = @EventId";

        /// <summary>
        /// Whether one of the given tickets of an event is paid while the organisation of the event cannot take online payments (see EventPaymentReady): such a line is refused when booking. Seeks on the ticket
        /// primary key and the event, then one seek on the primary key of the settings.
        /// </summary>
        public const string BookingPaidTicketBlocked = "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Event.Ticket AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE t.EventId = @EventId AND t.Id IN @TicketIds AND t.IsPaid = 1 AND t.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.OrganizationPayment AS p WHERE p.OrganizationId = e.OrgId AND p.IsActive = 1 AND p.OrgKeyEncrypted IS NOT NULL AND (p.IsCardEnabled = 1 OR p.IsAchEnabled = 1))) THEN 1 ELSE 0 END AS bit)";
    }
}
