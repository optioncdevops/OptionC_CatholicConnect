namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One resource row of the staff list.
    /// </summary>
    public class CatholicResourceListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 1 link, 2 parish item.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the address.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Gets or sets the order.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets whether the resource has an uploaded file (served by ResourceController.GetResourceFile).</summary>
        public bool HasFile { get; set; }

        /// <summary>Gets or sets the name the file was uploaded under (shown only), empty when the resource has no file.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the link is church-wide (shared by every parish, read-only here).</summary>
        public bool IsChurchWide { get; set; }
    }
}
