namespace CatholicConnect.Parish.Infrastructure.Models.Input.SacramentImport
{
    /// <summary>
    /// The register a sacrament import fills; the values are the kinds of Parish.ImportBatch (the legacy typeId of the import steps).
    /// </summary>
    public enum SacramentImportKind: byte
    {
        /// <summary>The baptism register (BaptismImportController).</summary>
        Baptism = 3,

        /// <summary>The holy eucharist register (EucharistImportController).</summary>
        Eucharist = 4,

        /// <summary>The confirmation register (ConfirmationImportController).</summary>
        Confirmation = 5,

        /// <summary>The matrimony register (MatrimonyImportController).</summary>
        Matrimony = 6
    }

    /// <summary>
    /// One row of the sheet of a register import, every cell as text (the procedure checks and converts them). The columns a register does not use stay null: the
    /// person columns hold the person of the register (the groom of a matrimony), the Spouse columns the bride; ChristianName is the baptism or confirmation name;
    /// FirstPerson / SecondPerson are the godparents, the sponsor or the witnesses; OtherDate is the date of the first reconciliation. Built by the service from the
    /// workbook, never bound from a request.
    /// </summary>
    public class SacramentImportRowDTO: ImportRowDTO
    {
        /// <summary>Gets or sets the register code (typed only when the parish types its codes), or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the member code of the person (the groom), or null for a non-member.</summary>
        public string? MemberCode { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the gender (Male or Female; baptism).</summary>
        public string? Gender { get; set; }

        /// <summary>Gets or sets the date of birth (yyyy-MM-dd).</summary>
        public string? DateOfBirth { get; set; }

        /// <summary>Gets or sets the place of birth (baptism).</summary>
        public string? PlaceOfBirth { get; set; }

        /// <summary>Gets or sets the father's name.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name.</summary>
        public string? MotherName { get; set; }

        /// <summary>Gets or sets the baptism name or the confirmation name.</summary>
        public string? ChristianName { get; set; }

        /// <summary>Gets or sets the date of the sacrament (yyyy-MM-dd).</summary>
        public string? SacramentDate { get; set; }

        /// <summary>Gets or sets the date of the first reconciliation (yyyy-MM-dd; eucharist).</summary>
        public string? OtherDate { get; set; }

        /// <summary>Gets or sets the place of the sacrament.</summary>
        public string? Place { get; set; }

        /// <summary>Gets or sets the minister's name.</summary>
        public string? MinisterName { get; set; }

        /// <summary>Gets or sets the godfather, the sponsor or witness 1.</summary>
        public string? FirstPerson { get; set; }

        /// <summary>Gets or sets the godmother or witness 2.</summary>
        public string? SecondPerson { get; set; }

        /// <summary>Gets or sets the bride's member code (matrimony), or null.</summary>
        public string? SpouseMemberCode { get; set; }

        /// <summary>Gets or sets the bride's first name (matrimony).</summary>
        public string? SpouseFirstName { get; set; }

        /// <summary>Gets or sets the bride's middle name (matrimony).</summary>
        public string? SpouseMiddleName { get; set; }

        /// <summary>Gets or sets the bride's last name (matrimony).</summary>
        public string? SpouseLastName { get; set; }

        /// <summary>Gets or sets the bride's date of birth (yyyy-MM-dd; matrimony).</summary>
        public string? SpouseDateOfBirth { get; set; }

        /// <summary>Gets or sets the bride's father's name (matrimony).</summary>
        public string? SpouseFatherName { get; set; }

        /// <summary>Gets or sets the bride's mother's name (matrimony).</summary>
        public string? SpouseMotherName { get; set; }

        /// <summary>Gets or sets the register book number.</summary>
        public string? BookNumber { get; set; }

        /// <summary>Gets or sets the page of the register book.</summary>
        public string? BookPage { get; set; }

        /// <summary>Gets or sets the entry number on the page.</summary>
        public string? EntryNumber { get; set; }

        /// <summary>Gets or sets the notations.</summary>
        public string? Notations { get; set; }

        /// <summary>Gets or sets the remarks.</summary>
        public string? Remarks { get; set; }
    }
}
