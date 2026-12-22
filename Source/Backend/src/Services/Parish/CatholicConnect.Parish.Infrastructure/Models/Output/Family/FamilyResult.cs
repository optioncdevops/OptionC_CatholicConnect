namespace CatholicConnect.Parish.Infrastructure.Models.Output.Family
{
    /// <summary>
    /// One row of the families grid (Parish.usp_Family_Manage ActionId 5).
    /// </summary>
    public class FamilyBaseResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the home phone.</summary>
        public string HomePhone { get; set; } = string.Empty;

        /// <summary>Gets or sets the head's name (last name, first name), empty when none.</summary>
        public string HeadName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of live members (archived included).</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the registration date.</summary>
        public DateTime RegisteredOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the family is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the mission parish name, or null.</summary>
        public string? MissionParishName { get; set; }
    }

    /// <summary>
    /// One family for the edit form and the details (Parish.usp_Family_Manage ActionId 4, first result set): every column with the names of the head, the mission
    /// parish, the states and the countries.
    /// </summary>
    public class FamilyResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code (read only after the add).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the home phone.</summary>
        public string HomePhone { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the head of the family (Parish.Member.Id), or null.</summary>
        public int? HeadMemberId { get; set; }

        /// <summary>Gets or sets the head's name, empty when none.</summary>
        public string HeadName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mission parish, or null.</summary>
        public int? MissionParishId { get; set; }

        /// <summary>Gets or sets the mission parish name, or null.</summary>
        public string? MissionParishName { get; set; }

        /// <summary>Gets or sets the registration date.</summary>
        public DateTime RegisteredOn { get; set; }

        /// <summary>Gets or sets the first line of the physical address.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second line of the physical address.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city of the physical address.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state of the physical address.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the state name of the physical address.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code of the physical address.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country of the physical address.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country name of the physical address.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the mailing address is the physical address.</summary>
        public bool IsMailingSameAsPhysical { get; set; }

        /// <summary>Gets or sets the first line of the mailing address.</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets the second line of the mailing address.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the city of the mailing address.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the state of the mailing address.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the state name of the mailing address.</summary>
        public string? MailingStateName { get; set; }

        /// <summary>Gets or sets the zip code of the mailing address.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the country of the mailing address.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the country name of the mailing address.</summary>
        public string? MailingCountryName { get; set; }

        /// <summary>Gets or sets a value indicating whether the family is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the date the family became inactive, or null.</summary>
        public DateTime? InactiveOn { get; set; }
    }

    /// <summary>
    /// One member of a family as the family form lists it (Parish.usp_Family_Manage ActionId 4, second result set).
    /// </summary>
    public class FamilyMemberRowResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the full name (last name, first name middle name).</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the relationship type.</summary>
        public int RelationshipTypeId { get; set; }

        /// <summary>Gets or sets the relationship name.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is archived.</summary>
        public bool IsArchived { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may sign in.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is the head of the family.</summary>
        public bool IsHead { get; set; }
    }

    /// <summary>
    /// The answer of FamilyController.GetFamily: the family and its members in one call.
    /// </summary>
    public class FamilyDetailResult
    {
        /// <summary>Gets or sets the family.</summary>
        public FamilyResult Family { get; set; } = new();

        /// <summary>Gets or sets the members (the head first).</summary>
        public List<FamilyMemberRowResult> Members { get; set; } = [];
    }

    /// <summary>
    /// A blood group of the member forms (dbo.BloodGroup): the code shown in a select and the name.
    /// </summary>
    public class BloodGroupResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code (A+, O-).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The code setting and the defaults of the family form (Parish.usp_Family_Manage ActionId 6, fourth result set).
    /// </summary>
    public class FamilySettingResult
    {
        /// <summary>Gets or sets a value indicating whether the parish generates the family and member codes (the Id fields are then hidden on an add).</summary>
        public bool IsAutoCode { get; set; }

        /// <summary>Gets or sets the prefix of the generated family codes.</summary>
        public string? FamilyCodePrefix { get; set; }

        /// <summary>Gets or sets the prefix of the generated member codes.</summary>
        public string? MemberCodePrefix { get; set; }

        /// <summary>Gets or sets the country of the parish (the default of a new family).</summary>
        public int ParishCountryId { get; set; }

        /// <summary>Gets or sets the state of the parish (the default of a new family).</summary>
        public int? ParishStateId { get; set; }
    }

    /// <summary>
    /// The lists of the family form in one call (Parish.usp_Family_Manage ActionId 6): the mission parishes, the countries and states, the setting, the lookups of
    /// the Add Member dialog.
    /// </summary>
    public class FamilyOptionsResult
    {
        /// <summary>Gets or sets the mission parishes of the parish.</summary>
        public List<LookupResult> MissionParishes { get; set; } = [];

        /// <summary>Gets or sets the active countries with whether they have states.</summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states with their country.</summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the code setting and the defaults.</summary>
        public FamilySettingResult Setting { get; set; } = new();

        /// <summary>Gets or sets the name prefixes.</summary>
        public List<LookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the ethnicities.</summary>
        public List<LookupResult> Ethnicities { get; set; } = [];

        /// <summary>Gets or sets the blood groups.</summary>
        public List<BloodGroupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the relationship types.</summary>
        public List<LookupResult> RelationshipTypes { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the add, update, delete and bulk update actions of the family procedures.
    /// </summary>
    public class FamilySaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add or the number of families changed by a bulk update (positive), 1 after an update or delete, or a FamilySaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// An active household of the signed-in user's parish for the Add Family form (Parish.usp_Family_Manage ActionId 7, script 885), with its address,
    /// which fills the new family's address when the household is chosen (script 945).
    /// </summary>
    public class FamilyHouseholdResult
    {
        /// <summary>Gets or sets the household identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the household reference.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the household name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line of the household.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line of the household.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city of the household.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state identifier of the household, or null when it has none.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code of the household.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country identifier of the household.</summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Family_Manage (an add returns the new id when positive) and Parish.usp_Family_BulkUpdate.
    /// </summary>
    public enum FamilySaveStatus
    {
        /// <summary>The family code is used by another family of the parish.</summary>
        CodeExists = -99,

        /// <summary>A sign-in e-mail is used by another account, or twice in the request.</summary>
        LoginEmailExists = -98,

        /// <summary>The e-mail address is used by another family.</summary>
        EmailExists = -97,

        /// <summary>The chosen household is not an active household of the parish, or both Create As Household and a household were given (script 885).</summary>
        HouseholdInvalid = -14,

        /// <summary>A member code is used by another member of the parish, or twice in the request.</summary>
        MemberCodeExists = -13,

        /// <summary>The parish types its ids and a member has none.</summary>
        MemberCodeRequired = -12,

        /// <summary>A member has sign-in access without a sign-in e-mail or password.</summary>
        PasswordRequired = -11,

        /// <summary>A new family has no member.</summary>
        NoMember = -10,

        /// <summary>The country has states and none was chosen.</summary>
        StateRequired = -8,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -6,

        /// <summary>The mission parish is not one of the parish.</summary>
        MissionParishInvalid = -5,

        /// <summary>The family still has live members.</summary>
        HasMembers = -4,

        /// <summary>The parish types its ids and the family has none.</summary>
        CodeRequired = -3,

        /// <summary>The head is not a live member of the family.</summary>
        HeadInvalid = -2,

        /// <summary>The family does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
