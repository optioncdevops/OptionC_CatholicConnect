namespace CatholicConnect.Parish.Infrastructure.Models.Output.Registration
{
    /// <summary>
    /// The parish card of the public registration page (Parish.usp_Registration_Manage ActionId 6, first result set): the name, the address and the pastor's
    /// name only (the legacy also gave the pastor's e-mail and mobile), whether the registration is open, and the defaults of the address.
    /// </summary>
    public class RegistrationParishResult
    {
        /// <summary>Gets or sets the parish name.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state name, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country name.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the pastor's name, or null.</summary>
        public string? PastorName { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish accepts registrations (its registration switch).</summary>
        public bool IsOpen { get; set; }

        /// <summary>Gets or sets the country of the parish (the default of the form).</summary>
        public int ParishCountryId { get; set; }

        /// <summary>Gets or sets the state of the parish (the default of the form), or null.</summary>
        public int? ParishStateId { get; set; }
    }

    /// <summary>
    /// The public registration page in one call (Parish.usp_Registration_Manage ActionId 6): the parish card and the lists of the forms (the study levels, programs
    /// and occupations are the parish's own, for the member form).
    /// </summary>
    public class RegistrationFormResult
    {
        /// <summary>Gets or sets the parish card.</summary>
        public RegistrationParishResult Parish { get; set; } = new();

        /// <summary>Gets or sets the active countries with whether they have states.</summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states with their country.</summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the name prefixes.</summary>
        public List<LookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the ethnicities.</summary>
        public List<LookupResult> Ethnicities { get; set; } = [];

        /// <summary>Gets or sets the blood groups.</summary>
        public List<BloodGroupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the relationship types.</summary>
        public List<LookupResult> RelationshipTypes { get; set; } = [];

        /// <summary>Gets or sets the study levels of the parish (the member form).</summary>
        public List<LookupResult> StudyLevels { get; set; } = [];

        /// <summary>Gets or sets the programs of the parish with their study level (the member form).</summary>
        public List<ProgramOptionResult> Programs { get; set; } = [];

        /// <summary>Gets or sets the occupations of the parish (the member form).</summary>
        public List<LookupResult> Occupations { get; set; } = [];
    }

    /// <summary>
    /// The columns of an online registration that the list and the detail share: the kind, the status, the name (the family name, or "Last, First" of a member),
    /// the e-mail and phone, the dates, the decider, the reason and the family it created or joined.
    /// </summary>
    public class RegistrationBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind (1 family, 2 member).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the status (1 submitted, 2 approved, 3 rejected).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the family name, or the member's "Last, First".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail of the family or the member, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the home phone of the family or the member's mobile, or null.</summary>
        public string? HomePhone { get; set; }

        /// <summary>Gets or sets when the registration was sent (UTC).</summary>
        public DateTime SubmittedAt { get; set; }

        /// <summary>Gets or sets when it was decided (UTC), or null.</summary>
        public DateTime? DecidedAt { get; set; }

        /// <summary>Gets or sets the name of the decider, or null.</summary>
        public string? DecidedByName { get; set; }

        /// <summary>Gets or sets the reason of a rejection, or null.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets the family created or joined by the approval, or null.</summary>
        public int? FamilyId { get; set; }

        /// <summary>Gets or sets the code of that family, or null.</summary>
        public string? FamilyCode { get; set; }

        /// <summary>
        /// Gets or sets where the registration came from (script 884): true when it was sent from inside the application (a Head of Family's request for a new
        /// family member, whose family is fixed), false when it came from the public registration link.
        /// </summary>
        public bool IsFromApplication { get; set; }
    }

    /// <summary>
    /// One row of the registrations grid (Parish.usp_Registration_Manage ActionId 5): the shared columns, the number of people and the head's name.
    /// </summary>
    public class RegistrationListResult: RegistrationBaseResult
    {
        /// <summary>Gets or sets the number of people.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the head's "Last, First" (the member of a member registration).</summary>
        public string? HeadName { get; set; }
    }

    /// <summary>
    /// One registration for the View dialog (Parish.usp_Registration_Manage ActionId 4, first result set): the shared columns, the addresses with their names and
    /// the name of the family.
    /// </summary>
    public class RegistrationResult: RegistrationBaseResult
    {
        /// <summary>Gets or sets the name of the account that sent a request from the application, or null (the public link).</summary>
        public string? SubmittedByName { get; set; }

        /// <summary>Gets or sets the first line of the physical address, or null (a member registration sent before the member address existed).</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second line of the physical address, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city of the physical address, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state of the physical address, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the state name of the physical address, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code of the physical address, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country of the physical address, or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the country name of the physical address, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the physical address.</summary>
        public bool IsMailingSameAsPhysical { get; set; }

        /// <summary>Gets or sets the first line of the mailing address, or null.</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets the second line of the mailing address, or null.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the city of the mailing address, or null.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the state of the mailing address, or null.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the state name of the mailing address, or null.</summary>
        public string? MailingStateName { get; set; }

        /// <summary>Gets or sets the zip code of the mailing address, or null.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the country of the mailing address, or null.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the country name of the mailing address, or null.</summary>
        public string? MailingCountryName { get; set; }

        /// <summary>Gets or sets the name of the family created or joined, or null.</summary>
        public string? FamilyName { get; set; }
    }

    /// <summary>
    /// One person of a registration (Parish.usp_Registration_Manage ActionId 4, second result set), with the names of the lookups and the member created.
    /// </summary>
    public class RegistrationPersonResult
    {
        /// <summary>Gets or sets the row number in the submission.</summary>
        public int RowNo { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is the head of the family.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets the name prefix, or null.</summary>
        public string? PrefixName { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the gender (0 male, 1 female).</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets whether the person is Hispanic, or null.</summary>
        public bool? IsHispanic { get; set; }

        /// <summary>Gets or sets the ethnicity name.</summary>
        public string? EthnicityName { get; set; }

        /// <summary>Gets or sets the relationship name.</summary>
        public string? RelationshipName { get; set; }

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the blood group code.</summary>
        public string? BloodGroupCode { get; set; }

        /// <summary>Gets or sets the marital status (1 Single, 2 Married), or null.</summary>
        public byte? MaritalStatus { get; set; }

        /// <summary>Gets or sets the study level name, or null (a family registration, or none given).</summary>
        public string? StudyLevelName { get; set; }

        /// <summary>Gets or sets the program name, or null.</summary>
        public string? ProgramName { get; set; }

        /// <summary>Gets or sets the occupation name, or null.</summary>
        public string? OccupationName { get; set; }

        /// <summary>Gets or sets the annual income, or null.</summary>
        public decimal? AnnualIncome { get; set; }

        /// <summary>Gets or sets the member created by the approval, or null.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the code of that member, or null.</summary>
        public string? MemberCode { get; set; }
    }

    /// <summary>
    /// The answer of RegistrationController.GetRegistration: the registration and its people in one call.
    /// </summary>
    public class RegistrationDetailResult
    {
        /// <summary>Gets or sets the registration.</summary>
        public RegistrationResult Registration { get; set; } = new();

        /// <summary>Gets or sets the people (the head first).</summary>
        public List<RegistrationPersonResult> Members { get; set; } = [];
    }

    /// <summary>
    /// The registration key of the parish and its switch (Parish.usp_Registration_Manage ActionId 7): the app builds the public link from the key.
    /// </summary>
    public class RegistrationLinkResult
    {
        /// <summary>Gets or sets the registration key of the parish.</summary>
        public Guid RegistrationKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish accepts registrations.</summary>
        public bool IsOpen { get; set; }
    }

    /// <summary>
    /// One family of the picker of a member registration (Parish.usp_Registration_Manage ActionId 8).
    /// </summary>
    public class RegistrationFamilyResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the family is active (an inactive family cannot take a member).</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One request of the Head of Family for a new family member, as the member portal shows it (Parish.usp_Registration_Manage ActionId 10, script 884): the
    /// person, the status, the dates, the reason of a rejection and the member id given by the approval.
    /// </summary>
    public class FamilyMemberRequestResult
    {
        /// <summary>Gets or sets the registration identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the status (1 waiting, 2 approved, 3 rejected).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the gender: 0 male, 1 female.</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets the name of the relationship to the head, or null.</summary>
        public string? RelationshipName { get; set; }

        /// <summary>Gets or sets when the request was sent (UTC).</summary>
        public DateTime SubmittedAt { get; set; }

        /// <summary>Gets or sets when it was decided (UTC), or null.</summary>
        public DateTime? DecidedAt { get; set; }

        /// <summary>Gets or sets the reason of a rejection, or null.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets the code of the member made by the approval, or null.</summary>
        public string? MemberCode { get; set; }
    }

    /// <summary>
    /// The requests of the caller's family (Parish.usp_Registration_Manage ActionId 10): whether the caller is the Head of Family and, for the head only, the
    /// family's requests made in the application, newest first.
    /// </summary>
    public class FamilyMemberRequestListResult
    {
        /// <summary>Gets or sets a value indicating whether the caller is the Head of Family.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets the requests (empty when the caller is not the head).</summary>
        public List<FamilyMemberRequestResult> Requests { get; set; } = [];
    }

    /// <summary>
    /// The lists of the Add Family Member dialog of the member portal (Parish.usp_Registration_Manage ActionId 11, script 884).
    /// </summary>
    public class FamilyMemberRequestOptionsResult
    {
        /// <summary>Gets or sets the active name prefixes.</summary>
        public List<LookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the active ethnicities.</summary>
        public List<LookupResult> Ethnicities { get; set; } = [];

        /// <summary>Gets or sets the active blood groups.</summary>
        public List<BloodGroupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the active relationship types.</summary>
        public List<LookupResult> RelationshipTypes { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the submit, approve and reject actions.
    /// </summary>
    public class RegistrationSaveResult
    {
        /// <summary>Gets or sets the result: the new registration id after a submission, the family id (joined or made) after an approval, 1 after a rejection, or a RegistrationSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Registration_Manage.
    /// </summary>
    public enum RegistrationSaveStatus
    {
        /// <summary>A generated family code is already used.</summary>
        FamilyCodeExists = -99,

        /// <summary>The registration was already approved or rejected.</summary>
        AlreadyDecided = -98,

        /// <summary>
        /// A Head of Family's request (ActionId 9, script 884): the person is a live member of the family already, or the family has a waiting request for the
        /// same person (same names and date of birth).
        /// </summary>
        PersonExists = -96,

        /// <summary>A live family or a waiting registration has the e-mail.</summary>
        EmailExists = -97,

        /// <summary>
        /// A member registration without an address (sent before the member address existed) is approved without a family, so a one-person family cannot be made:
        /// choose a family.
        /// </summary>
        AddressMissing = -16,

        /// <summary>
        /// A lookup value (prefix, ethnicity, relationship, blood group, country, or the parish's study level, program of that study level and occupation) is not
        /// valid, or the annual income is negative.
        /// </summary>
        LookupInvalid = -15,

        /// <summary>A generated member code is already used.</summary>
        MemberCodeExists = -13,

        /// <summary>No person (a family) or not exactly one (a member).</summary>
        MemberCountInvalid = -10,

        /// <summary>The family chosen for a member is inactive.</summary>
        FamilyInactive = -9,

        /// <summary>A state is required for the country.</summary>
        StateRequired = -8,

        /// <summary>A state does not belong to its country.</summary>
        StateNotInCountry = -6,

        /// <summary>A request for a new family member (ActionId 9, script 884) sent by a member who is not the Head of Family.</summary>
        NotFamilyHead = -3,

        /// <summary>The parish does not accept registrations (its switch is off).</summary>
        Closed = -2,

        /// <summary>The family chosen for a member is not of the parish.</summary>
        FamilyInvalid = -1,

        /// <summary>Not found (the key or the registration).</summary>
        NotFound = 0,

        /// <summary>Done (a rejection).</summary>
        Done = 1
    }
}
