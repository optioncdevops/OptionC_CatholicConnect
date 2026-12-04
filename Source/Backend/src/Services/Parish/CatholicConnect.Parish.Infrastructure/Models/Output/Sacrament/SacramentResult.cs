namespace CatholicConnect.Parish.Infrastructure.Models.Output.Sacrament
{
    /// <summary>
    /// The columns every register row shows: the identifier, the code and the minister. The narrowest base of the register results (matrimony, with its two spouses,
    /// derives from it directly) and the entry type of a certificate.
    /// </summary>
    public class SacramentRowResult
    {
        /// <summary>Gets or sets the identifier of the entry.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the register code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the minister's name.</summary>
        public string MinisterName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The columns every register list row about one person shows: the row columns, the member and family and the names. The base of the register list results
    /// about one person.
    /// </summary>
    public class SacramentListResult: SacramentRowResult
    {
        /// <summary>Gets or sets the member of the parish, or null for a non-member.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the family name of the member, or null for a non-member.</summary>
        public string? FamilyName { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The columns every register entry about one person carries when read whole: the list columns, the member code, the place, the register book references,
    /// the notations and the remarks. The base of the register entry results.
    /// </summary>
    public class SacramentEntryResult: SacramentListResult
    {
        /// <summary>Gets or sets the member code, or null for a non-member.</summary>
        public string? MemberCode { get; set; }

        /// <summary>Gets or sets the place of the sacrament.</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>Gets or sets the register book number, or null.</summary>
        public string? BookNumber { get; set; }

        /// <summary>Gets or sets the page of the register book, or null.</summary>
        public string? BookPage { get; set; }

        /// <summary>Gets or sets the entry number on the page, or null.</summary>
        public string? EntryNumber { get; set; }

        /// <summary>Gets or sets the notations, or null.</summary>
        public string? Notations { get; set; }

        /// <summary>Gets or sets the remarks, or null.</summary>
        public string? Remarks { get; set; }
    }

    /// <summary>
    /// The columns of a register entry that also records the parents (baptism, eucharist, confirmation), read whole.
    /// </summary>
    public class SacramentParentsResult: SacramentEntryResult
    {
        /// <summary>Gets or sets the father's name, or null.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name, or null.</summary>
        public string? MotherName { get; set; }
    }

    /// <summary>
    /// The defaults of a register form: whether the codes are generated, the register prefix, the parish name (the default place) and the pastor name (the default
    /// minister).
    /// </summary>
    public class SacramentOptionsResult
    {
        /// <summary>Gets or sets a value indicating whether the server generates the codes (Parish.ParishSetting.IsAutomaticCode; true without a setting row).</summary>
        public bool IsAutomaticCode { get; set; }

        /// <summary>Gets or sets the prefix of the register's generated codes, or null.</summary>
        public string? CodePrefix { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the pastor's name, or null when the parish has no pastor.</summary>
        public string? PastorName { get; set; }
    }

    /// <summary>
    /// One member of the parish for the register forms (Parish.usp_SacramentMember_Get): the names, gender, date of birth and family, and the baptism data that the
    /// later registers prefill and check.
    /// </summary>
    public class SacramentMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the gender (0 male, 1 female).</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the live baptism entry of the member, or null.</summary>
        public int? BaptismId { get; set; }

        /// <summary>Gets or sets the baptism date (of the entry, else of the member's sacrament summary), or null.</summary>
        public DateTime? BaptismDate { get; set; }

        /// <summary>Gets or sets the Christian name of the baptism entry, or null.</summary>
        public string? BaptismName { get; set; }

        /// <summary>Gets or sets the father's name of the baptism entry, or null.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name of the baptism entry, or null.</summary>
        public string? MotherName { get; set; }

        /// <summary>Gets or sets the place of the baptism (of the entry, else of the summary), or null.</summary>
        public string? BaptismPlace { get; set; }
    }

    /// <summary>
    /// The parish header of a certificate: the parish name and address, the diocese, the pastor and the logo (decision P29: printed by the browser, nothing stored).
    /// </summary>
    public class CertificateParishResult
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

        /// <summary>Gets or sets the country name, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the diocese name.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the pastor's name, or null.</summary>
        public string? PastorName { get; set; }

        /// <summary>Gets or sets the stored file name of the parish logo, or null; read by the service only, never sent to the browser.</summary>
        [JsonIgnore]
        public string? LogoFileName { get; set; }

        /// <summary>Gets or sets the logo image (sent as base64), or null when the parish has no logo or the file is missing.</summary>
        public byte[]? Logo { get; set; }

        /// <summary>Gets or sets the media type of the logo (image/png or image/jpeg), or null.</summary>
        public string? LogoContentType { get; set; }

        /// <summary>Gets or sets the stored file name of the parish priest's signature (dbo.UserDetails.SignatureFileName, script 678), or null; read by the service
        /// only, never sent to the browser.</summary>
        [JsonIgnore]
        public string? PastorSignatureFileName { get; set; }

        /// <summary>Gets or sets the parish priest's signature image (sent as base64), printed on his signature line, or null when he has none or the file is missing.</summary>
        public byte[]? PastorSignature { get; set; }

        /// <summary>Gets or sets the media type of the signature (image/png or image/jpeg), or null.</summary>
        public string? PastorSignatureContentType { get; set; }
    }

    /// <summary>
    /// The data of a certificate: the register entry, the parish header and the issue date.
    /// </summary>
    /// <typeparam name="TEntry">The entry result of the register.</typeparam>
    public class SacramentCertificateResult<TEntry>
        where TEntry : SacramentRowResult
    {
        /// <summary>Gets or sets the register entry.</summary>
        public required TEntry Entry { get; set; }

        /// <summary>Gets or sets the parish header.</summary>
        public CertificateParishResult Parish { get; set; } = new();

        /// <summary>Gets or sets the issue date (the server's UTC date when the certificate is read).</summary>
        public DateTime IssuedOn { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of the register procedures.
    /// </summary>
    public class SacramentSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a SacramentSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the register procedures (an add returns the new id when positive).
    /// </summary>
    public enum SacramentSaveStatus
    {
        /// <summary>The code is used by a live entry of the parish (typed, or a generated number that a typed code already holds).</summary>
        CodeExists = -99,

        /// <summary>The member already has a live entry of the register.</summary>
        MemberTaken = -97,

        /// <summary>The member has no baptism (neither a live baptism entry nor a baptism date on the sacrament summary).</summary>
        BaptismRequired = -96,

        /// <summary>The baptism's member has a live later sacrament entry: the baptism cannot be deleted or moved to another person.</summary>
        BaptismInUse = -95,

        /// <summary>The same member was chosen as the groom and the bride (matrimony).</summary>
        SameMember = -4,

        /// <summary>The parish types its codes and none was given.</summary>
        CodeRequired = -3,

        /// <summary>The member is not a live member of the parish.</summary>
        MemberInvalid = -2,

        /// <summary>Not found (the entry is not of the parish, or the parish is gone).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
