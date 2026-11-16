namespace CatholicConnect.Parish.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the mailing labels of the Parish microservice (Parish.usp_Report_MailingLabel).
    /// </summary>
    public interface IMailingLabelRepository
    {
        /// <summary>
        /// Reads the labels of a target in a format, sorted by the name.
        /// </summary>
        /// <param name="query">The target and the format.</param>
        /// <param name="maxRows">The most labels the caller accepts; at most one more is read.</param>
        /// <returns>The labels.</returns>
        Task<List<MailingLabelResult>> GetMailingLabelsAsync(MailingLabelQueryDTO query, int maxRows);
    }
}
