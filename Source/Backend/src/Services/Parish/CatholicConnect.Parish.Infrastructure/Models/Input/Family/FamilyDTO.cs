namespace CatholicConnect.Parish.Infrastructure.Models.Input.Family
{
    /// <summary>
    /// The physical address of a form: the two lines, the city, the state, the zip code and the country. The family contact columns (FamilyContactDTO) and the
    /// public member registration (PublicMemberRegistrationDTO, which already inherits the person profile) implement it, so one validator holds the address rules.
    /// </summary>
    public interface IPhysicalAddressDTO
    {
        /// <summary>
        /// Gets or sets the first line of the physical address (required).
        /// </summary>
        string AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the physical address.
        /// </summary>
        string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the physical address (required).
        /// </summary>
        string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the physical address (dbo.State.Id); required when the country has states.
        /// </summary>
        int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the physical address (required; the United States format for that country).
        /// </summary>
        string ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country of the physical address (dbo.Country.Id, required).
        /// </summary>
        int CountryId { get; set; }
    }

    /// <summary>
    /// The reachable columns of a family: the home phone, the e-mail, the physical address (IPhysicalAddressDTO) and the mailing address or the "same" switch.
    /// The family contact (FamilyContactDTO) and the Head of Family's own update on the Family Profile (FamilyProfileUpdateDTO, script 885) share them.
    /// </summary>
    public class FamilyAddressDTO: IPhysicalAddressDTO
    {
        /// <summary>
        /// Gets or sets the home phone (required, at least 10 digits).
        /// </summary>
        public string HomePhone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address (required, unique among families).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first line of the physical address (required).
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second line of the physical address.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the physical address (required).
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state of the physical address (dbo.State.Id); required when the country has states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the physical address (required; the United States format for that country).
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country of the physical address (dbo.Country.Id, required).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the mailing address is the physical address (the mailing fields are then ignored).
        /// </summary>
        public bool IsMailingSameAsPhysical { get; set; } = true;

        /// <summary>
        /// Gets or sets the first line of the mailing address (required when it differs).
        /// </summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the mailing address.
        /// </summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the mailing address (required when it differs).
        /// </summary>
        public string? MailingCity { get; set; }

        /// <summary>
        /// Gets or sets the state of the mailing address (dbo.State.Id).
        /// </summary>
        public int? MailingStateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the mailing address (required when it differs).
        /// </summary>
        public string? MailingZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country of the mailing address (dbo.Country.Id, required when it differs).
        /// </summary>
        public int? MailingCountryId { get; set; }
    }

    /// <summary>
    /// The contact columns of a family: the name and the reachable columns of FamilyAddressDTO. The family form (FamilyBaseDTO) and the public family
    /// registration (PublicFamilyRegistrationDTO) share them.
    /// </summary>
    public class FamilyContactDTO: FamilyAddressDTO
    {
        /// <summary>
        /// Gets or sets the family name (required, at most 100 characters).
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The columns every family save sends (add and update): the contact columns, the mission parish and the status. The parish, the code (after an add), the head
    /// (on an add) and the audit columns are never part of the request.
    /// </summary>
    public class FamilyBaseDTO: FamilyContactDTO
    {
        /// <summary>
        /// Gets or sets the mission parish of the parish (dbo.Parish.Id), or null.
        /// </summary>
        public int? MissionParishId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the family is active (an inactive family deactivates its members and their sign-in).
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// The profile of one person of a new family (the Add Member dialog): the names, birth, gender, ethnicity, relationship, contacts, blood group, marital status
    /// and the head flag. The family form (FamilyMemberDTO) and the public registration share it.
    /// </summary>
    public class FamilyMemberProfileDTO
    {
        /// <summary>
        /// Gets or sets the name prefix (dbo.Prefix.Id), or null.
        /// </summary>
        public int? PrefixId { get; set; }

        /// <summary>
        /// Gets or sets the first name (required).
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the middle name.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the last name (required).
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date of birth (required, not in the future).
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the gender: 0 male, 1 female (required).
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Gets or sets whether the member is Hispanic, or null when not stated.
        /// </summary>
        public bool? IsHispanic { get; set; }

        /// <summary>
        /// Gets or sets the ethnicity (dbo.Ethnicity.Id, required).
        /// </summary>
        public int EthnicityId { get; set; }

        /// <summary>
        /// Gets or sets the relationship to the head of the family (Parish.RelationshipType.Id, required).
        /// </summary>
        public int RelationshipTypeId { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail address, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the mobile number (required, at least 10 digits).
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the blood group (dbo.BloodGroup.Id), or null: optional since script 894.
        /// </summary>
        public int? BloodGroupId { get; set; }

        /// <summary>
        /// Gets or sets the marital status: 1 Single, 2 Married, or null.
        /// </summary>
        public byte? MaritalStatus { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this member is the head of the family (at most one; the first member when none).
        /// </summary>
        public bool IsHead { get; set; }
    }

    /// <summary>
    /// One member of a new family (the Add Member dialog of the family form): the profile, the code when the parish types its ids, and the optional sign-in access
    /// with its e-mail and password. The photo, the sacraments and the notes are added on the member form afterwards.
    /// </summary>
    public class FamilyMemberDTO: FamilyMemberProfileDTO
    {
        /// <summary>
        /// Gets or sets the member code; required when the parish types its ids, ignored otherwise.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the member may sign in to the portal (a sign-in account is created with the e-mail and password).
        /// </summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>
        /// Gets or sets the sign-in e-mail (required with sign-in access, unique among accounts).
        /// </summary>
        public string? LoginEmail { get; set; }

        /// <summary>
        /// Gets or sets the sign-in password (required with sign-in access; encrypted in SQL Server, never returned).
        /// </summary>
        public string? Password { get; set; }
    }

    /// <summary>
    /// Input DTO to add a family with its first members: the family columns, the code when the parish types its ids, and at least one member. Bound from the JSON
    /// body of FamilyController.SaveFamily.
    /// </summary>
    public class FamilyDTO: FamilyBaseDTO
    {
        /// <summary>
        /// Gets or sets the family code; required when the parish types its ids, ignored otherwise.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the members of the new family (at least one; at most one head).
        /// </summary>
        public List<FamilyMemberDTO> Members { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the new family also becomes a household of its own (owner request 2026-12-10, script 885); true by default.
        /// When false, <see cref="HouseholdId"/> names the active household the family joins.
        /// </summary>
        public bool CreateAsHousehold { get; set; } = true;

        /// <summary>
        /// Gets or sets the active household of the parish the new family joins; required when <see cref="CreateAsHousehold"/> is false, empty otherwise.
        /// </summary>
        public int? HouseholdId { get; set; }
    }

    /// <summary>
    /// The query of the household list of the Add Family form (Family/GetFamilyHouseholds): the shared paging and search of PagedQueryDTO.
    /// </summary>
    public class FamilyHouseholdQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO to update a family: the family columns plus the identifier. The code never changes, the members are managed on the member form and the
    /// head is changed only through FamilyHeadController.ChangeFamilyHead, which applies the eligibility rule (owner decision F2, phase 16 step A). Bound from
    /// the JSON body of FamilyController.UpdateFamily.
    /// </summary>
    public class FamilyUpdateDTO: FamilyBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the family to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the families list: the shared paging, search (prefix of the code or name) and sort (code, name, headName, registeredOn, status). Bound from the
    /// query string of FamilyController.GetFamilies.
    /// </summary>
    public class FamilyQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO of the bulk edit: the families to change and the one or more fields to set (every other field is left as it is). Bound from the JSON body of
    /// FamilyController.BulkUpdateFamilies.
    /// </summary>
    public class FamilyBulkUpdateDTO
    {
        /// <summary>
        /// Gets or sets the families to change (Parish.Family.Id, at least one).
        /// </summary>
        public List<int> FamilyIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the new home phone, or null to keep.
        /// </summary>
        public string? HomePhone { get; set; }

        /// <summary>
        /// Gets or sets the new mission parish, or null to keep.
        /// </summary>
        public int? MissionParishId { get; set; }

        /// <summary>
        /// Gets or sets the new status, or null to keep.
        /// </summary>
        public bool? IsActive { get; set; }

        /// <summary>
        /// Gets or sets the new mailing city, or null to keep.
        /// </summary>
        public string? MailingCity { get; set; }

        /// <summary>
        /// Gets or sets the new mailing state (with the country), or null to keep.
        /// </summary>
        public int? MailingStateId { get; set; }

        /// <summary>
        /// Gets or sets the new mailing zip code, or null to keep.
        /// </summary>
        public string? MailingZipCode { get; set; }

        /// <summary>
        /// Gets or sets the new mailing country, or null to keep.
        /// </summary>
        public int? MailingCountryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the physical address becomes the mailing address (the mailing fields are then ignored).
        /// </summary>
        public bool CopyPhysicalToMailing { get; set; }
    }
}
