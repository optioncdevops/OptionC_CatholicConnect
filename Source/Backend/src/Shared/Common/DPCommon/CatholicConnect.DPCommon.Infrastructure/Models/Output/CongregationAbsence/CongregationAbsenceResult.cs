namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationAbsence
{
    /// <summary>
    /// The columns every absence output shows (dbo.usp_CongregationAbsence_Manage ActionIds 5 and 6): the absence, its member and presence, the purpose, the place, the
    /// contact, the dates, the status derived on read and whether the member is abroad.
    /// </summary>
    public class CongregationAbsenceBaseResult
    {
        /// <summary>Gets or sets the absence identifier (dbo.CongregationAbsence.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the presence of the member.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the member's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the purpose.</summary>
        public int AbsencePurposeId { get; set; }

        /// <summary>Gets or sets the purpose name.</summary>
        public string AbsencePurposeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the country.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the host institution, or null.</summary>
        public string? HostInstitution { get; set; }

        /// <summary>Gets or sets the address while away, or null.</summary>
        public string? AddressAbroad { get; set; }

        /// <summary>Gets or sets the contact phone, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the contact e-mail address, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the expected return date, or null.</summary>
        public DateTime? ExpectedReturnDate { get; set; }

        /// <summary>Gets or sets the return date, or null.</summary>
        public DateTime? ReturnDate { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the derived status (CongregationAbsenceStatus: 1 Planned, 2 Away, 3 Overdue, 4 Returned).</summary>
        public byte AbsenceStatus { get; set; }

        /// <summary>Gets or sets whether the country differs from the diocese's country.</summary>
        public bool IsAbroad { get; set; }
    }

    /// <summary>
    /// One row of the Away And Abroad tabs (result 1 of ActionId 6), its own row type next to the detail (backend Dapper pitfall).
    /// </summary>
    public class CongregationAbsenceListResult: CongregationAbsenceBaseResult
    {
    }

    /// <summary>
    /// One absence (ActionId 5): the Edit Absence dialog.
    /// </summary>
    public class CongregationAbsenceDetailResult: CongregationAbsenceBaseResult
    {
    }

    /// <summary>
    /// The options of the absence dialog (ActionId 7): the purposes, the countries and the diocese's country (the default selection).
    /// </summary>
    public class CongregationAbsenceOptionsResult
    {
        /// <summary>Gets or sets the active purposes.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> Purposes { get; set; } = [];

        /// <summary>Gets or sets the active countries.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the country of the signed-in user's diocese, or null.</summary>
        public int? DioceseCountryId { get; set; }
    }
}
