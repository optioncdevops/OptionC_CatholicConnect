namespace CatholicConnect.Parish.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the member directory of the Parish microservice (Parish.usp_Report_Directory).
    /// </summary>
    public interface IDirectoryReportRepository
    {
        /// <summary>
        /// Reads one page of a directory type.
        /// </summary>
        /// <param name="query">The type, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DirectoryEntryResult>> GetDirectoryAsync(DirectoryQueryDTO query);

        /// <summary>
        /// Reads a family of the parish with its live members.
        /// </summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The family, or null when it is not a live family of the parish.</returns>
        Task<DirectoryFamilyResult?> GetFamilyAsync(int familyId);
    }
}
