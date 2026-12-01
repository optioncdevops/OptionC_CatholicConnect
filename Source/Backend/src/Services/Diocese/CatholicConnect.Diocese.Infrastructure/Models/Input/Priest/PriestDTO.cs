namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Priest
{
    /// <summary>
    /// The five sacrament blocks of the Sacraments tab (baptism, holy eucharist, confirmation, holy orders, anointing of the sick). Every value is optional; the JSON of this
    /// object is what Diocese.usp_Person_Manage reads into Diocese.PersonSacrament, so the property names are the column names.
    /// </summary>
    public class PriestSacramentDTO
    {
        /// <summary>Gets or sets the date of baptism.</summary>
        public DateTime? BaptismDate { get; set; }

        /// <summary>Gets or sets the name of the god father.</summary>
        public string? BaptismGodFather { get; set; }

        /// <summary>Gets or sets the name of the god mother.</summary>
        public string? BaptismGodMother { get; set; }

        /// <summary>Gets or sets the parish of the baptism.</summary>
        public string? BaptismParish { get; set; }

        /// <summary>Gets or sets the pastor of the baptism.</summary>
        public string? BaptismPastor { get; set; }

        /// <summary>Gets or sets the place of the baptism.</summary>
        public string? BaptismPlace { get; set; }

        /// <summary>Gets or sets the date of the first holy eucharist.</summary>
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

        /// <summary>Gets or sets the name of the ordaining bishop.</summary>
        public string? OrdinationBishop { get; set; }

        /// <summary>Gets or sets the place of the ordination.</summary>
        public string? OrdinationPlace { get; set; }

        /// <summary>Gets or sets the date of the anointing of the sick (last rites).</summary>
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
    /// One row of the Education tab. The program is required for an education level above 3 and must be empty for a lower level (checked by the validator and the procedure).
    /// </summary>
    public class PriestEducationDTO
    {
        /// <summary>Gets or sets the education level (dbo.EducationLevel.Id).</summary>
        public int EducationLevelId { get; set; }

        /// <summary>Gets or sets the program (dbo.EducationProgram.Id) of a level above 3, or null.</summary>
        public int? EducationProgramId { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the year of passing.</summary>
        public int YearOfPassing { get; set; }

        /// <summary>Gets or sets the other notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One row of the Formation tab.
    /// </summary>
    public class PriestFormationDTO
    {
        /// <summary>Gets or sets the formation stage (dbo.FormationStage.Id).</summary>
        public int FormationStageId { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day of the stage.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the stage.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the place, or null.</summary>
        public string? Place { get; set; }

        /// <summary>Gets or sets the head of the institution.</summary>
        public string Head { get; set; } = string.Empty;
    }

    /// <summary>
    /// The columns every pastor save sends (add and update): the account names and sign-in data, the profile, the two addresses, the notes and the three tab lists. The diocese,
    /// the audit columns and the photo and signature file names are never part of the body (the images have their own calls).
    /// </summary>
    public class PriestBaseDTO
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the prefix (dbo.Prefix.Id), or null.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the birth date.</summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>Gets or sets the blood group (dbo.BloodGroup.Id).</summary>
        public int? BloodGroupId { get; set; }

        /// <summary>Gets or sets the designation (dbo.Designation.Id).</summary>
        public int? DesignationId { get; set; }

        /// <summary>Gets or sets the contact e-mail, unique among the live people of the diocese.</summary>
        public string ContactEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number in the format (999) 999-9999.</summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>Gets or sets the consecrators, or null.</summary>
        public string? Consecrators { get; set; }

        /// <summary>Gets or sets the mission parish (of the person's parish), or null.</summary>
        public int? MissionParishId { get; set; }

        /// <summary>Gets or sets address line 1.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets address line 2, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state (dbo.State.Id).</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country (dbo.Country.Id).</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the physical address.</summary>
        public bool MailingSameAsAddress { get; set; } = true;

        /// <summary>Gets or sets mailing address line 1 (required when the mailing address is not the physical one).</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets mailing address line 2.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the mailing city.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the mailing state.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the mailing zip code.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the mailing country.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the notes (the Tags tab), or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets a value indicating whether the person may sign in to the Diocese portal.</summary>
        public bool HasPortalAccess { get; set; }

        /// <summary>Gets or sets the login e-mail (the contact e-mail when empty); unique among the live accounts.</summary>
        public string? LoginEmail { get; set; }

        /// <summary>Gets or sets the password: required for a new account with sign-in access, optional on an update (empty keeps the current one). Stored encrypted, never returned.</summary>
        public string? Password { get; set; }

        /// <summary>Gets or sets the password typed a second time; it must equal Password.</summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked out.</summary>
        public bool IsLocked { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is active (false disables it).</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Gets or sets the sacraments, or null to leave them as they are on an update.</summary>
        public PriestSacramentDTO? Sacrament { get; set; }

        /// <summary>Gets or sets the education rows, or null to leave them as they are on an update (an empty list clears them).</summary>
        public List<PriestEducationDTO>? Education { get; set; }

        /// <summary>Gets or sets the formation rows, or null to leave them as they are on an update (an empty list clears them).</summary>
        public List<PriestFormationDTO>? Formation { get; set; }
    }

    /// <summary>
    /// Input DTO to add a pastor: the base columns plus the role (Bishop, Pastor, Associate Pastor or Assistant Pastor) and the parish the person is posted to. Bound from the
    /// request body of PriestController.SavePriest.
    /// </summary>
    public class PriestDTO: PriestBaseDTO
    {
        /// <summary>Gets or sets the role: 4 Bishop, 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor.</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the parish the person is posted to (ignored for a Bishop), or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a Pastor posted to a parish becomes its parish priest (true, the default: the current parish priest is detached) or one of its
        /// pastors (false: a dbo.ParishClergy role 6 row, the parish priest untouched). Ignored for the other roles and without a parish.
        /// </summary>
        public bool IsParishPriest { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to update a pastor: the base columns plus the identifier. The role, the parish and the posting are not changed by an update (Pastor Transfer does that). Bound from
    /// the request body of PriestController.UpdatePriest.
    /// </summary>
    public class PriestUpdateDTO: PriestBaseDTO
    {
        /// <summary>Gets or sets the identifier of the pastor (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the pastor list: paging, search (prefix of the first name, last name or e-mail) and sort (firstName, lastName, parishName, roleName, designationName, email, mobile).
    /// Bound from the query string of PriestController.GetPriests.
    /// </summary>
    public class PriestQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Base of the image uploads of a pastor: the pastor and, from DioceseImageDTO, one image file (PNG or JPEG). Bound from a multipart form; each upload has its own derived type.
    /// </summary>
    public class PriestImageDTO: DioceseImageDTO
    {
        /// <summary>Gets or sets the identifier of the pastor (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the photo upload (PNG or JPEG, at most 1 MB). Bound from the multipart form of PriestController.SavePriestPhoto.
    /// </summary>
    public class PriestPhotoDTO: PriestImageDTO
    {
    }

    /// <summary>
    /// Input DTO of the signature upload (PNG or JPEG, at most 1 MB). Bound from the multipart form of PriestController.SavePriestSignature.
    /// </summary>
    public class PriestSignatureDTO: PriestImageDTO
    {
    }
}
