namespace CatholicConnect.Parish.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the Parish microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: Parish.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example ParishGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string ParishGetByStatus = "SELECT Id, Name, Status FROM Parish.Parish WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;ParishResult&gt;(QueryText.ParishGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
        /// <summary>
        /// Writes the notifications of the Virtual Store orders (an order confirmed, ready for pickup, cancelled by the parish office or expired) to the members in one statement: the
        /// parameter is a JSON array of ParishId, ToUserId, FromUserId, Title, Content and LinkPath (the rows of Parish.Notification, the feed of the member); a row with no recipient
        /// is left out.
        /// </summary>
        public const string StoreOrderNotificationInsert = "INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath) SELECT n.ParishId, n.ToUserId, n.FromUserId, n.Title, n.Content, n.LinkPath FROM OPENJSON(@Notifications) WITH (ParishId int '$.ParishId', ToUserId int '$.ToUserId', FromUserId int '$.FromUserId', Title nvarchar(200) '$.Title', Content nvarchar(2000) '$.Content', LinkPath nvarchar(200) '$.LinkPath') AS n WHERE n.ToUserId IS NOT NULL";

        /// <summary>
        /// True (1) when the church-wide readings of a date were already copied from the USCCB page (a row of Parish.MassReadingDay); the parameter is @ReadingDate.
        /// </summary>
        public const string ReadingDayExists = "SELECT CASE WHEN EXISTS (SELECT 1 FROM Parish.MassReadingDay WHERE ReadingDate = @ReadingDate) THEN 1 ELSE 0 END";

        /// <summary>
        /// The time zone (an IANA id) of the diocese of a parish, for the clock of the dashboard; NULL when the diocese has none. The parameter is @ParishId (dbo.Parish.Id, the parish of the token).
        /// </summary>
        public const string ParishTimeZone = "SELECT d.TimeZoneId FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE p.Id = @ParishId";
    }
}
