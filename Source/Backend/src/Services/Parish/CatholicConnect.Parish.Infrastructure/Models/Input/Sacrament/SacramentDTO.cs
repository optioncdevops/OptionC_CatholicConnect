namespace CatholicConnect.Parish.Infrastructure.Models.Input.Sacrament
{
    /// <summary>
    /// The columns every sacramental register save sends (add and update): the code, the place, the minister, the register book references, the notations and the
    /// remarks. The narrowest base of the register input DTOs (matrimony, with its two spouses, derives from it directly).
    /// </summary>
    public class SacramentRecordDTO
    {
        /// <summary>Gets or sets the register code, typed only when the parish types its codes (otherwise the server generates it and ignores this value); an update
        /// never changes it.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the place of the sacrament (required; the form defaults to the parish name).</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the minister (required; the form defaults to the parish pastor).</summary>
        public string MinisterName { get; set; } = string.Empty;

        /// <summary>Gets or sets the register book number, or null.</summary>
        public string? BookNumber { get; set; }

        /// <summary>Gets or sets the page of the register book, or null.</summary>
        public string? BookPage { get; set; }

        /// <summary>Gets or sets the entry number on the page, or null.</summary>
        public string? EntryNumber { get; set; }

        /// <summary>Gets or sets the notations (marginal notes), or null.</summary>
        public string? Notations { get; set; }

        /// <summary>Gets or sets the remarks, or null.</summary>
        public string? Remarks { get; set; }
    }

    /// <summary>
    /// The columns of a register entry about one person (baptism, eucharist, confirmation, anointing, funeral): the optional member of the parish and the names
    /// always stored on the entry (prefilled from the member, typed for a non-member; decision P30).
    /// </summary>
    public class SacramentEntryDTO: SacramentRecordDTO
    {
        /// <summary>Gets or sets the member of the parish (Parish.Member.Id), or null for a non-member.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The columns of a register entry that also records the parents (baptism, eucharist, confirmation): the person and the father's and mother's names (required by
    /// the baptism, optional and prefilled from the baptism on the later registers).
    /// </summary>
    public class SacramentParentsDTO: SacramentEntryDTO
    {
        /// <summary>Gets or sets the father's name, or null.</summary>
        public string? FatherName { get; set; }

        /// <summary>Gets or sets the mother's name, or null.</summary>
        public string? MotherName { get; set; }
    }

    /// <summary>
    /// Query of a register list: the paging, the search (prefix of the last name, the first name or the code), the sort and the optional range of the sacrament
    /// date. Bound from the query string of the register list actions.
    /// </summary>
    public class SacramentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first sacrament date of the list, or null.</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last sacrament date of the list, or null.</summary>
        public DateTime? ToDate { get; set; }
    }

    /// <summary>
    /// Query of the member picker of the register forms: the paging and the search (prefix of the last or first name of a live member of the parish). Bound from the
    /// query string of the Search{Register}Members actions.
    /// </summary>
    public class SacramentMemberQueryDTO: PagedQueryDTO
    {
    }
}
