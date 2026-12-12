namespace CatholicConnect.AIAssistant.Application.Contracts.AIFaq
{
    /// <summary>
    /// Finds the name of an organization (a diocese, parish, congregation, province or seminary) in a text, against a list of normalized names that the service keeps in memory for a few minutes
    /// (AIChat:FaqTenantNamesCacheMinutes), so a FAQ answer, a question or a sample is checked without a database call per message. The check is global: any organization name counts, the user's own
    /// included, because a FAQ answer is text every account sees.
    /// </summary>
    public interface IAIFaqTenantNameService
    {
        #region GET Methods

        /// <summary>
        /// Says whether a text holds the name of any organization.
        /// </summary>
        /// <param name="text">The text to search.</param>
        /// <returns>True when a name is in the text. An exception when the list cannot be loaded: the caller fails closed (a FAQ answer is not served, a statistic is not recorded, staff cannot save).</returns>
        Task<bool> ContainsTenantNameAsync(string? text);

        #endregion GET Methods
    }
}
