namespace CatholicConnect.Parish.Infrastructure.Models.Output.Member
{
    /// <summary>
    /// One row of the members grid (Parish.usp_Member_Manage ActionId 5).
    /// </summary>
    public class MemberBaseResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the full name (last name, first name middle name).</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the registration date (the creation of the row, UTC).</summary>
        public DateTime RegisteredOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may sign in.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is the head of the family (cannot be deleted or archived).</summary>
        public bool IsHead { get; set; }
    }

    /// <summary>
    /// One row of the archived members grid (Parish.usp_Member_Manage ActionId 9).
    /// </summary>
    public class ArchivedMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the role name (Member).</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets when the member was archived (UTC).</summary>
        public DateTime? ArchivedAt { get; set; }
    }

    /// <summary>
    /// The free-text sacrament summary of a member (Parish.usp_Member_Manage ActionId 4, second result set).
    /// </summary>
    public class MemberSacramentResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int MemberId { get; set; }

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

        /// <summary>Gets or sets the sponsor of the confirmation.</summary>
        public string? ConfirmationSponsor { get; set; }

        /// <summary>Gets or sets the date of marriage.</summary>
        public DateTime? MatrimonyDate { get; set; }

        /// <summary>Gets or sets the husband's name.</summary>
        public string? MatrimonyHusband { get; set; }

        /// <summary>Gets or sets the wife's name.</summary>
        public string? MatrimonyWife { get; set; }

        /// <summary>Gets or sets the parish of the marriage.</summary>
        public string? MatrimonyParish { get; set; }

        /// <summary>Gets or sets the pastor of the marriage.</summary>
        public string? MatrimonyPastor { get; set; }

        /// <summary>Gets or sets the place of the marriage.</summary>
        public string? MatrimonyPlace { get; set; }

        /// <summary>Gets or sets the first witness.</summary>
        public string? MatrimonyWitness1 { get; set; }

        /// <summary>Gets or sets the second witness.</summary>
        public string? MatrimonyWitness2 { get; set; }

        /// <summary>Gets or sets the date of the anointing of the sick or last rites.</summary>
        public DateTime? AnointingDate { get; set; }

        /// <summary>Gets or sets the place of the anointing.</summary>
        public string? AnointingPlace { get; set; }

        /// <summary>Gets or sets the parish of the anointing.</summary>
        public string? AnointingParish { get; set; }

        /// <summary>Gets or sets the pastor of the anointing.</summary>
        public string? AnointingPastor { get; set; }

        /// <summary>Gets or sets the place of burial.</summary>
        public string? BurialPlace { get; set; }

        /// <summary>Gets or sets the rites the member was buried with.</summary>
        public string? BurialRites { get; set; }
    }

    /// <summary>
    /// One member for the edit form (Parish.usp_Member_Manage ActionId 4, first result set): every column with the names of the family and the lookups, the sign-in
    /// e-mail (never the password) and whether a photo is stored. The stored photo file name never leaves the server.
    /// </summary>
    public class MemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code (read only after the add).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is the head of the family.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets the name prefix, or null.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the prefix name, or null.</summary>
        public string? PrefixName { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the gender: 0 male, 1 female.</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets whether the member is Hispanic, or null.</summary>
        public bool? IsHispanic { get; set; }

        /// <summary>Gets or sets the ethnicity.</summary>
        public int EthnicityId { get; set; }

        /// <summary>Gets or sets the ethnicity name.</summary>
        public string EthnicityName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship type.</summary>
        public int RelationshipTypeId { get; set; }

        /// <summary>Gets or sets the relationship name.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the blood group, or null when none is recorded (optional since script 894).</summary>
        public int? BloodGroupId { get; set; }

        /// <summary>Gets or sets the blood group name, or null when none is recorded.</summary>
        public string? BloodGroupName { get; set; }

        /// <summary>Gets or sets the marital status, or null.</summary>
        public byte? MaritalStatus { get; set; }

        /// <summary>Gets or sets the study level, or null.</summary>
        public int? StudyLevelId { get; set; }

        /// <summary>Gets or sets the study level name, or null.</summary>
        public string? StudyLevelName { get; set; }

        /// <summary>Gets or sets the program, or null.</summary>
        public int? ProgramId { get; set; }

        /// <summary>Gets or sets the program name, or null.</summary>
        public string? ProgramName { get; set; }

        /// <summary>Gets or sets the occupation, or null.</summary>
        public int? OccupationId { get; set; }

        /// <summary>Gets or sets the occupation name, or null.</summary>
        public string? OccupationName { get; set; }

        /// <summary>Gets or sets the annual income, or null.</summary>
        public decimal? AnnualIncome { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may sign in.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets the sign-in e-mail, or null without an account.</summary>
        public string? LoginEmail { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is archived.</summary>
        public bool IsArchived { get; set; }

        /// <summary>Gets or sets a value indicating whether a photo is stored (the page fetches it through GetMemberPhoto).</summary>
        public bool HasPhoto { get; set; }

        /// <summary>Gets or sets the registration date (UTC).</summary>
        public DateTime RegisteredOn { get; set; }
    }

    /// <summary>
    /// The answer of MemberController.GetMember: the member and its sacrament summary in one call.
    /// </summary>
    public class MemberDetailResult
    {
        /// <summary>Gets or sets the member.</summary>
        public MemberResult Member { get; set; } = new();

        /// <summary>Gets or sets the sacrament summary (empty values when none was typed).</summary>
        public MemberSacramentResult Sacrament { get; set; } = new();
    }

    /// <summary>
    /// A family of the Family select of the member form (Parish.usp_Member_Manage ActionId 6, first result set).
    /// </summary>
    public class FamilyOptionResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the family is active (a member cannot be added to an inactive family).</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// A program of the Program select with its study level (Parish.usp_Member_Manage ActionId 6).
    /// </summary>
    public class ProgramOptionResult
    {
        /// <summary>Gets or sets the program identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the study level of the program, or null.</summary>
        public int? StudyLevelId { get; set; }
    }

    /// <summary>
    /// The code setting of the member form (Parish.usp_Member_Manage ActionId 6, last result set).
    /// </summary>
    public class MemberSettingResult
    {
        /// <summary>Gets or sets a value indicating whether the parish generates the member codes (the Id field is then hidden on an add).</summary>
        public bool IsAutoCode { get; set; }

        /// <summary>Gets or sets the prefix of the generated member codes.</summary>
        public string? MemberCodePrefix { get; set; }
    }

    /// <summary>
    /// The lists of the member form in one call (Parish.usp_Member_Manage ActionId 6).
    /// </summary>
    public class MemberOptionsResult
    {
        /// <summary>Gets or sets the families of the parish.</summary>
        public List<FamilyOptionResult> Families { get; set; } = [];

        /// <summary>Gets or sets the name prefixes.</summary>
        public List<LookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the ethnicities.</summary>
        public List<LookupResult> Ethnicities { get; set; } = [];

        /// <summary>Gets or sets the blood groups.</summary>
        public List<BloodGroupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the relationship types.</summary>
        public List<LookupResult> RelationshipTypes { get; set; } = [];

        /// <summary>Gets or sets the study levels of the parish.</summary>
        public List<LookupResult> StudyLevels { get; set; } = [];

        /// <summary>Gets or sets the programs of the parish with their study level.</summary>
        public List<ProgramOptionResult> Programs { get; set; } = [];

        /// <summary>Gets or sets the occupations of the parish.</summary>
        public List<LookupResult> Occupations { get; set; } = [];

        /// <summary>Gets or sets the code setting.</summary>
        public MemberSettingResult Setting { get; set; } = new();
    }

    /// <summary>
    /// The outcome row of the add, update, delete, archive and restore actions of Parish.usp_Member_Manage: the result and the photo file the service removes.
    /// </summary>
    public class MemberSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update, delete, archive or restore, or a MemberSaveStatus.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name of the photo that was replaced or removed, or null.</summary>
        public string? PreviousPhotoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Member_Manage (an add returns the new id when positive).
    /// </summary>
    public enum MemberSaveStatus
    {
        /// <summary>The member code is used by another member of the parish.</summary>
        CodeExists = -99,

        /// <summary>The sign-in e-mail is used by another account.</summary>
        LoginEmailExists = -98,

        /// <summary>The study level, program or occupation is not one of the parish.</summary>
        LookupInvalid = -15,

        /// <summary>Sign-in access was given without a sign-in e-mail or, for a member without an account, a password.</summary>
        PasswordRequired = -11,

        /// <summary>The family is inactive.</summary>
        FamilyInactive = -9,

        /// <summary>The member is the head of a live family (not deleted or archived).</summary>
        IsFamilyHead = -4,

        /// <summary>The parish types its ids and the member has none.</summary>
        CodeRequired = -3,

        /// <summary>The family is not one of the parish.</summary>
        FamilyInvalid = -1,

        /// <summary>The member does not exist in the parish (or is not archived, for a restore).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
