namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationAbsence
{
    /// <summary>
    /// The fields of the absence dialog (decision RC8, record only per owner answer Q2) shared by the add and the edit DTO: the purpose, where the member stays, the contact,
    /// the start, the expected return, the return (a past absence can be recorded whole) and the notes.
    /// </summary>
    public class CongregationAbsenceFieldsDTO
    {
        /// <summary>Gets or sets the purpose (dbo.AbsencePurpose.Id).</summary>
        public int AbsencePurposeId { get; set; }

        /// <summary>Gets or sets the country (dbo.Country.Id).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the host institution, or null.</summary>
        public string? HostInstitution { get; set; }

        /// <summary>Gets or sets the address while away, or null.</summary>
        public string? AddressAbroad { get; set; }

        /// <summary>Gets or sets the contact phone while away, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the contact e-mail address while away, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the start date.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the expected return date, or null; not before the start date.</summary>
        public DateTime? ExpectedReturnDate { get; set; }

        /// <summary>Gets or sets the return date, or null; not before the start date and not in the future.</summary>
        public DateTime? ReturnDate { get; set; }

        /// <summary>Gets or sets plain-text notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO of the Add Absence dialog: the member and the absence fields. Bound from the JSON body of {Men|Women}CongregationAbsenceController.SaveAbsence.
    /// </summary>
    public class CongregationAbsenceDTO: CongregationAbsenceFieldsDTO
    {
        /// <summary>Gets or sets the member (dbo.CongregationMember.Id) of a presence of the diocese and type.</summary>
        public int MemberId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Edit Absence dialog: the absence and its fields (the member never changes). Bound from the JSON body of
    /// {Men|Women}CongregationAbsenceController.UpdateAbsence.
    /// </summary>
    public class CongregationAbsenceUpdateDTO: CongregationAbsenceFieldsDTO
    {
        /// <summary>Gets or sets the absence identifier (dbo.CongregationAbsence.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the Record Return dialog: the absence and its return date. Bound from the JSON body of {Men|Women}CongregationAbsenceController.RecordReturn.
    /// </summary>
    public class CongregationAbsenceReturnDTO
    {
        /// <summary>Gets or sets the absence identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the return date; not in the future, not before the start date.</summary>
        public DateTime? ReturnDate { get; set; }
    }

    /// <summary>
    /// Query of the Away And Abroad tabs: the presence (Congregation Details) or the member (Member Details), the shared paging, search (prefix of the member's first or last
    /// name, the city or the host institution) and sort (member, purpose, country, city, startDate, expectedReturnDate, returnDate, status), and the optional status filter
    /// (1 Planned, 2 Away Now, 3 Overdue, 4 Returned). Bound from the query string of {Men|Women}CongregationAbsenceController.GetAbsences.
    /// </summary>
    public class CongregationAbsenceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose members' absences are listed, or null when a member is given.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the member whose absences are listed, or null when a presence is given.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the status filter (CongregationAbsenceStatus; 2 Away Now also matches Overdue), or null for every absence.</summary>
        public byte? Status { get; set; }
    }
}
