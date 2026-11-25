namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CongregationRequest
{
    /// <summary>
    /// Query of the requests of the dioceses for a new congregation, as the Acutis review sees them (every diocese): paging, search (name prefix), sort (pending
    /// first then newest by default; requestedAt, name, diocese, status, type) and the optional status, type and diocese filters. Bound from the query string of
    /// CongregationRequestController.GetRequests.
    /// </summary>
    public class CongregationRequestQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the status filter (1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn), or null for all.
        /// </summary>
        public byte? Status { get; set; }

        /// <summary>
        /// Gets or sets the type filter (1 Men, 2 Women), or null for both.
        /// </summary>
        public byte? CongregationType { get; set; }

        /// <summary>
        /// Gets or sets the diocese filter, or null for every diocese.
        /// </summary>
        public int? DioceseId { get; set; }
    }

    /// <summary>
    /// The request a review answers: its identifier.
    /// </summary>
    public class CongregationRequestIdDTO
    {
        /// <summary>
        /// Gets or sets the request identifier.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the approval of a request: as a new congregation (CongregationId null) or linked to an existing congregation of the same type. Bound from the
    /// JSON body of CongregationRequestController.ApproveRequest.
    /// </summary>
    public class CongregationRequestApproveDTO: CongregationRequestIdDTO
    {
        /// <summary>
        /// Gets or sets the existing congregation the request is linked to, or null to create the congregation from the request.
        /// </summary>
        public int? CongregationId { get; set; }
    }

    /// <summary>
    /// Input DTO of the rejection of a request with the note the diocese reads. Bound from the JSON body of CongregationRequestController.RejectRequest.
    /// </summary>
    public class CongregationRequestRejectDTO: CongregationRequestIdDTO
    {
        /// <summary>
        /// Gets or sets the reason of the rejection (required).
        /// </summary>
        public string ReviewNote { get; set; } = string.Empty;
    }
}
