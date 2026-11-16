namespace CatholicConnect.Parish.Infrastructure.Models.Output.MyMinistry
{
    /// <summary>
    /// The columns of one of the signed-in user's ministries the cards and the detail share.
    /// </summary>
    public class MyMinistryBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind (1 association, 2 council, 4 community).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether the ministry is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is an active office bearer of the ministry and may edit it from Groups (P64).</summary>
        public bool CanEdit { get; set; }
    }

    /// <summary>
    /// The edit right of Groups (Parish.usp_MyMinistry_Get ActionId 7): the ministry and its kind when the caller is an active office bearer of that live ministry
    /// of the parish; no row otherwise.
    /// </summary>
    public class MyMinistryEditRightResult
    {
        /// <summary>Gets or sets the ministry identifier.</summary>
        public int MinistryId { get; set; }

        /// <summary>Gets or sets the kind (1 association, 2 council, 4 community).</summary>
        public byte Kind { get; set; }
    }

    /// <summary>
    /// One card of the Groups page (Parish.usp_MyMinistry_Get ActionId 1): the shared columns, the caller's roles and the counts.
    /// </summary>
    public class MyMinistryCardResult: MyMinistryBaseResult
    {
        /// <summary>Gets or sets the caller's roles in the ministry, separated by ", ".</summary>
        public string? MyRoles { get; set; }

        /// <summary>Gets or sets the number of active member rows.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of live activities.</summary>
        public int ActivityCount { get; set; }

        /// <summary>Gets or sets the number of live meetings.</summary>
        public int MeetingCount { get; set; }
    }

    /// <summary>
    /// One member row of the ministry (Parish.usp_MyMinistry_Get ActionId 2, second result set).
    /// </summary>
    public class MyMinistryMemberResult
    {
        /// <summary>Gets or sets the member row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the person's name ("Last, First"), or null.</summary>
        public string? Name { get; set; }

        /// <summary>Gets or sets the role name.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of joining.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the date of exit, or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the status (1 Active, 2 Inactive, 3 Exit).</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// One of the signed-in user's ministries for the read-only detail (Parish.usp_MyMinistry_Get ActionId 2): the shared columns, the establishment date, the
    /// vision, the mission and the member rows.
    /// </summary>
    public class MyMinistryResult: MyMinistryBaseResult
    {
        /// <summary>Gets or sets the establishment date.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets the vision, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission, or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets the live member rows, the active first.</summary>
        public List<MyMinistryMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// One activity of the ministry (Parish.usp_MyMinistry_Get ActionId 3): the activity list columns, the sponsor and the expenses.
    /// </summary>
    public class MyMinistryActivityResult: ActivityListResult
    {
        /// <summary>Gets or sets the sponsor, or null.</summary>
        public string? SponsoredBy { get; set; }

        /// <summary>Gets or sets the expenses, or null.</summary>
        public decimal? Expenses { get; set; }
    }
}
