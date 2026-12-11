namespace CatholicConnect.Institution.Infrastructure.Models.Output.Menu
{
    /// <summary>
    /// One entry of the menu of the signed-in account in its institution (action 2 of Institution.usp_ModuleRight_Manage: Institution.ModuleFeature with the effective right).
    /// </summary>
    public class MenuFeatureResult
    {
        /// <summary>Gets or sets the feature identifier (Institution.ModuleFeature.Id).</summary>
        public int FeatureId { get; set; }

        /// <summary>Gets or sets the parent feature of a child entry, or null.</summary>
        public int? ParentId { get; set; }

        /// <summary>Gets or sets the menu text.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind: 0 section header, 1 top item, 2 child.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the route of the page, or null for a header.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the lucide icon name of a top item, or null.</summary>
        public string? Icon { get; set; }

        /// <summary>Gets or sets the position in the menu.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets the effective access: 1 Read/Write (Manage), 2 Read Only (View).</summary>
        public byte AccessRight { get; set; }
    }
}
