namespace CatholicConnect.Report.API.Models.ReportPortal
{
    /// <summary>
    /// The modules of the Report Portal menu bar; each report belongs to one, and the list page shows the reports of the module chosen.
    /// </summary>
    public enum PrintModule
    {
        /// <summary>The diocese reports.</summary>
        Diocese,

        /// <summary>The parish reports.</summary>
        Parish,

        /// <summary>The event reports.</summary>
        Event,

        /// <summary>The donor reports.</summary>
        Donor,
    }

    /// <summary>
    /// The model of the Report Portal list page: the module chosen in the menu bar and its reports.
    /// </summary>
    /// <param name="Module">The module shown.</param>
    /// <param name="Items">The reports of that module, in the order shown (empty when the module has none yet).</param>
    public sealed record PrintMenuSection(PrintModule Module, IReadOnlyList<PrintMenuItem> Items);

    /// <summary>
    /// The kind of input a print filter shows in the parameter box of the Report Portal viewer page.
    /// </summary>
    public enum PrintFilterKind
    {
        /// <summary>A text box.</summary>
        Text,

        /// <summary>A drop-down of fixed options.</summary>
        Choice,

        /// <summary>A check box; checked sends "true".</summary>
        Toggle,
    }

    /// <summary>
    /// One option of a Choice filter: the value sent in the report URL and its label.
    /// </summary>
    /// <param name="Value">The value sent (empty means the parameter is left out).</param>
    /// <param name="Label">The label shown (Title Case).</param>
    public sealed record PrintFilterOption(string Value, string Label);

    /// <summary>
    /// One filter of a report: a URL parameter of PrintCatalog and how the parameter box asks for it.
    /// </summary>
    public sealed class PrintFilterField
    {
        /// <summary>Gets the URL parameter name (a PrintCatalog parameter constant).</summary>
        public required string Key { get; init; }

        /// <summary>Gets the label shown above the input (Title Case).</summary>
        public required string Label { get; init; }

        /// <summary>Gets the kind of input.</summary>
        public PrintFilterKind Kind { get; init; }

        /// <summary>Gets the longest text a Text filter accepts (0 for no limit in the page; the server validator still applies).</summary>
        public int MaxLength { get; init; }

        /// <summary>Gets the options of a Choice filter, the first one selected.</summary>
        public IReadOnlyList<PrintFilterOption> Options { get; init; } = [];
    }

    /// <summary>
    /// One report of the Report Portal list: its name (the report URL before "?"), title, description and filters.
    /// </summary>
    public sealed class PrintMenuItem
    {
        /// <summary>Gets the report name, a PrintCatalog constant known to LayoutFactory.</summary>
        public required string Name { get; init; }

        /// <summary>Gets the module of the menu bar the report is listed under.</summary>
        public required PrintModule Module { get; init; }

        /// <summary>Gets the title shown in the list and on the viewer page (Title Case).</summary>
        public required string Title { get; init; }

        /// <summary>Gets the one-line description shown in the list.</summary>
        public required string Description { get; init; }

        /// <summary>Gets the filters of the parameter box, in the order shown.</summary>
        public IReadOnlyList<PrintFilterField> Filters { get; init; } = [];
    }

    /// <summary>
    /// The model of the Report Portal sign-in page: the posted e-mail and password of an Acutis account, and the refusal message shown after a
    /// failed attempt.
    /// </summary>
    public sealed class ReportPortalLoginForm
    {
        /// <summary>Gets or sets the e-mail address typed.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the password typed (never sent back to the page).</summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>Gets or sets the message of a refused sign-in (from ReportMessages), or null.</summary>
        public string? ErrorMessage { get; set; }
    }
}
