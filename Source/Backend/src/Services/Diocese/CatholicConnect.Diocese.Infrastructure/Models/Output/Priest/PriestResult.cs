namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Priest
{
    /// <summary>
    /// A pastor as the list shows it (Diocese.usp_Person_Manage ActionId 5). The detail type derives from it but stays a type of its own: Dapper caches the reader of a
    /// procedure per result type, so a list row and a detail row must be different classes.
    /// </summary>
    public class PriestSummaryResult
    {
        /// <summary>Gets or sets the identifier of the pastor (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the current parish as "Name, City", or null when the person has none.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the name of the role (Bishop, Pastor, Associate Pastor, Assistant Pastor).</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person is the parish priest of the parish he serves (the screens then show "Parish Priest" as the role).</summary>
        public bool IsParishPriest { get; set; }

        /// <summary>Gets or sets the name of the designation, or null.</summary>
        public string? DesignationName { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the login e-mail of the account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is the pastor, a clergy member of a parish or the vicar of a vicariate (a delete is then refused).</summary>
        public bool IsReferred { get; set; }

        /// <summary>Gets or sets the name of the pastor's men's congregation (a live membership not marked Left The Congregation; list only, version 2 of the procedure,
        /// script 158), or null for a diocesan priest (the list shows "Diocesan"). The detail (ActionId 4) does not read it.</summary>
        public string? CongregationName { get; set; }

        /// <summary>Gets or sets the abbreviation of the pastor's congregation, or null (list only).</summary>
        public string? CongregationAbbreviation { get; set; }
    }

    /// <summary>
    /// A pastor with every field of the form (Diocese.usp_Person_Manage ActionId 4, first result set). The password is never part of it; the file names are kept for the image
    /// answers and are not serialised, the form only learns whether a photo and a signature exist.
    /// </summary>
    public class PriestResult: PriestSummaryResult
    {
        /// <summary>Gets or sets the role id.</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked out.</summary>
        public bool IsLocked { get; set; }

        /// <summary>Gets or sets a value indicating whether the person may sign in to the Diocese portal.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets the parish the person is posted to, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the prefix, or null.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the birth date, or null.</summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>Gets or sets the blood group, or null.</summary>
        public int? BloodGroupId { get; set; }

        /// <summary>Gets or sets the designation id, or null.</summary>
        public int? DesignationId { get; set; }

        /// <summary>Gets or sets the consecrators, or null.</summary>
        public string? Consecrators { get; set; }

        /// <summary>Gets or sets the mission parish id, or null.</summary>
        public int? MissionParishId { get; set; }

        /// <summary>Gets or sets the mission parish as "Name, City", or null.</summary>
        public string? MissionParishName { get; set; }

        /// <summary>Gets or sets address line 1, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets address line 2, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state id, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country id, or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the physical address.</summary>
        public bool MailingSameAsAddress { get; set; }

        /// <summary>Gets or sets mailing address line 1, or null.</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets mailing address line 2, or null.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the mailing city, or null.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the mailing state id, or null.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the mailing zip code, or null.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the mailing country id, or null.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the stored photo file name; never serialised.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the stored signature file name; never serialised.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? SignatureFileName { get; set; }

        /// <summary>Gets a value indicating whether the person has a photo.</summary>
        public bool HasPhoto => PhotoFileName is not null;

        /// <summary>Gets a value indicating whether the person has a signature.</summary>
        public bool HasSignature => SignatureFileName is not null;
    }

    /// <summary>
    /// The sacraments of a pastor (Diocese.usp_Person_Manage ActionId 4, second result set): the columns of Diocese.PersonSacrament.
    /// </summary>
    public class PriestSacramentResult
    {
        /// <summary>Gets or sets the date of baptism.</summary>
        public DateTime? BaptismDate { get; set; }

        /// <summary>Gets or sets the god father.</summary>
        public string? BaptismGodFather { get; set; }

        /// <summary>Gets or sets the god mother.</summary>
        public string? BaptismGodMother { get; set; }

        /// <summary>Gets or sets the parish of the baptism.</summary>
        public string? BaptismParish { get; set; }

        /// <summary>Gets or sets the pastor of the baptism.</summary>
        public string? BaptismPastor { get; set; }

        /// <summary>Gets or sets the place of the baptism.</summary>
        public string? BaptismPlace { get; set; }

        /// <summary>Gets or sets the date of the eucharist.</summary>
        public DateTime? EucharistDate { get; set; }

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

        /// <summary>Gets or sets the date of the anointing of the sick.</summary>
        public DateTime? AnointingDate { get; set; }

        /// <summary>Gets or sets the place of the anointing.</summary>
        public string? AnointingPlace { get; set; }

        /// <summary>Gets or sets the parish of the anointing.</summary>
        public string? AnointingParish { get; set; }

        /// <summary>Gets or sets the pastor of the anointing.</summary>
        public string? AnointingPastor { get; set; }

        /// <summary>Gets or sets the place of burial.</summary>
        public string? BurialPlace { get; set; }

        /// <summary>Gets or sets the rites of the burial.</summary>
        public string? BurialRites { get; set; }
    }

    /// <summary>
    /// One education row of a pastor (Diocese.usp_Person_Manage ActionId 4, third result set).
    /// </summary>
    public class PriestEducationResult
    {
        /// <summary>Gets or sets the row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the education level id.</summary>
        public int EducationLevelId { get; set; }

        /// <summary>Gets or sets the name of the education level.</summary>
        public string EducationLevelName { get; set; } = string.Empty;

        /// <summary>Gets or sets the program id, or null.</summary>
        public int? EducationProgramId { get; set; }

        /// <summary>Gets or sets the name of the program, or null.</summary>
        public string? EducationProgramName { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the year of passing.</summary>
        public int YearOfPassing { get; set; }

        /// <summary>Gets or sets the other notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One formation row of a pastor (Diocese.usp_Person_Manage ActionId 4, fourth result set).
    /// </summary>
    public class PriestFormationResult
    {
        /// <summary>Gets or sets the row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the formation stage id.</summary>
        public int FormationStageId { get; set; }

        /// <summary>Gets or sets the name of the formation stage.</summary>
        public string FormationStageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day of the stage.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the stage.</summary>
        public DateTime DateTo { get; set; }

        /// <summary>Gets or sets the place, or null.</summary>
        public string? Place { get; set; }

        /// <summary>Gets or sets the head of the institution.</summary>
        public string Head { get; set; } = string.Empty;
    }

    /// <summary>
    /// One posting of a pastor (Diocese.usp_Person_Manage ActionId 4, fifth result set), newest first.
    /// </summary>
    public class PriestHistoryResult
    {
        /// <summary>Gets or sets the row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the parish id.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the parish as "Name, City".</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the role id held in the parish.</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the name of the role held in the parish (the Assignments column).</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the posting was as parish priest (dbo.PriestHistory.IsParishPriest; the tab then shows "Parish Priest").</summary>
        public bool IsParishPriest { get; set; }

        /// <summary>Gets or sets the day the posting started.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the day the posting ended, or null while it runs.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the cluster the posting serves (a Pastor Transfer to a cluster; script 853), or null.</summary>
        public int? ClusterId { get; set; }

        /// <summary>Gets or sets the name of that cluster, or null.</summary>
        public string? ClusterName { get; set; }

        /// <summary>Gets or sets the length of the posting as "2 Years 3 Months 1 Day", filled by the service (ConversionHelper.ToExperienceText).</summary>
        public string ExperienceText { get; set; } = string.Empty;
    }

    /// <summary>
    /// A pastor with the four lists of the tabs, as the edit form needs them.
    /// </summary>
    public class PriestDetailResult
    {
        /// <summary>Gets or sets the pastor.</summary>
        public PriestResult Priest { get; set; } = new();

        /// <summary>Gets or sets the sacraments, or null when none were saved.</summary>
        public PriestSacramentResult? Sacrament { get; set; }

        /// <summary>Gets or sets the education rows.</summary>
        public List<PriestEducationResult> Education { get; set; } = [];

        /// <summary>Gets or sets the formation rows.</summary>
        public List<PriestFormationResult> Formation { get; set; } = [];

        /// <summary>Gets or sets the postings, newest first.</summary>
        public List<PriestHistoryResult> History { get; set; } = [];
    }

    /// <summary>
    /// An education level of the form lists; HasPrograms says whether a program is asked for (the level is above 3).
    /// </summary>
    public class PriestEducationLevelResult: LookupResult
    {
        /// <summary>Gets or sets a value indicating whether a program is asked for with this level.</summary>
        public bool HasPrograms { get; set; }
    }

    /// <summary>
    /// An education program of the form lists, with the level it belongs to.
    /// </summary>
    public class PriestEducationProgramResult: LookupResult
    {
        /// <summary>Gets or sets the education level the program belongs to.</summary>
        public int EducationLevelId { get; set; }
    }

    /// <summary>
    /// A parish of the form lists: the name and the city.
    /// </summary>
    public class PriestParishOptionResult: LookupResult
    {
        /// <summary>Gets or sets the city of the parish.</summary>
        public string City { get; set; } = string.Empty;
    }

    /// <summary>
    /// A mission parish of the form lists, with the parish it belongs to.
    /// </summary>
    public class PriestMissionParishOptionResult: PriestParishOptionResult
    {
        /// <summary>Gets or sets the parish the mission parish belongs to.</summary>
        public int ParishId { get; set; }
    }

    /// <summary>
    /// The lists of the Add and Edit Pastor form (Diocese.usp_Person_Manage ActionId 6): every list is bounded and returned whole.
    /// </summary>
    public class PriestOptionsResult
    {
        /// <summary>Gets or sets the blood groups.</summary>
        public List<LookupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the prefixes offered to pastors.</summary>
        public List<LookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the designations offered to pastors.</summary>
        public List<LookupResult> Designations { get; set; } = [];

        /// <summary>Gets or sets the education levels.</summary>
        public List<PriestEducationLevelResult> EducationLevels { get; set; } = [];

        /// <summary>Gets or sets the education programs of every level.</summary>
        public List<PriestEducationProgramResult> EducationPrograms { get; set; } = [];

        /// <summary>Gets or sets the formation stages of priests.</summary>
        public List<LookupResult> FormationStages { get; set; } = [];

        /// <summary>Gets or sets the parishes of the diocese.</summary>
        public List<PriestParishOptionResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the mission parishes of the diocese's parishes.</summary>
        public List<PriestMissionParishOptionResult> MissionParishes { get; set; } = [];

        /// <summary>Gets or sets the countries.</summary>
        public List<LookupResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the states, each with its country.</summary>
        public List<StateLookupResult> States { get; set; } = [];

        /// <summary>Gets or sets the roles a pastor can be added with.</summary>
        public List<LookupResult> Roles { get; set; } = [];
    }

    /// <summary>
    /// The outcome of recording or clearing a photo or signature name (Diocese.usp_PersonFile_Manage ActionIds 1 to 4): the result code and the file the API removes.
    /// </summary>
    public class PriestFileOutcomeResult
    {
        /// <summary>Gets or sets the result: 1 done, 0 the pastor was not found.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name that was replaced or removed, or null when there was none.</summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// The stored file names of a pastor (Diocese.usp_PersonFile_Manage ActionId 5).
    /// </summary>
    public class PriestFileNamesResult
    {
        /// <summary>Gets or sets the stored photo file name, or null.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the stored signature file name, or null.</summary>
        public string? SignatureFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_Person_Manage (an add returns the new id when positive).
    /// </summary>
    public enum PriestSaveStatus
    {
        /// <summary>A person with the same login e-mail exists among the live accounts.</summary>
        LoginEmailExists = -99,

        /// <summary>A person with the same contact e-mail exists in the diocese.</summary>
        ContactEmailExists = -97,

        /// <summary>A live Bishop already exists in the diocese.</summary>
        BishopExists = -95,

        /// <summary>Sign-in access needs a password.</summary>
        PasswordNeeded = -11,

        /// <summary>Neither a login e-mail nor a contact e-mail was given.</summary>
        EmailMissing = -10,

        /// <summary>A formation row is not valid.</summary>
        FormationInvalid = -9,

        /// <summary>An education row is not valid.</summary>
        EducationInvalid = -8,

        /// <summary>The state is not a state of the country.</summary>
        StateCountryMismatch = -7,

        /// <summary>The parish or the mission parish is not valid.</summary>
        ParishInvalid = -5,

        /// <summary>The person is referred (a parish pastor, parish clergy or a vicar) and cannot be deleted.</summary>
        Referred = -4,

        /// <summary>The role is not a pastor role.</summary>
        RoleInvalid = -2,

        /// <summary>The person does not exist in the diocese.</summary>
        NotFound = 0,

        /// <summary>The person was updated or deleted.</summary>
        Done = 1
    }
}
