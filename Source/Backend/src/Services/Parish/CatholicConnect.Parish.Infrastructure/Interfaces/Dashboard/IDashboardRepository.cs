namespace CatholicConnect.Parish.Infrastructure.Interfaces.Dashboard
{
    /// <summary>
    /// Data access of the dashboard of the Parish microservice (Parish.usp_Dashboard_Get and QueryText.ParishTimeZone); the parish, the user and the role are the token's.
    /// </summary>
    public interface IDashboardRepository
    {
        /// <summary>Reads the dashboard of the signed-in user's parish, gated by the role's rights (the announcements are read by the service).</summary>
        /// <returns>The dashboard, or null when the parish is gone.</returns>
        Task<DashboardResult?> GetAsync();

        /// <summary>Reads the time zone of the diocese of the signed-in user's parish.</summary>
        /// <returns>The IANA id, or null when the diocese has none.</returns>
        Task<string?> GetTimeZoneIdAsync();
    }
}
