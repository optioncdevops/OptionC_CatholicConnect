namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.CongregationRequest
{
    /// <summary>
    /// The columns every request output shows: who asked, for what, and the state of the review.
    /// </summary>
    public class CongregationRequestBaseResult
    {
        /// <summary>
        /// Gets or sets the request identifier (dbo.CongregationRequest.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the requesting diocese.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the name of the requesting diocese.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the type asked for: 1 Men, 2 Women.
        /// </summary>
        public byte CongregationType { get; set; }

        /// <summary>
        /// Gets or sets the congregation name as the diocese typed it.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the abbreviation as the diocese typed it, or null.
        /// </summary>
        public string? Abbreviation { get; set; }

        /// <summary>
        /// Gets or sets the province name as the diocese typed it, or null.
        /// </summary>
        public string? ProvinceName { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn.
        /// </summary>
        public byte Status { get; set; }

        /// <summary>
        /// Gets or sets when the request was sent (UTC).
        /// </summary>
        public DateTime RequestedAt { get; set; }

        /// <summary>
        /// Gets or sets when the request was approved or rejected (UTC), or null.
        /// </summary>
        public DateTime? ReviewedAt { get; set; }

        /// <summary>
        /// Gets or sets the reason of a rejection, or null.
        /// </summary>
        public string? ReviewNote { get; set; }

        /// <summary>
        /// Gets or sets the congregation an approval created or linked, or null.
        /// </summary>
        public int? CongregationId { get; set; }

        /// <summary>
        /// Gets or sets the name of that congregation, or null.
        /// </summary>
        public string? CongregationName { get; set; }

        /// <summary>
        /// Gets or sets the canonical right the diocese stated (1 Pontifical, 2 Diocesan; Approve As New uses it, Diocesan with the requesting diocese as home
        /// diocese), or null when not stated (approved as Pontifical). Script 484.
        /// </summary>
        public byte? CanonicalRight { get; set; }

        /// <summary>
        /// Gets or sets the form the diocese stated (1 Religious Institute, 2 Society Of Apostolic Life), or null when not stated (approved as Religious Institute).
        /// </summary>
        public byte? InstituteForm { get; set; }

        /// <summary>
        /// Gets or sets Clerical (true) or Lay (false) for a men's request, or null (a women's request, or not stated).
        /// </summary>
        public bool? IsClerical { get; set; }
    }

    /// <summary>
    /// One row of the request list. Mapped by Dapper from result 1 of dbo.usp_CongregationRequest_Manage (ActionId 5).
    /// </summary>
    public class CongregationRequestListResult: CongregationRequestBaseResult
    {
    }

    /// <summary>
    /// One request with the website, notes and who sent it. Mapped by Dapper from result 1 of dbo.usp_CongregationRequest_Manage (ActionId 6), with its own row
    /// type (backend Dapper pitfall).
    /// </summary>
    public class CongregationRequestResult: CongregationRequestBaseResult
    {
        /// <summary>
        /// Gets or sets the website the diocese typed, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the notes of the diocese, or null.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// Gets or sets the Diocese.Institute row the request was made from (RC10), or null.
        /// </summary>
        public int? LegacyInstituteId { get; set; }

        /// <summary>
        /// Gets or sets the name of the diocese user who sent the request, or null.
        /// </summary>
        public string? RequestedByName { get; set; }
    }

    /// <summary>
    /// A congregation of the master with a name or abbreviation like the request's, shown on the review page so the reviewer can link instead of creating a duplicate.
    /// Mapped by Dapper from result 2 of dbo.usp_CongregationRequest_Manage (ActionId 6).
    /// </summary>
    public class CongregationSimilarResult
    {
        /// <summary>
        /// Gets or sets the congregation identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the congregation name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the abbreviation, or null.
        /// </summary>
        public string? Abbreviation { get; set; }

        /// <summary>
        /// Gets or sets the canonical right: 1 Pontifical, 2 Diocesan.
        /// </summary>
        public byte CanonicalRight { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the congregation is active (only an active one can be linked).
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the number of dioceses the congregation is present in.
        /// </summary>
        public int DioceseCount { get; set; }
    }

    /// <summary>
    /// The review page: the request and up to ten similar congregations of the same type.
    /// </summary>
    public class CongregationRequestDetailResult
    {
        /// <summary>
        /// Gets or sets the request.
        /// </summary>
        public CongregationRequestResult Request { get; set; } = new();

        /// <summary>
        /// Gets or sets the similar congregations (same abbreviation first, then names starting with the request's first word).
        /// </summary>
        public List<CongregationSimilarResult> SimilarCongregations { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the approval (dbo.usp_CongregationRequest_Manage ActionId 3).
    /// </summary>
    public class CongregationRequestApproveResult
    {
        /// <summary>
        /// Gets or sets the result: 1 approved, or a CongregationRequestSaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the congregation created or linked, or null when refused.
        /// </summary>
        public int? CongregationId { get; set; }

        /// <summary>
        /// Gets or sets the presence of the requesting diocese, or null when refused.
        /// </summary>
        public int? PresenceId { get; set; }
    }

    /// <summary>
    /// The result codes of the review actions of dbo.usp_CongregationRequest_Manage (approve, reject).
    /// </summary>
    public enum CongregationRequestSaveStatus
    {
        /// <summary>Approve as new: a congregation of that type and name exists (link to it instead).</summary>
        NameExists = -99,

        /// <summary>The request is no longer pending.</summary>
        NotPending = -97,

        /// <summary>The linked congregation is of the other type.</summary>
        TypeMismatch = -96,

        /// <summary>The linked congregation does not exist or is inactive.</summary>
        CongregationNotValid = -95,

        /// <summary>A rejection without a note.</summary>
        NoteRequired = -94,

        /// <summary>The request does not exist.</summary>
        NotFound = 0,

        /// <summary>The request was approved or rejected.</summary>
        Done = 1
    }
}
