namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// A Job Portal account as JobPortal.usp_Account_Manage returns it (ActionIds 1 to 3): who, which role, which place.
    /// </summary>
    public class AccountResult
    {
        /// <summary>Gets or sets the Job Portal account id (JobPortal.Account.Id); the UserId claim of the token.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the e-mail CFR proved.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name of the source account.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name of the source account.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets where the account comes from (an AccountSource value).</summary>
        public int SourceKind { get; set; }

        /// <summary>Gets or sets the role of the source account (dbo.Role id, or the Donor role of an organization user), or null.</summary>
        public int? SourceRoleId { get; set; }

        /// <summary>Gets or sets the Job Portal role (a JobPortalRole value).</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the diocese of the account, or null.</summary>
        public int? DioceseId { get; set; }

        /// <summary>Gets or sets the name of the diocese, or null.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the vicariate (deanery) of the account's parish, or null.</summary>
        public int? VicariateId { get; set; }

        /// <summary>Gets or sets the name of the vicariate, or null.</summary>
        public string? VicariateName { get; set; }

        /// <summary>Gets or sets the parish of the account, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the name of the parish, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the organization of an organization user (optionccom_ed), or null.</summary>
        public int? OrganizationId { get; set; }

        /// <summary>Gets or sets the name of the organization, or null.</summary>
        public string? OrganizationName { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is 18 or over (unknown is false for a parishioner).</summary>
        public bool IsAdult { get; set; }

        /// <summary>Gets or sets when the current session of the e-mail started (UTC): the last CFR launch; a token never outlives it by more than its lifetime.</summary>
        public DateTime? SessionStartedAt { get; set; }
    }
}
