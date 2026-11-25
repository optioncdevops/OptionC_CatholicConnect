namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.ReligiousPerson
{
    /// <summary>
    /// The columns every religious person answer carries: the identifier and the names. The narrowest base of the religious person results.
    /// </summary>
    public class ReligiousPersonNameResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the religious people grid (dbo.usp_ReligiousPerson_Manage ActionId 5).
    /// </summary>
    public class ReligiousPersonBaseResult: ReligiousPersonNameResult
    {
        /// <summary>Gets or sets the contact e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the designation name.</summary>
        public string DesignationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the mission parish name.</summary>
        public string? MissionParishName { get; set; }

        /// <summary>Gets or sets a value indicating whether the person may sign in.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets the name of the person's congregation (a live membership not marked Left The Congregation; version 2 of the procedure, script 157), or null
        /// for a diocesan person (the lists show "Diocesan").</summary>
        public string? CongregationName { get; set; }

        /// <summary>Gets or sets the abbreviation of the person's congregation, or null.</summary>
        public string? CongregationAbbreviation { get; set; }
    }

    /// <summary>
    /// One religious person for the edit form (dbo.usp_ReligiousPerson_Manage ActionId 4, first result set): every column with the names of the lookups;
    /// never the password or a file path.
    /// </summary>
    public class ReligiousPersonResult: ReligiousPersonNameResult
    {
        /// <summary>Gets or sets the type (8, 9 or 35).</summary>
        public int PersonType { get; set; }

        /// <summary>Gets or sets the parish.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the mission parish.</summary>
        public int? MissionParishId { get; set; }

        /// <summary>Gets or sets the mission parish name.</summary>
        public string? MissionParishName { get; set; }

        /// <summary>Gets or sets the name prefix.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the prefix name.</summary>
        public string? PrefixName { get; set; }

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the blood group.</summary>
        public int? BloodGroupId { get; set; }

        /// <summary>Gets or sets the blood group code.</summary>
        public string? BloodGroupName { get; set; }

        /// <summary>Gets or sets the designation.</summary>
        public int DesignationId { get; set; }

        /// <summary>Gets or sets the designation name.</summary>
        public string DesignationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the consecrators.</summary>
        public string? Consecrators { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the contact e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical address line 1.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical address line 2.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the physical city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical state.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the physical state name.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the physical zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical country.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the physical country name.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical fax number.</summary>
        public string? Fax { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the physical address.</summary>
        public bool IsMailingSameAsPhysical { get; set; }

        /// <summary>Gets or sets the mailing address line 1.</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets the mailing address line 2.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the mailing city.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the mailing state.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the mailing state name.</summary>
        public string? MailingStateName { get; set; }

        /// <summary>Gets or sets the mailing zip code.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the mailing country.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the mailing country name.</summary>
        public string? MailingCountryName { get; set; }

        /// <summary>Gets or sets the mailing fax number.</summary>
        public string? MailingFax { get; set; }

        /// <summary>Gets or sets the notes.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets a value indicating whether the person may sign in.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets the sign-in e-mail, or null without an account.</summary>
        public string? LoginEmail { get; set; }

        /// <summary>Gets or sets a value indicating whether the sign-in account is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the sign-in account is locked out.</summary>
        public bool IsLocked { get; set; }

        /// <summary>Gets or sets a value indicating whether a photo is stored (the image itself is served by GetPhoto).</summary>
        public bool HasPhoto { get; set; }

        /// <summary>Gets or sets when the person was added (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The sacraments of a religious person (dbo.usp_ReligiousPerson_Manage ActionId 4, second result set).
    /// </summary>
    public class ReligiousPersonSacramentResult
    {
        /// <summary>Gets or sets the person.</summary>
        public int PersonId { get; set; }

        /// <summary>Gets or sets the date of baptism.</summary>
        public DateTime? BaptismDate { get; set; }

        /// <summary>Gets or sets the godfather's name.</summary>
        public string? BaptismGodfather { get; set; }

        /// <summary>Gets or sets the godmother's name.</summary>
        public string? BaptismGodmother { get; set; }

        /// <summary>Gets or sets the parish of the baptism.</summary>
        public string? BaptismParish { get; set; }

        /// <summary>Gets or sets the pastor of the baptism.</summary>
        public string? BaptismPastor { get; set; }

        /// <summary>Gets or sets the place of the baptism.</summary>
        public string? BaptismPlace { get; set; }

        /// <summary>Gets or sets the date of the first eucharist.</summary>
        public DateTime? EucharistDate { get; set; }

        /// <summary>Gets or sets the date of reconciliation.</summary>
        public DateTime? ReconciliationDate { get; set; }

        /// <summary>Gets or sets the parish of the eucharist.</summary>
        public string? EucharistParish { get; set; }

        /// <summary>Gets or sets the pastor of the eucharist.</summary>
        public string? EucharistPastor { get; set; }

        /// <summary>Gets or sets the place of the eucharist.</summary>
        public string? EucharistPlace { get; set; }

        /// <summary>Gets or sets the date of confirmation.</summary>
        public DateTime? ConfirmationDate { get; set; }

        /// <summary>Gets or sets the parish of the confirmation.</summary>
        public string? ConfirmationParish { get; set; }

        /// <summary>Gets or sets the pastor of the confirmation.</summary>
        public string? ConfirmationPastor { get; set; }

        /// <summary>Gets or sets the place of the confirmation.</summary>
        public string? ConfirmationPlace { get; set; }

        /// <summary>Gets or sets the date of ordination.</summary>
        public DateTime? OrdinationDate { get; set; }

        /// <summary>Gets or sets the parish of the ordination.</summary>
        public string? OrdinationParish { get; set; }

        /// <summary>Gets or sets the ordaining bishop.</summary>
        public string? OrdinationBishop { get; set; }

        /// <summary>Gets or sets the place of the ordination.</summary>
        public string? OrdinationPlace { get; set; }

        /// <summary>Gets or sets the first witness of the ordination.</summary>
        public string? OrdinationWitness1 { get; set; }

        /// <summary>Gets or sets the second witness of the ordination.</summary>
        public string? OrdinationWitness2 { get; set; }

        /// <summary>Gets or sets the date of the anointing.</summary>
        public DateTime? AnointingDate { get; set; }

        /// <summary>Gets or sets the place of the anointing.</summary>
        public string? AnointingPlace { get; set; }

        /// <summary>Gets or sets the parish of the anointing.</summary>
        public string? AnointingParish { get; set; }

        /// <summary>Gets or sets the pastor of the anointing.</summary>
        public string? AnointingPastor { get; set; }

        /// <summary>Gets or sets the place of burial.</summary>
        public string? BurialPlace { get; set; }

        /// <summary>Gets or sets the burial rites.</summary>
        public string? BurialRites { get; set; }
    }

    /// <summary>
    /// One row of the education grid (dbo.usp_ReligiousPerson_Manage ActionId 4, third result set).
    /// </summary>
    public class ReligiousEducationResult
    {
        /// <summary>Gets or sets the row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the education level.</summary>
        public int EducationLevelId { get; set; }

        /// <summary>Gets or sets the education level name.</summary>
        public string EducationLevelName { get; set; } = string.Empty;

        /// <summary>Gets or sets the program.</summary>
        public int? EducationProgramId { get; set; }

        /// <summary>Gets or sets the program name.</summary>
        public string? EducationProgramName { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the year of passing.</summary>
        public int YearOfPassing { get; set; }

        /// <summary>Gets or sets the notes.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One row of the formation grid (dbo.usp_ReligiousPerson_Manage ActionId 4, fourth result set).
    /// </summary>
    public class ReligiousFormationResult
    {
        /// <summary>Gets or sets the row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the formation stage.</summary>
        public int FormationStageId { get; set; }

        /// <summary>Gets or sets the formation stage name.</summary>
        public string FormationStageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the head of the institution.</summary>
        public string HeadOfInstitution { get; set; } = string.Empty;

        /// <summary>Gets or sets the first date.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last date.</summary>
        public DateTime DateTo { get; set; }

        /// <summary>Gets or sets the place.</summary>
        public string? Place { get; set; }
    }

    /// <summary>
    /// The answer of GetPerson: the person, the sacraments and the two grids in one call.
    /// </summary>
    public class ReligiousPersonDetailResult
    {
        /// <summary>Gets or sets the person.</summary>
        public ReligiousPersonResult Person { get; set; } = new();

        /// <summary>Gets or sets the sacraments.</summary>
        public ReligiousPersonSacramentResult Sacrament { get; set; } = new();

        /// <summary>Gets or sets the education rows.</summary>
        public List<ReligiousEducationResult> Educations { get; set; } = [];

        /// <summary>Gets or sets the formation rows.</summary>
        public List<ReligiousFormationResult> Formations { get; set; } = [];
    }

    /// <summary>
    /// A row of a simple select of the form (prefix, designation, formation stage, education level, parish).
    /// </summary>
    public class ReligiousLookupResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A blood group of the form: the code shown in the select and the name.
    /// </summary>
    public class ReligiousBloodGroupResult: ReligiousLookupResult
    {
        /// <summary>Gets or sets the code (A+, O-, ...).</summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// A program of the Program select with its education level.
    /// </summary>
    public class ReligiousProgramResult: ReligiousLookupResult
    {
        /// <summary>Gets or sets the education level.</summary>
        public int EducationLevelId { get; set; }
    }

    /// <summary>
    /// A mission parish of the Mission Parish select with its parish.
    /// </summary>
    public class ReligiousMissionParishResult: ReligiousLookupResult
    {
        /// <summary>Gets or sets the parish the mission parish belongs to.</summary>
        public int MainParishId { get; set; }
    }

    /// <summary>
    /// A country of the address selects: HasStates decides whether the State select is shown and required.
    /// </summary>
    public class ReligiousCountryResult
    {
        /// <summary>Gets or sets the country.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the country has states.</summary>
        public bool HasStates { get; set; }
    }

    /// <summary>
    /// A state of the address selects with its country.
    /// </summary>
    public class ReligiousStateResult
    {
        /// <summary>Gets or sets the state.</summary>
        public int StateId { get; set; }

        /// <summary>Gets or sets the country of the state.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the state name.</summary>
        public string StateName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of GetPersonOptions: the lists of the form for the type in one call (the parishes are the own one for the Parish portal).
    /// </summary>
    public class ReligiousPersonOptionsResult
    {
        /// <summary>Gets or sets the prefixes offered for the type.</summary>
        public List<ReligiousLookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the blood groups.</summary>
        public List<ReligiousBloodGroupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the designations offered to religious people.</summary>
        public List<ReligiousLookupResult> Designations { get; set; } = [];

        /// <summary>Gets or sets the formation stages of the type.</summary>
        public List<ReligiousLookupResult> FormationStages { get; set; } = [];

        /// <summary>Gets or sets the education levels.</summary>
        public List<ReligiousLookupResult> EducationLevels { get; set; } = [];

        /// <summary>Gets or sets the programs with their level.</summary>
        public List<ReligiousProgramResult> Programs { get; set; } = [];

        /// <summary>Gets or sets the main parishes in the scope.</summary>
        public List<ReligiousLookupResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the mission parishes in the scope with their parish.</summary>
        public List<ReligiousMissionParishResult> MissionParishes { get; set; } = [];

        /// <summary>Gets or sets the countries.</summary>
        public List<ReligiousCountryResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the states.</summary>
        public List<ReligiousStateResult> States { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the add, update, delete and photo actions of dbo.usp_ReligiousPerson_Manage: the result and the photo file the service removes.
    /// </summary>
    public class ReligiousPersonSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update, delete or photo change, or a ReligiousPersonSaveStatus.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name of the photo that was replaced or removed, or null.</summary>
        public string? PreviousPhotoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of dbo.usp_ReligiousPerson_Manage (an add returns the new id when positive).
    /// </summary>
    public enum ReligiousPersonSaveStatus
    {
        /// <summary>The sign-in e-mail is used by another account.</summary>
        LoginEmailExists = -98,

        /// <summary>The contact e-mail is used by another live religious person.</summary>
        EmailExists = -97,

        /// <summary>A religious man or woman needs a blood group.</summary>
        BloodGroupRequired = -13,

        /// <summary>Sign-in access was given without a sign-in e-mail or, for a person without an account, a password.</summary>
        SignInDataRequired = -12,

        /// <summary>An education level, program or formation stage is not valid for the type.</summary>
        GridInvalid = -11,

        /// <summary>A country is unknown.</summary>
        CountryInvalid = -10,

        /// <summary>The mailing country has states and none was chosen.</summary>
        MailingStateRequired = -9,

        /// <summary>The physical country has states and none was chosen.</summary>
        PhysicalStateRequired = -8,

        /// <summary>The mailing state does not belong to the mailing country.</summary>
        MailingStateNotInCountry = -7,

        /// <summary>The physical state does not belong to the physical country.</summary>
        PhysicalStateNotInCountry = -6,

        /// <summary>The designation is not offered to religious people.</summary>
        DesignationInvalid = -5,

        /// <summary>The mission parish is not one of the person's parish.</summary>
        MissionParishInvalid = -4,

        /// <summary>A religious man or woman needs a parish.</summary>
        ParishRequired = -3,

        /// <summary>The parish is not a main parish of the diocese.</summary>
        ParishInvalid = -2,

        /// <summary>The type is not 8, 9 or 35.</summary>
        TypeInvalid = -1,

        /// <summary>The person does not exist in the scope (or has no photo to remove), or the diocese is gone.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
