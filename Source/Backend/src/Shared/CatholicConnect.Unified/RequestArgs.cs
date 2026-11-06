namespace CatholicConnect.Unified
{
    /// <summary>
    /// Server-side paging, searching and sorting request in the DataTables parameter format.
    /// </summary>
    public class RequestArgs
    {
        /// <summary>
        /// Gets or sets the draw counter echoed back so the client can match responses to requests.
        /// </summary>
        public int Draw { get; set; }

        /// <summary>
        /// Gets or sets the zero-based index of the first record to return.
        /// </summary>
        public int Start { get; set; }

        /// <summary>
        /// Gets or sets the number of records to return.
        /// </summary>
        public int Length { get; set; }

        /// <summary>
        /// Gets or sets the global search text.
        /// </summary>
        public string SearchValue { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the data name of the column used for sorting.
        /// </summary>
        public string SortColumn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sort direction ("asc" or "desc").
        /// </summary>
        public string SortColumnDirection { get; set; } = string.Empty;

        /// <summary>
        /// Gets the number of records per page (same as <see cref="Length"/>).
        /// </summary>
        public int PageSize => Length;

        /// <summary>
        /// Gets the number of records to skip (same as <see cref="Start"/>).
        /// </summary>
        public int Skip => Start;
    }

    /// <summary>
    /// Paged response that wraps one page of rows with the record counts.
    /// </summary>
    /// <typeparam name="T">Type of the rows returned.</typeparam>
    /// <param name="draw">Draw counter copied from the request.</param>
    /// <param name="recordsFiltered">Number of records that match the search filter.</param>
    /// <param name="recordsTotal">Total number of records before filtering.</param>
    /// <param name="data">Rows of the current page.</param>
    public class ResponseData<T>(int draw, int recordsFiltered, int recordsTotal, IList<T> data)
    {
        /// <summary>
        /// Gets or sets the draw counter copied from the request.
        /// </summary>
        public int Draw { get; set; } = draw;

        /// <summary>
        /// Gets or sets the number of records that match the search filter.
        /// </summary>
        public int RecordsFiltered { get; set; } = recordsFiltered;

        /// <summary>
        /// Gets or sets the total number of records before filtering.
        /// </summary>
        public int RecordsTotal { get; set; } = recordsTotal;

        /// <summary>
        /// Gets or sets the rows of the current page.
        /// </summary>
        public IList<T> Data { get; set; } = data;
    }
}
