namespace CatholicConnect.Donor.Infrastructure.Models.Output.Donor
{
    /// <summary>
    /// The columns every donor output shows: the account, its name, gender, e-mail, phone and whether a photo is stored.
    /// </summary>
    public class DonorBaseResult
    {
        /// <summary>
        /// Gets or sets the account identifier (dbo.UserDetails.UserId).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender: 1 Male, 2 Female, 3 Others, or null when none is stored.
        /// </summary>
        public int? Gender { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address (the sign-in).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number (digits).
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether a photo is stored (GetPhoto answers it).
        /// </summary>
        public bool HasPhoto { get; set; }
    }

    /// <summary>
    /// One row of the donor list of an organisation (Donor.usp_Donor_Manage ActionId 5).
    /// </summary>
    public class DonorListResult: DonorBaseResult
    {
        /// <summary>
        /// Gets or sets the role in the organisation: 2 Admin, 3 Donor.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the role was changed by an Admin (an Admin promoted from donor can be demoted).
        /// </summary>
        public bool IsDmsRoleChanged { get; set; }

        /// <summary>
        /// Gets or sets the date the member joined the organisation (home: join date, else the creation date; other organisations: join date,
        /// else the invitation date).
        /// </summary>
        public DateTime? JoinedDate { get; set; }
    }

    /// <summary>
    /// The donor profile (Donor.fn_DonorProfile through Donor.usp_Donor_Manage ActionId 4 and Donor.usp_Profile_Manage ActionId 4): the 27 fields
    /// of the form, the state and country names of the detail view and the read-only "My History". Never carries a password or a file name.
    /// </summary>
    public class DonorProfileResult: DonorBaseResult
    {
        /// <summary>
        /// Gets or sets the home number (digits).
        /// </summary>
        public string HomeNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the work number (digits).
        /// </summary>
        public string WorkNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date of birth, or null.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the first line of the physical address.
        /// </summary>
        public string PhysicalAddress1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second line of the physical address.
        /// </summary>
        public string PhysicalAddress2 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the physical city.
        /// </summary>
        public string PhysicalCity { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the physical state (GetStates id), or null.
        /// </summary>
        public int? PhysicalState { get; set; }

        /// <summary>
        /// Gets or sets the name of the physical state, or empty.
        /// </summary>
        public string PhysicalStateName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the physical zip code.
        /// </summary>
        public string PhysicalZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the physical country (GetCountries id), or null.
        /// </summary>
        public int? PhysicalCountry { get; set; }

        /// <summary>
        /// Gets or sets the name of the physical country, or empty.
        /// </summary>
        public string PhysicalCountryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the mailing address is the physical address.
        /// </summary>
        public bool SameAsPhysicalAddress { get; set; }

        /// <summary>
        /// Gets or sets the first line of the mailing address.
        /// </summary>
        public string MailingAddress1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second line of the mailing address.
        /// </summary>
        public string MailingAddress2 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mailing city.
        /// </summary>
        public string MailingCity { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mailing state (GetStates id), or null.
        /// </summary>
        public int? MailingState { get; set; }

        /// <summary>
        /// Gets or sets the name of the mailing state, or empty.
        /// </summary>
        public string MailingStateName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mailing zip code.
        /// </summary>
        public string MailingZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mailing country (GetCountries id), or null.
        /// </summary>
        public int? MailingCountry { get; set; }

        /// <summary>
        /// Gets or sets the name of the mailing country, or empty.
        /// </summary>
        public string MailingCountryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the education level.
        /// </summary>
        public string EducationLevel { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the college attended.
        /// </summary>
        public string CollegeAttended { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the high school attended.
        /// </summary>
        public string HighSchoolAttended { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the occupation.
        /// </summary>
        public string Occupation { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the interests.
        /// </summary>
        public string Interests { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets who referred the account ("Last, First", "EVD Super Admin" or "-"), the legacy My History.
        /// </summary>
        public string ReferredBy { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the account was referred, or null.
        /// </summary>
        public DateTime? ReferredOn { get; set; }

        /// <summary>
        /// Gets or sets how the account was referred ("Facebook", "Twitter", "Email", "Group - {name}", "Organization - {name} ({id})" or "-").
        /// </summary>
        public string ReferredThrough { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the account first signed in, or null.
        /// </summary>
        public DateTime? JoinedOn { get; set; }
    }

    /// <summary>
    /// One row of the donor access rights (Donor.usp_Donor_Manage ActionId 7).
    /// </summary>
    public class DonorRightResult
    {
        /// <summary>
        /// Gets or sets the account identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the name as "Last, First".
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the donor may use the Donor app in the organisation.
        /// </summary>
        public bool IsDmsAccess { get; set; }
    }

    /// <summary>
    /// One row of the group list of an organisation (Donor.usp_Donor_Manage ActionId 9).
    /// </summary>
    public class GroupListResult
    {
        /// <summary>
        /// Gets or sets the group identifier (Donor.GroupsDetails.GroupId).
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the group name.
        /// </summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the group is a family group (otherwise a friends group).
        /// </summary>
        public bool IsFamilyGroup { get; set; }

        /// <summary>
        /// Gets or sets when the group was created.
        /// </summary>
        public DateTime? CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the purpose of the group.
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of joined members.
        /// </summary>
        public int ActiveMemberCount { get; set; }
    }

    /// <summary>
    /// One member of a group of the organisation (Donor.usp_Donor_Manage ActionId 10, result set 2).
    /// </summary>
    public class GroupMemberResult
    {
        /// <summary>
        /// Gets or sets the name as "Last, First"; empty for an invitation of an e-mail that has no account yet.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status: Invited, Joined, Rejected or Exited.
        /// </summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the member joined, or null.
        /// </summary>
        public DateTime? JoinedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the member administers the group.
        /// </summary>
        public bool IsGroupAdmin { get; set; }
    }

    /// <summary>
    /// The outcome of a donor write (Donor.usp_Donor_Manage ActionId 1, 2, 3, 6, 12 and Donor.usp_Profile_Manage ActionId 2).
    /// </summary>
    public class DonorSaveResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the account identifier (the new or joined account after a create; 0 when nothing was created).
        /// </summary>
        public int UserId { get; set; }
    }

    /// <summary>
    /// The outcome of a photo change (Donor.usp_Donor_Manage ActionId 11, Donor.usp_Profile_Manage ActionId 6): the file name it replaced,
    /// which the service deletes.
    /// </summary>
    public class DonorPhotoResult: DonorSaveResult
    {
        /// <summary>
        /// Gets or sets the file name of the photo that was replaced, or null.
        /// </summary>
        public string? PreviousFileName { get; set; }
    }
}
