namespace CatholicConnect.Report.Infrastructure.Common.Models
{
    /// <summary>
    /// Base class of the query DTO of every server-side list. A list query inherits it and adds its own filters, so the page, the
    /// search text and the sort are declared once; the frontend sends exactly these fields (pageNumber, pageSize, search, sortBy,
    /// sortDescending).
    /// </summary>
    public class PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the page to return, starting at 1.
        /// </summary>
        public int PageNumber { get; set; } = Constant.Paging.DefaultPageNumber;

        /// <summary>
        /// Gets or sets the number of rows in a page, at most <see cref="Constant.Paging.MaxPageSize"/>.
        /// </summary>
        public int PageSize { get; set; } = Constant.Paging.DefaultPageSize;

        /// <summary>
        /// Gets or sets the search text, or null for no search. The procedure matches it with a parameter, never concatenated.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Gets or sets the name of the sort column, or null for the default order. The procedure maps the name to a column through
        /// a fixed whitelist; an unknown name falls back to the default order.
        /// </summary>
        public string? SortBy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the sort is descending.
        /// </summary>
        public bool SortDescending { get; set; }
    }
}
