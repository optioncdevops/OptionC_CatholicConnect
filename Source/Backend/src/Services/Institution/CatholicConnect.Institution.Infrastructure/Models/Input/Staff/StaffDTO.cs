namespace CatholicConnect.Institution.Infrastructure.Models.Input.Staff
{
    /// <summary>
    /// The staff row a Staff action works on (dbo.InstitutionStaff.Id of the token's institution). The body of StaffController.DeleteStaff (query) and the base of every
    /// body that names one row.
    /// </summary>
    public class StaffIdDTO
    {
        /// <summary>Gets or sets the staff row.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The fields of a staff row the add and edit forms share (decisions IN10, IN32): the job role, Date From, notes and, for a person entered by the institution, the names,
    /// e-mail, phone and address (ignored for a picked person, whose copy was taken when it was added). Checked by StaffBaseDTOValidator.
    /// </summary>
    public class StaffBaseDTO
    {
        /// <summary>Gets or sets the job role (Institution.JobRole.Id, an active role of the institution).</summary>
        public int JobRoleId { get; set; }

        /// <summary>Gets or sets the first day in the role.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets free notes on the row.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the first name of a person entered by the institution.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name of a person entered by the institution.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the e-mail of a person entered by the institution (needed for Can Sign In).</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the phone of a person entered by the institution.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the first address line.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state (dbo.State.Id).</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country (dbo.Country.Id).</summary>
        public int? CountryId { get; set; }
    }

    /// <summary>
    /// The body of StaffController.SaveStaff: who the person is (entered, or a member, pastor or religious picked from the diocese) and the shared fields. Checked by
    /// StaffDTOValidator.
    /// </summary>
    public class StaffDTO: StaffBaseDTO
    {
        /// <summary>Gets or sets the source of the person: 1 entered, 3 parish member, 4 pastor, 5 religious (StaffSource; 2 is never chosen).</summary>
        public int PersonSource { get; set; }

        /// <summary>Gets or sets the picked person (Parish.Member, dbo.UserDetails or dbo.ReligiousPerson id), or null for an entered person.</summary>
        public int? PersonId { get; set; }
    }

    /// <summary>
    /// The body of StaffController.UpdateStaff: the current row and its shared fields; a different job role is a role change (the row ends, a new one starts on Date From).
    /// Checked by StaffUpdateDTOValidator.
    /// </summary>
    public class StaffUpdateDTO: StaffBaseDTO
    {
        /// <summary>Gets or sets the staff row.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The body of StaffController.EndStaff: the row and its last day. Checked by StaffEndDTOValidator.
    /// </summary>
    public class StaffEndDTO: StaffIdDTO
    {
        /// <summary>Gets or sets the last day in the role (not in the future).</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// The body of StaffController.SetStaffSignIn: the row and whether its person may sign in (IN10; Admin only).
    /// </summary>
    public class StaffSignInDTO: StaffIdDTO
    {
        /// <summary>Gets or sets a value indicating whether the login is switched on (account and invitation) or off.</summary>
        public bool CanSignIn { get; set; }
    }

    /// <summary>
    /// The body of StaffController.SetStaffAdmin: the row and whether its person is an Institution Admin (IN9; Admin only).
    /// </summary>
    public class StaffAdminDTO: StaffIdDTO
    {
        /// <summary>Gets or sets a value indicating whether the row is marked Admin.</summary>
        public bool IsPortalAdmin { get; set; }
    }

    /// <summary>
    /// The query of the Staff list: the shared paging, search (name, e-mail, job role) and sort (StaffLimits.SortColumns), and the filters. Bound from the query string of
    /// StaffController.GetStaffList.
    /// </summary>
    public class StaffQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter: 1 current, 2 past, null all.</summary>
        public int? Status { get; set; }

        /// <summary>Gets or sets the job role filter, or null for all.</summary>
        public int? JobRoleId { get; set; }

        /// <summary>Gets or sets the source filter (1 to 5), or null for all.</summary>
        public int? Source { get; set; }
    }

    /// <summary>
    /// The query of the person picker of the staff form: the source (3 member, 4 pastor, 5 religious), the search text (required) and the page. Bound from the query string of
    /// StaffController.GetStaffPeople.
    /// </summary>
    public class StaffPersonQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the kind of person searched: 3 parish member, 4 pastor, 5 religious.</summary>
        public int PersonSource { get; set; }
    }
}
