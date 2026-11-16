namespace CatholicConnect.Parish.Application.Contracts.Report
{
    /// <summary>
    /// Business logic of the mailing labels of the Parish microservice (feature 71, decision P75).
    /// </summary>
    public interface IMailingLabelService
    {
        /// <summary>
        /// Returns the mailing labels of a target in a format.
        /// </summary>
        /// <param name="query">The target and the format.</param>
        /// <returns>ResultArgs containing the labels.</returns>
        Task<ResultArgs> GetMailingLabelsAsync(MailingLabelQueryDTO query);
    }
}
