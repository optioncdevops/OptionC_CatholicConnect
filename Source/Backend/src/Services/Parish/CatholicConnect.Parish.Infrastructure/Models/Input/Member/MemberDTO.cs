namespace CatholicConnect.Parish.Infrastructure.Models.Input.Member
{
    /// <summary>
    /// The free-text sacrament summary of a member (the five blocks of the member form: baptism, holy eucharist, confirmation, matrimony, anointing of the sick).
    /// Every value is optional. The narrowest base of the member input DTOs.
    /// </summary>
    public class MemberSacramentDTO
    {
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
    /// The columns every member save sends (add and update), as the multipart form fields of the member form: the family, the profile, the contacts, the lookups, the
    /// status, the sign-in access with its e-mail and password, the photo, and the sacrament summary of the base. The parish, the code (after an add) and the audit
    /// columns are never part of the request.
    /// </summary>
    public class MemberBaseDTO: MemberSacramentDTO
    {
        /// <summary>
        /// Gets or sets the family of the member (Parish.Family.Id, required, of the parish).
        /// </summary>
        public int FamilyId { get; set; }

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
        /// Gets or sets the study level (Parish.StudyLevel.Id of the parish), or null.
        /// </summary>
        public int? StudyLevelId { get; set; }

        /// <summary>
        /// Gets or sets the program (Parish.Program.Id of the parish), or null.
        /// </summary>
        public int? ProgramId { get; set; }

        /// <summary>
        /// Gets or sets the occupation (Parish.Occupation.Id of the parish), or null.
        /// </summary>
        public int? OccupationId { get; set; }

        /// <summary>
        /// Gets or sets the annual income, or null.
        /// </summary>
        public decimal? AnnualIncome { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the member is active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the member may sign in to the portal.
        /// </summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>
        /// Gets or sets the sign-in e-mail (required with sign-in access, unique among accounts).
        /// </summary>
        public string? LoginEmail { get; set; }

        /// <summary>
        /// Gets or sets the sign-in password (required with sign-in access on an add or when the member has no account yet; empty keeps the current one; never returned).
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// Gets or sets the password typed again (must equal the password when one is typed).
        /// </summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>
        /// Gets or sets the new photo (PNG or JPEG, at most 1 MB), or null to keep the current one.
        /// </summary>
        public IFormFile? Photo { get; set; }
    }

    /// <summary>
    /// Input DTO to add a member: the member columns and the code when the parish types its ids. Bound from the multipart form of MemberController.SaveMember.
    /// </summary>
    public class MemberDTO: MemberBaseDTO
    {
        /// <summary>
        /// Gets or sets the member code; required when the parish types its ids, ignored otherwise.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// Input DTO to update a member: the member columns plus the identifier and the photo removal switch (the code never changes). Bound from the multipart form of
    /// MemberController.UpdateMember.
    /// </summary>
    public class MemberUpdateDTO: MemberBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the member to update.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current photo is removed (ignored when a new photo is uploaded).
        /// </summary>
        public bool RemovePhoto { get; set; }
    }

    /// <summary>
    /// Query of the members and archived members lists: the shared paging, search (prefix of the last name, first name, code or family name) and sort (code, name,
    /// familyName, familyCode, registeredOn, status; archivedOn for the archived list). Bound from the query string of MemberController.GetMembers and GetArchivedMembers.
    /// </summary>
    public class MemberQueryDTO: PagedQueryDTO
    {
    }
}
