namespace CatholicConnect.Report.Application.Contracts.Engine
{
    /// <summary>
    /// The reports of the service: every IReportDefinition registered in ServiceExtension, looked up by key.
    /// </summary>
    public interface IReportCatalog
    {
        /// <summary>
        /// Lists every report of the service.
        /// </summary>
        /// <returns>The report definitions, ordered by title.</returns>
        IReadOnlyList<IReportDefinition> GetDefinitions();

        /// <summary>
        /// Finds a report by key.
        /// </summary>
        /// <param name="key">The report key; compared without regard to letter case.</param>
        /// <returns>The report definition, or null when no report has that key.</returns>
        IReportDefinition? FindDefinition(string key);
    }
}
