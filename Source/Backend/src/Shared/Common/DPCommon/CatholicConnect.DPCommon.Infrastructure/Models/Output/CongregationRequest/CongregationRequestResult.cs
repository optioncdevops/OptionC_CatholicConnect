namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationRequest
{
    /// <summary>
    /// The columns every request output of the diocese shows: what was asked and the state of the review.
    /// </summary>
    public class CongregationRequestBaseResult
    {
        /// <summary>Gets or sets the request identifier (dbo.CongregationRequest.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the requesting diocese.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the name of the requesting diocese.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type asked for: 1 Men, 2 Women.</summary>
        public byte CongregationType { get; set; }

        /// <summary>Gets or sets the congregation name as typed.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the abbreviation as typed, or null.</summary>
        public string? Abbreviation { get; set; }

        /// <summary>Gets or sets the province name as typed, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the status: 1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets when the request was sent (UTC).</summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>Gets or sets when the request was approved or rejected (UTC), or null.</summary>
        public DateTime? ReviewedAt { get; set; }

        /// <summary>Gets or sets the reason of a rejection, or null.</summary>
        public string? ReviewNote { get; set; }

        /// <summary>Gets or sets the congregation an approval created or linked, or null.</summary>
        public int? CongregationId { get; set; }

        /// <summary>Gets or sets the name of that congregation, or null.</summary>
        public string? CongregationName { get; set; }
    }

    /// <summary>
    /// One row of the My Requests list. Mapped by Dapper from result 1 of dbo.usp_CongregationRequest_Manage (ActionId 5), with its own row type (backend Dapper
    /// pitfall).
    /// </summary>
    public class CongregationRequestListResult: CongregationRequestBaseResult
    {
    }
}
