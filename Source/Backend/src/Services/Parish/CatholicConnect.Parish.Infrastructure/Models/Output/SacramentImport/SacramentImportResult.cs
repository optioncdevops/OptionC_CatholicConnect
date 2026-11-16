namespace CatholicConnect.Parish.Infrastructure.Models.Output.SacramentImport
{
    /// <summary>
    /// The pending upload of a register import (Parish.usp_SacramentImport_Manage ActionId 4, and the answer of an upload): the batch and its row counts.
    /// </summary>
    public class SacramentImportSummaryResult: ImportBatchResult
    {
        /// <summary>Gets or sets the number of rows of the upload.</summary>
        public int TotalRows { get; set; }

        /// <summary>Gets or sets the number of rows with an error.</summary>
        public int ErrorRows { get; set; }
    }

    /// <summary>
    /// One pending row of a register import (ActionId 5): the text as typed of the columns the review grid shows, the error bits and their messages.
    /// </summary>
    public class SacramentImportRowResult: ImportRowResult
    {
        /// <summary>Gets or sets the typed register code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the member code of the person (the groom), or null.</summary>
        public string? MemberCode { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the date of the sacrament as typed.</summary>
        public string? SacramentDate { get; set; }

        /// <summary>Gets or sets the bride's member code (matrimony), or null.</summary>
        public string? SpouseMemberCode { get; set; }

        /// <summary>Gets or sets the bride's first name (matrimony), or null.</summary>
        public string? SpouseFirstName { get; set; }

        /// <summary>Gets or sets the bride's last name (matrimony), or null.</summary>
        public string? SpouseLastName { get; set; }

        /// <summary>Gets or sets the place of the sacrament.</summary>
        public string? Place { get; set; }

        /// <summary>Gets or sets the minister's name.</summary>
        public string? MinisterName { get; set; }
    }

    /// <summary>
    /// The outcome of a register import confirm (ActionId 2): the result and the numbers of rows imported and skipped.
    /// </summary>
    public class SacramentImportCommitResult: ImportCommitResult
    {
        /// <summary>Gets or sets the number of entries saved.</summary>
        public int Imported { get; set; }

        /// <summary>Gets or sets the number of rows skipped (with an error).</summary>
        public int Skipped { get; set; }
    }

    /// <summary>
    /// The error bits of a register import row (Parish.SacramentImportRow.ErrorFlags, script 080); the service names the register's own message for each.
    /// </summary>
    [Flags]
    public enum SacramentImportErrors: long
    {
        /// <summary>No error.</summary>
        None = 0,

        /// <summary>The parish types its codes and the row has none.</summary>
        CodeRequired = 1L << 0,

        /// <summary>The code is longer than 20 characters.</summary>
        CodeTooLong = 1L << 1,

        /// <summary>The code is used in the file, by a live entry of the parish, or by a generated code at confirm.</summary>
        CodeExists = 1L << 2,

        /// <summary>The member code is not a live member of the parish.</summary>
        MemberUnknown = 1L << 3,

        /// <summary>The member already has a live entry (matrimony: on the date) or appears twice in the file.</summary>
        MemberTaken = 1L << 4,

        /// <summary>A linked member or spouse has no baptism (eucharist, confirmation, matrimony).</summary>
        BaptismRequired = 1L << 5,

        /// <summary>The first name (the groom's) is missing.</summary>
        FirstNameRequired = 1L << 6,

        /// <summary>The last name (the groom's) is missing.</summary>
        LastNameRequired = 1L << 7,

        /// <summary>A name is longer than 100 characters.</summary>
        NameTooLong = 1L << 8,

        /// <summary>The gender is not Male or Female (baptism).</summary>
        GenderInvalid = 1L << 9,

        /// <summary>A date of birth is not a yyyy-MM-dd date or is in the future.</summary>
        DateOfBirthInvalid = 1L << 10,

        /// <summary>The date of the sacrament is missing.</summary>
        SacramentDateRequired = 1L << 11,

        /// <summary>The date of the sacrament is not a yyyy-MM-dd date.</summary>
        SacramentDateInvalid = 1L << 12,

        /// <summary>The date of the sacrament is in the future.</summary>
        SacramentDateInFuture = 1L << 13,

        /// <summary>The date of the first reconciliation is not a date or is after the eucharist.</summary>
        ReconciliationDateInvalid = 1L << 14,

        /// <summary>The father or the mother is missing (baptism).</summary>
        ParentsRequired = 1L << 15,

        /// <summary>The baptism name is missing (baptism).</summary>
        ChristianNameRequired = 1L << 16,

        /// <summary>Neither godparent is given (baptism).</summary>
        GodparentRequired = 1L << 17,

        /// <summary>The place is missing.</summary>
        PlaceRequired = 1L << 18,

        /// <summary>The minister is missing.</summary>
        MinisterRequired = 1L << 19,

        /// <summary>A text is longer than its column.</summary>
        TextTooLong = 1L << 20,

        /// <summary>Witness 1 or witness 2 is missing (matrimony).</summary>
        WitnessRequired = 1L << 21,

        /// <summary>The bride's first or last name is missing (matrimony).</summary>
        SpouseNameRequired = 1L << 22,

        /// <summary>The bride's member code is not a live member of the parish (matrimony).</summary>
        SpouseMemberUnknown = 1L << 23,

        /// <summary>The groom and the bride are the same member (matrimony).</summary>
        SameMember = 1L << 24,

        /// <summary>A date of birth is after the baptism or not before the marriage.</summary>
        BirthAfterSacrament = 1L << 25
    }
}
