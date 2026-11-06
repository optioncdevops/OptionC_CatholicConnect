namespace CatholicConnect.Unified.Models
{
    /// <summary>
    /// One page of a server-side list: the rows of the page and the count of all rows the query matches, so the frontend table can
    /// draw its pager without loading the whole list. It is the ResultData of a list action.
    /// </summary>
    /// <typeparam name="T">Type of a row (a Result class).</typeparam>
    public class PagedResult<T>
    {
        /// <summary>
        /// Gets or sets the rows of the requested page.
        /// </summary>
        public List<T> Items { get; set; } = [];

        /// <summary>
        /// Gets or sets the number of rows the query matches over all pages.
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// Gets or sets the page number of the rows, starting at 1.
        /// </summary>
        public int PageNumber { get; set; }

        /// <summary>
        /// Gets or sets the page size the rows were read with.
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// Gets the number of pages: the total count divided by the page size, rounded up; zero when the page size is not positive.
        /// </summary>
        public int TotalPages => PageSize > 0 ? (TotalCount + PageSize - 1) / PageSize : 0;
    }
}
