namespace CatholicConnect.Parish.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The columns every sacramental report shares (Parish.usp_Report_Sacrament): the entry, its code, the place, the minister and the register book reference.
    /// </summary>
    public class SacramentReportRowResult
    {
        /// <summary>Gets or sets the entry identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the register code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the place of the sacrament (of the funeral service for a funeral).</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the minister.</summary>
        public string MinisterName { get; set; } = string.Empty;

        /// <summary>Gets or sets the register book number, or null.</summary>
        public string? BookNumber { get; set; }

        /// <summary>Gets or sets the page of the register book, or null.</summary>
        public string? BookPage { get; set; }

        /// <summary>Gets or sets the entry number on the page, or null.</summary>
        public string? EntryNumber { get; set; }
    }

    /// <summary>
    /// The columns of a sacramental report about one person (baptism, eucharist, confirmation, funeral): the person's family and name.
    /// </summary>
    public class SacramentPersonReportResult: SacramentReportRowResult
    {
        /// <summary>Gets or sets the name of the member's family, or null for an entry without a member.</summary>
        public string? FamilyName { get; set; }

        /// <summary>Gets or sets the name as "Last, First Middle".</summary>
        public string PersonName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A row of the baptism report (feature 79).
    /// </summary>
    public class BaptismReportResult: SacramentPersonReportResult
    {
        /// <summary>Gets or sets the Christian name.</summary>
        public string BaptismName { get; set; } = string.Empty;

        /// <summary>Gets or sets the father's name.</summary>
        public string FatherName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mother's name.</summary>
        public string MotherName { get; set; } = string.Empty;

        /// <summary>Gets or sets the godfather's name, or null.</summary>
        public string? GodfatherName { get; set; }

        /// <summary>Gets or sets the godmother's name, or null.</summary>
        public string? GodmotherName { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the baptism date.</summary>
        public DateTime BaptismDate { get; set; }
    }

    /// <summary>
    /// A row of the holy eucharist report (feature 80).
    /// </summary>
    public class EucharistReportResult: SacramentPersonReportResult
    {
        /// <summary>Gets or sets the father's name, or null.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name, or null.</summary>
        public string? MotherName { get; set; }

        /// <summary>Gets or sets the date of the first holy communion.</summary>
        public DateTime EucharistDate { get; set; }

        /// <summary>Gets or sets the date of the first reconciliation, or null.</summary>
        public DateTime? ReconciliationDate { get; set; }
    }

    /// <summary>
    /// A row of the confirmation report (feature 81).
    /// </summary>
    public class ConfirmationReportResult: SacramentPersonReportResult
    {
        /// <summary>Gets or sets the confirmation name, or null.</summary>
        public string? ConfirmationName { get; set; }

        /// <summary>Gets or sets the father's name, or null.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name, or null.</summary>
        public string? MotherName { get; set; }

        /// <summary>Gets or sets the sponsor's name, or null.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the confirmation date.</summary>
        public DateTime ConfirmationDate { get; set; }
    }

    /// <summary>
    /// A row of the matrimony report (feature 82): the two spouses, their parents, the date and the witnesses.
    /// </summary>
    public class MatrimonyReportResult: SacramentReportRowResult
    {
        /// <summary>Gets or sets the bridegroom as "Last, First Middle".</summary>
        public string GroomName { get; set; } = string.Empty;

        /// <summary>Gets or sets the bridegroom's father's name, or null.</summary>
        public string? GroomFatherName { get; set; }

        /// <summary>Gets or sets the bridegroom's mother's name, or null.</summary>
        public string? GroomMotherName { get; set; }

        /// <summary>Gets or sets the bride as "Last, First Middle".</summary>
        public string BrideName { get; set; } = string.Empty;

        /// <summary>Gets or sets the bride's father's name, or null.</summary>
        public string? BrideFatherName { get; set; }

        /// <summary>Gets or sets the bride's mother's name, or null.</summary>
        public string? BrideMotherName { get; set; }

        /// <summary>Gets or sets the marriage date.</summary>
        public DateTime MarriageDate { get; set; }

        /// <summary>Gets or sets the first witness.</summary>
        public string FirstWitnessName { get; set; } = string.Empty;

        /// <summary>Gets or sets the second witness.</summary>
        public string SecondWitnessName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A row of the bereavement and funeral report (feature 83).
    /// </summary>
    public class FuneralReportResult: SacramentPersonReportResult
    {
        /// <summary>Gets or sets the date of death.</summary>
        public DateTime DateOfDeath { get; set; }

        /// <summary>Gets or sets the place of death.</summary>
        public string PlaceOfDeath { get; set; } = string.Empty;

        /// <summary>Gets or sets the cause of death, or null.</summary>
        public string? CauseOfDeath { get; set; }

        /// <summary>Gets or sets the name of the spouse, or null.</summary>
        public string? SpouseName { get; set; }

        /// <summary>Gets or sets the burial date.</summary>
        public DateTime BurialDate { get; set; }

        /// <summary>Gets or sets the burial place, or null.</summary>
        public string? BurialPlace { get; set; }
    }
}
