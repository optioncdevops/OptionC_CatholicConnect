namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the platform admin's read-only institution list across every diocese (Institutions phase IN4, ParishAcutis.usp_Institution_Get, script 835).
    /// The validators are authoritative and the frontend mirrors these values.
    /// </summary>
    public static class InstitutionLimits
    {
        /// <summary>The number of dioceses the dashboard summary lists (the procedure accepts 1 to 50).</summary>
        public const int SummaryTopDioceseCount = 5;
    }
}
