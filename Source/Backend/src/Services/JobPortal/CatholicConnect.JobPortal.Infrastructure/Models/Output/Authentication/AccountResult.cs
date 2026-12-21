namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// A Job Portal account as JobPortal.usp_Account_Manage returns it (ActionIds 1 to 3, CFRSaaSApps): who, which role, which place. One account per CFR
    /// place of a person (a diocese, a parish or a school).
    /// </summary>
    public class AccountResult
    {
        /// <summary>Gets or sets the Job Portal account id (JobPortal.Account.Id); the UserId claim of the token.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the CFR user id (auth.User.CFRUserId).</summary>
        public Guid CfrUserId { get; set; }

        /// <summary>Gets or sets the e-mail of the CFR user.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name of the CFR user.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name of the CFR user.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the CFR product of the place row (OptionC Diocese, OptionC Parish or OptionC SMS).</summary>
        public Guid ProductId { get; set; }

        /// <summary>Gets or sets the CFR role of the person at the place (auth.UserProduct.RoleId), or null.</summary>
        public int? SourceRoleId { get; set; }

        /// <summary>Gets or sets the kind of place of the account: 1 diocese, 2 parish, 3 school.</summary>
        public int UnitKind { get; set; }

        /// <summary>Gets or sets the id of the place of the account (the CFR diocese, parish or organization id).</summary>
        public int UnitId { get; set; }

        /// <summary>Gets or sets the Job Portal role (a JobPortalRole value); a Poster only while the place holds a Job Portal licence.</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the diocese of the account, or null.</summary>
        public int? DioceseId { get; set; }

        /// <summary>Gets or sets the name of the diocese, or null.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the parish of the account, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the name of the parish, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the school of the account (the CFR organization of OptionC SMS), or null.</summary>
        public int? OrganizationId { get; set; }

        /// <summary>Gets or sets the name of the school, or null.</summary>
        public string? OrganizationName { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is 18 or over (from the CFR date of birth; a student without one counts as under 18).</summary>
        public bool IsAdult { get; set; }

        /// <summary>Gets or sets when the current session of the person started (UTC): the last CFR launch; a token never outlives it by more than its lifetime.</summary>
        public DateTime? SessionStartedAt { get; set; }
    }
}
