namespace CatholicConnect.Parish.Application.Contracts.Report
{
    /// <summary>
    /// Business-logic contract of the member directory of the Parish microservice (feature 76): one page of a directory type, the type ready to print, the type as
    /// an Excel workbook (decision P74) and the family drill-down.
    /// </summary>
    public interface IDirectoryReportService
    {
        /// <summary>Returns one page of a directory type.</summary>
        /// <param name="query">The type, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDirectoryAsync(DirectoryQueryDTO query);

        /// <summary>Returns a directory type ready to print.</summary>
        /// <param name="query">The type, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintDirectoryAsync(DirectoryQueryDTO query);

        /// <summary>Returns a directory type as an Excel workbook.</summary>
        /// <param name="query">The type, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportDirectoryAsync(DirectoryQueryDTO query);

        /// <summary>Returns a family of the parish with its members.</summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the family.</returns>
        Task<ResultArgs> GetFamilyAsync(int familyId);
    }
}
