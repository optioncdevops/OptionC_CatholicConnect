namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.ReligiousPerson
{
    /// <summary>
    /// The sacraments of a religious person (the blocks of the form: baptism, holy eucharist with the reconciliation date, confirmation, holy orders,
    /// anointing of the sick and burial). Every value is optional. The narrowest base of the religious person input DTOs.
    /// </summary>
    public class ReligiousPersonSacramentDTO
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

        /// <summary>Gets or sets the date of ordination (holy orders).</summary>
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

        /// <summary>Gets or sets the rites the person was buried with.</summary>
        public string? BurialRites { get; set; }
    }

    /// <summary>
    /// One row of the education grid: the level, the program (required above level 3), the institution, the year of passing and notes.
    /// </summary>
    public class ReligiousEducationDTO
    {
        /// <summary>Gets or sets the education level (dbo.EducationLevel.Id, required).</summary>
        public int EducationLevelId { get; set; }

        /// <summary>Gets or sets the program (dbo.EducationProgram.Id of the level), or null.</summary>
        public int? EducationProgramId { get; set; }

        /// <summary>Gets or sets the institution (required).</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the year of passing (required, not in the future).</summary>
        public int YearOfPassing { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One row of the formation grid: the stage, the institution, the head of the institution, the dates and the place.
    /// </summary>
    public class ReligiousFormationDTO
    {
        /// <summary>Gets or sets the formation stage (dbo.FormationStage.Id of the person's type, required).</summary>
        public int FormationStageId { get; set; }

        /// <summary>Gets or sets the institution (required).</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the head of the institution (required).</summary>
        public string HeadOfInstitution { get; set; } = string.Empty;

        /// <summary>Gets or sets the first date (required, not in the future).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last date (required, not before the first date and not in the future).</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the place, or null.</summary>
        public string? Place { get; set; }
    }

    /// <summary>
    /// The columns every religious person save sends (add and update), as the JSON body of the form: the parish (Diocese portal only; the Parish portal always
    /// saves its own parish), the profile, the contacts, the physical and mailing address, the notes, the sign-in data, the sacraments of the base and the two
    /// grids. The type comes from the controller (the page), the diocese and the audit columns from the token; the photo travels by its own endpoint.
    /// </summary>
    public class ReligiousPersonBaseDTO: ReligiousPersonSacramentDTO
    {
        /// <summary>Gets or sets the parish of the person (a main parish of the diocese; required for religious men and women; ignored by the Parish portal).</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the mission parish (of the person's parish), or null.</summary>
        public int? MissionParishId { get; set; }

        /// <summary>Gets or sets the name prefix (dbo.Prefix.Id offered for the type), or null.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the first name (required).</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name (required).</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth (required, not in the future).</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the blood group (dbo.BloodGroup.Id; required for religious men and women), or null.</summary>
        public int? BloodGroupId { get; set; }

        /// <summary>Gets or sets the designation (dbo.Designation.Id offered to religious people, required).</summary>
        public int DesignationId { get; set; }

        /// <summary>Gets or sets the consecrators, or null.</summary>
        public string? Consecrators { get; set; }

        /// <summary>Gets or sets the mobile number (required, at least 10 digits).</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the contact e-mail address (required, unique among the live religious people).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical address line 1 (required).</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical address line 2.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the physical city (required).</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical state (required when the country has states).</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the physical zip code (required).</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical country (required).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the physical fax number, or null.</summary>
        public string? Fax { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the physical address (the mailing columns are then ignored).</summary>
        public bool IsMailingSameAsPhysical { get; set; } = true;

        /// <summary>Gets or sets the mailing address line 1 (required when the mailing address differs).</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets the mailing address line 2.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the mailing city (required when the mailing address differs).</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the mailing state.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the mailing zip code (required when the mailing address differs).</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the mailing country (required when the mailing address differs).</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the mailing fax number, or null.</summary>
        public string? MailingFax { get; set; }

        /// <summary>Gets or sets the notes (the legacy Tags tab), plain text, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets a value indicating whether the person may sign in.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets the sign-in e-mail (required with sign-in access, unique among accounts).</summary>
        public string? LoginEmail { get; set; }

        /// <summary>Gets or sets the sign-in password (required with sign-in access when the person has no account yet; empty keeps the current one; never returned).</summary>
        public string? Password { get; set; }

        /// <summary>Gets or sets the password typed again (must equal the password when one is typed).</summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>Gets or sets a value indicating whether the sign-in account is active (the legacy "Disable Account", inverted).</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the sign-in account is locked out.</summary>
        public bool IsLocked { get; set; }

        /// <summary>Gets or sets the education grid (at most 30 rows).</summary>
        public List<ReligiousEducationDTO> Educations { get; set; } = [];

        /// <summary>Gets or sets the formation grid (at most 30 rows).</summary>
        public List<ReligiousFormationDTO> Formations { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add a religious person of the controller's type. Bound from the JSON body of SavePerson.
    /// </summary>
    public class ReligiousPersonDTO: ReligiousPersonBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a religious person: the same columns plus the identifier. Bound from the JSON body of UpdatePerson.
    /// </summary>
    public class ReligiousPersonUpdateDTO: ReligiousPersonBaseDTO
    {
        /// <summary>Gets or sets the identifier of the person to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the photo upload: the person and the image (PNG or JPEG, at most 1 MB). Bound from the multipart form of UploadPhoto.
    /// </summary>
    public class ReligiousPersonPhotoDTO
    {
        /// <summary>Gets or sets the identifier of the person.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the photo (required).</summary>
        public IFormFile? Photo { get; set; }
    }

    /// <summary>
    /// Query of the religious people list: the shared paging, search (prefix of the last name, first name or e-mail) and sort (name, designation,
    /// parishName, email). Bound from the query string of GetPeople.
    /// </summary>
    public class ReligiousPersonQueryDTO: PagedQueryDTO
    {
    }
}
