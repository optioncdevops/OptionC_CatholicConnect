namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Staff
{
    /// <summary>
    /// The columns every staff answer shows: the identity, the roles and the dates.
    /// </summary>
    public class StaffBaseResult
    {
        /// <summary>Gets or sets the Seminary.Staff identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the e-mail of the account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person holds the Admin role.</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Formator role.</summary>
        public bool IsFormator { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Faculty role.</summary>
        public bool IsFaculty { get; set; }

        /// <summary>Gets or sets a value indicating whether the Admin holds the Administration group.</summary>
        public bool HasAdministration { get; set; }

        /// <summary>Gets or sets a value indicating whether the Admin holds the Formation Decisions group.</summary>
        public bool HasFormationDecisions { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is the Administrator (full permissions, cannot be ended).</summary>
        public bool IsAdministrator { get; set; }

        /// <summary>Gets or sets the first day of access.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day of access, or null.</summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// One row of the staff list.
    /// </summary>
    public class StaffListResult: StaffBaseResult
    {
        /// <summary>Gets or sets the full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the status: 1 Active, 2 Ended, 3 Future.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// One staff member with every field of the Edit Staff form.
    /// </summary>
    public class StaffResult: StaffBaseResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Confidential Documents right.</summary>
        public bool HasConfidentialDocuments { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff row is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One row of the User Rights matrix: the person and the ticked menus (comma separated, as SQL Server returns them).
    /// </summary>
    public class UserRightResult
    {
        /// <summary>Gets or sets the Seminary.Staff identifier.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person holds the Admin role.</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Formator role.</summary>
        public bool IsFormator { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Faculty role.</summary>
        public bool IsFaculty { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is the Administrator (every menu, not editable).</summary>
        public bool IsAdministrator { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Confidential Documents right.</summary>
        public bool HasConfidentialDocuments { get; set; }

        /// <summary>Gets or sets the ticked menus, comma separated ("1,3,5").</summary>
        public string FeatureIds { get; set; } = string.Empty;

        /// <summary>Gets or sets the ticked menus that are read only, comma separated.</summary>
        public string ReadOnlyFeatureIds { get; set; } = string.Empty;
    }
}
