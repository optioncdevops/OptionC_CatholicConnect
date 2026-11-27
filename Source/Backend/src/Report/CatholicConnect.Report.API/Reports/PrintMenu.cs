namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// The reports the Report Portal list page offers, with the filters of each one's parameter box. Add a report here when it is added to
    /// PrintCatalog and LayoutFactory (a test checks that every item opens in LayoutFactory).
    /// </summary>
    public static class PrintMenu
    {
        /// <summary>The sort columns of the Diocese List (the column keys of the Parish Acutis "Diocese Details" page).</summary>
        private static readonly IReadOnlyList<PrintFilterOption> _dioceseSortOptions =
        [
            new(string.Empty, "Default"),
            new("code", "Id"),
            new("name", "Diocese Name"),
            new("startedOn", "Start Date"),
            new("establishedOn", "Establishment Date"),
            new("isClosed", "Status"),
        ];

        /// <summary>The filters shared by the reports over the Diocese List rows.</summary>
        private static readonly IReadOnlyList<PrintFilterField> _dioceseFilters =
        [
            new PrintFilterField { Key = PrintCatalog.SearchParameter, Label = "Search", Kind = PrintFilterKind.Text, MaxLength = Paging.MaxSearchLength },
            new PrintFilterField { Key = PrintCatalog.IsClosedParameter, Label = "Status", Kind = PrintFilterKind.Choice, Options = [new(string.Empty, "All"), new("false", "Open"), new("true", "Closed")] },
            new PrintFilterField { Key = PrintCatalog.SortByParameter, Label = "Sort By", Kind = PrintFilterKind.Choice, Options = _dioceseSortOptions },
            new PrintFilterField { Key = PrintCatalog.SortDescendingParameter, Label = "Descending", Kind = PrintFilterKind.Toggle },
        ];

        /// <summary>Gets the reports of the list, in the order shown.</summary>
        public static IReadOnlyList<PrintMenuItem> Items { get; } =
        [
            new PrintMenuItem { Name = PrintCatalog.DioceseList, Module = PrintModule.Diocese, Title = "Diocese List", Description = "Every diocese with its dates, contact and status (A4 landscape).", Filters = _dioceseFilters },
            new PrintMenuItem { Name = PrintCatalog.Users, Module = PrintModule.Diocese, Title = "Diocese Contacts", Description = "The code, email and mobile of every diocese (designer layout).", Filters = _dioceseFilters },
        ];

        /// <summary>
        /// Gives the reports of one module of the menu bar. An absent or unknown module name gives the first module (Diocese).
        /// </summary>
        /// <param name="module">The module name from the "module" query value (case-insensitive), or null.</param>
        /// <returns>The module shown and its reports.</returns>
        public static PrintMenuSection Section(string? module)
        {
            var chosen = Enum.TryParse(module, ignoreCase: true, out PrintModule parsed) && Enum.IsDefined(parsed) ? parsed : PrintModule.Diocese;
            return new PrintMenuSection(chosen, [.. Items.Where(item => item.Module == chosen)]);
        }

        /// <summary>The JSON options of the starting parameters (indented, so the box shows one parameter per line).</summary>
        private static readonly JsonSerializerOptions _sampleJsonOptions = new() { WriteIndented = true };

        /// <summary>
        /// Builds the JSON the parameter box of a report starts with: every parameter of the report with its "leave out" value (null for a text
        /// or a choice, false for a toggle), so the user only fills in what is needed.
        /// </summary>
        /// <param name="item">The report.</param>
        /// <returns>The JSON object, indented.</returns>
        public static string SampleParameters(PrintMenuItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            var sample = item.Filters.ToDictionary(filter => filter.Key, filter => filter.Kind == PrintFilterKind.Toggle ? (object?)false : null, StringComparer.Ordinal);
            return JsonSerializer.Serialize(sample, _sampleJsonOptions);
        }

        /// <summary>
        /// Finds a report of the list by name (case-insensitive).
        /// </summary>
        /// <param name="name">The report name.</param>
        /// <returns>The report, or null when the list has no such report.</returns>
        public static PrintMenuItem? Find(string? name)
        {
            return Items.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
