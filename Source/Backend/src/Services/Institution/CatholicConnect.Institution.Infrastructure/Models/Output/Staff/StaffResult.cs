namespace CatholicConnect.Institution.Infrastructure.Models.Output.Staff
{
    /// <summary>
    /// The columns every staff output shows (Institution.usp_Staff_Manage, script 730): the row, the person's names and e-mail, the job role, the dates, the login and the flags.
    /// </summary>
    public class StaffBaseResult
    {
        /// <summary>Gets or sets the staff row.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first name (the row's copy, else the picked person's).</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the job role.</summary>
        public int JobRoleId { get; set; }

        /// <summary>Gets or sets the job role name.</summary>
        public string JobRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the source (StaffSource: 1 entered, 2 congregation, 3 member, 4 pastor, 5 religious).</summary>
        public int Source { get; set; }

        /// <summary>Gets or sets the first day in the role.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day in the role, or null for a current row.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the row is marked Admin.</summary>
        public bool IsPortalAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the person's login is active here.</summary>
        public bool CanSignIn { get; set; }

        /// <summary>Gets or sets a value indicating whether the row is kept by a congregation assignment (read only except Can Sign In and Admin, IN25).</summary>
        public bool IsReadOnly { get; set; }
    }

    /// <summary>
    /// One row of the Staff list (ActionId 5).
    /// </summary>
    public class StaffListResult: StaffBaseResult
    {
        /// <summary>Gets or sets the name as "Last, First".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the role category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the source as the list shows it ("Entered By The Institution", "Assigned By Congregation", "Parish Member", "Pastor", "Religious").</summary>
        public string SourceName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person has an e-mail (Can Sign In needs one).</summary>
        public bool HasEmail { get; set; }
    }

    /// <summary>
    /// One staff row for the edit form and the details page (ActionId 4, result 1).
    /// </summary>
    public class StaffResult: StaffBaseResult
    {
        /// <summary>Gets or sets the kind of person: 1 entered, 3 member, 4 pastor, 5 religious.</summary>
        public int PersonSource { get; set; }

        /// <summary>Gets or sets the picked person, or null for an entered person.</summary>
        public int? PersonId { get; set; }

        /// <summary>Gets or sets the phone.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the first address line.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the notes.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One row of the role history of a person in the institution (ActionId 4, result 2; IN29 Role And Position History).
    /// </summary>
    public class StaffHistoryResult
    {
        /// <summary>Gets or sets the staff row.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the job role.</summary>
        public int JobRoleId { get; set; }

        /// <summary>Gets or sets the job role name.</summary>
        public string JobRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day in the role.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day in the role, or null.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// The answer of StaffController.GetStaff: the row and the person's role history here.
    /// </summary>
    public class StaffDetailResult
    {
        /// <summary>Gets or sets the staff row.</summary>
        public StaffResult Staff { get; set; } = new();

        /// <summary>Gets or sets the role history, newest first.</summary>
        public List<StaffHistoryResult> History { get; set; } = [];
    }

    /// <summary>
    /// One person of the picker of the staff form (ActionId 10).
    /// </summary>
    public class StaffPersonResult
    {
        /// <summary>Gets or sets the person (Parish.Member, dbo.UserDetails or dbo.ReligiousPerson id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name as "Last, First".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish of the person (the member's parish, or the parish a pastor or religious serves), when known.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the kind of person: Parish Member, Pastor or Religious (no contact data is answered).</summary>
        public string Kind { get; set; } = string.Empty;
    }
}
