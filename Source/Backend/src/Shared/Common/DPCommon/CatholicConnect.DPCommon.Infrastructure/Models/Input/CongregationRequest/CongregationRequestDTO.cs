namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationRequest
{
    /// <summary>
    /// Input DTO of the Request New Congregation dialog: a congregation the master does not hold yet, as the diocese knows it. The diocese, the type and the user come
    /// from the server; the Acutis review approves or rejects it. Bound from the JSON body of {Men|Women}CongregationRequestController.SaveRequest.
    /// </summary>
    public class CongregationRequestDTO
    {
        /// <summary>Gets or sets the congregation name (required).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation (postnominal letters), or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the province the community in the diocese belongs to, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the website of the congregation (http or https), or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the notes for the reviewer, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The request a withdrawal names: its identifier. Bound from the JSON body of {Men|Women}CongregationRequestController.WithdrawRequest.
    /// </summary>
    public class CongregationRequestIdDTO
    {
        /// <summary>Gets or sets the request identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the diocese's own requests of one type (My Requests tab): the shared paging, search (name prefix) and sort (pending first then newest by default;
    /// requestedAt, name, status) and the optional status filter. Bound from the query string of {Men|Women}CongregationRequestController.GetRequests.
    /// </summary>
    public class CongregationRequestQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn), or null for all.</summary>
        public byte? Status { get; set; }
    }
}
