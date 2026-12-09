namespace CatholicConnect.Parish.Infrastructure.Models.Input.ParishProfile
{
    /// <summary>
    /// Query of the Pastor History grid of the Parish page: only the shared paging, search and sort values (sort keys pastor, role, dateFrom, dateTo). The parish
    /// is the signed-in user's, never a value of the request. Bound from the query string of ParishProfileController.GetPastorHistory.
    /// </summary>
    public class PastorHistoryQueryDTO: PagedQueryDTO
    {
    }
}
