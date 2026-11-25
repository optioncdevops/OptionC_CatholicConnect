namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationPresence
{
    /// <summary>
    /// Input DTO of the Add Congregation dialog of a Religious Men or Women Congregations page: the congregation of the master, its province in the diocese and the
    /// arrival date. The diocese, the type and the user come from the server. Bound from the JSON body of {Men|Women}CongregationController.SaveCongregation.
    /// </summary>
    public class CongregationPresenceDTO
    {
        /// <summary>Gets or sets the congregation of the master (dbo.Congregation.Id); it must be active, of the menu's type and not yet present in the diocese.</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the province of that congregation the community in the diocese belongs to, or null.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the date the congregation arrived in the diocese, or null; never in the future.</summary>
        public DateTime? ArrivedOn { get; set; }
    }

    /// <summary>
    /// Input DTO of the edit form of a congregation present in the diocese (Religious Men or Women Congregations): the province, the dates, the status, the agreement, the
    /// diocese's contact and the notes. The congregation of a presence never changes; the diocese, the type and the user come from the server. Bound from the JSON body of
    /// {Men|Women}CongregationController.UpdateCongregation.
    /// </summary>
    public class CongregationPresenceUpdateDTO
    {
        /// <summary>Gets or sets the presence identifier (dbo.CongregationPresence.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the province of the congregation, or null.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the arrival date, or null; never in the future.</summary>
        public DateTime? ArrivedOn { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 Withdrawn.</summary>
        public byte Status { get; set; } = (byte)CongregationPresenceStatus.Active;

        /// <summary>Gets or sets the withdrawal date: required when the status is Withdrawn, ignored otherwise.</summary>
        public DateTime? WithdrawnOn { get; set; }

        /// <summary>Gets or sets the date the agreement with the diocese was signed, or null.</summary>
        public DateTime? AgreementSignedOn { get; set; }

        /// <summary>Gets or sets the last day of the agreement, or null; not before the signing date.</summary>
        public DateTime? AgreementValidTo { get; set; }

        /// <summary>Gets or sets the diocese's contact for the congregation, or null.</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact's e-mail address, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact's phone number, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets plain-text notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Query of the congregations present in the diocese for one type: the shared paging, search (prefix of the congregation name or abbreviation) and sort (name,
    /// abbreviation, province, arrivedOn, status) and the optional status filter. Bound from the query string of {Men|Women}CongregationController.GetCongregations.
    /// </summary>
    public class CongregationPresenceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Active, 2 Withdrawn), or null for both.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// Query of the master search of the Add Congregation dialog: the prefix of the name or abbreviation; at most CongregationLimits.MasterOptionsMaxRows rows are
    /// returned. Bound from the query string of {Men|Women}CongregationController.GetMasterOptions.
    /// </summary>
    public class CongregationMasterQueryDTO
    {
        /// <summary>Gets or sets the prefix of the congregation name or abbreviation, or null for the first rows by name.</summary>
        public string? Search { get; set; }
    }
}
