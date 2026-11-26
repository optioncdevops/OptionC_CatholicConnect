namespace CatholicConnect.Report.Application.Services.Engine
{
    /// <summary>
    /// The reports of the service, built once from every IReportDefinition registered in ServiceExtension (registered as a singleton). Two definitions
    /// with the same key (ignoring letter case) are a programming error: creating the catalog throws ArgumentException naming the key.
    /// </summary>
    /// <param name="definitions">Every registered report definition.</param>
    public class ReportCatalog(IEnumerable<IReportDefinition> definitions): IReportCatalog
    {
        private readonly Dictionary<string, IReportDefinition> _byKey = definitions.ToDictionary(definition => definition.Key, StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Lists every report of the service.
        /// </summary>
        /// <returns>The report definitions, ordered by title (invariant culture).</returns>
        public IReadOnlyList<IReportDefinition> GetDefinitions()
        {
            return [.. _byKey.Values.OrderBy(definition => definition.Title, StringComparer.InvariantCultureIgnoreCase)];
        }

        /// <summary>
        /// Finds a report by key, without regard to letter case.
        /// </summary>
        /// <param name="key">The report key.</param>
        /// <returns>The report definition, or null when no report has that key (or the key is null).</returns>
        public IReportDefinition? FindDefinition(string key)
        {
            return key is not null && _byKey.TryGetValue(key, out var definition) ? definition : null;
        }
    }
}
