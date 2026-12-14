namespace CatholicConnect.Parish.Infrastructure.Models.Output.SacramentalRecord
{
    /// <summary>
    /// One member whose records the signed-in member may see (Parish.usp_SacramentalRecord_Manage ActionId 1): the member, or every member of the family for
    /// its head (owner decision F4). The member filter of the Sacramental Records page.
    /// </summary>
    public class SacramentalRecordMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name ("Last, First").</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship with the Head of Family.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is the signed-in member.</summary>
        public bool IsSelf { get; set; }
    }

    /// <summary>
    /// One register entry of the Sacramental Records page (Parish.usp_SacramentalRecord_Manage ActionId 2), from any parish: the entry stays with the parish
    /// that registered it.
    /// </summary>
    public class SacramentalRecordResult
    {
        /// <summary>Gets or sets the register (a SacramentalRecordKind).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the identifier of the register entry.</summary>
        public int EntryId { get; set; }

        /// <summary>Gets or sets the member of the entry.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the name of the member ("Last, First").</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the sacrament (for a funeral, the burial date).</summary>
        public DateTime SacramentDate { get; set; }

        /// <summary>Gets or sets the register code of the entry.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the church or place.</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>Gets or sets the minister.</summary>
        public string MinisterName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish that registered the entry.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the register book number, or null.</summary>
        public string? BookNumber { get; set; }

        /// <summary>Gets or sets the register page, or null.</summary>
        public string? BookPage { get; set; }

        /// <summary>Gets or sets the entry number, or null.</summary>
        public string? EntryNumber { get; set; }

        /// <summary>Gets or sets the spouse of a marriage ("Last, First"), or null for the other registers.</summary>
        public string? SpouseName { get; set; }
    }

    /// <summary>
    /// The registers of the Sacramental Records page. 1 to 5 are the kinds of Parish.SacramentRequest; the values are those of the procedure and never change.
    /// </summary>
    public enum SacramentalRecordKind: byte
    {
        /// <summary>Baptism.</summary>
        Baptism = 1,

        /// <summary>Holy Eucharist (First Holy Communion).</summary>
        HolyEucharist = 2,

        /// <summary>Confirmation.</summary>
        Confirmation = 3,

        /// <summary>Holy Matrimony.</summary>
        Matrimony = 4,

        /// <summary>Funeral.</summary>
        Funeral = 5,

        /// <summary>Anointing of the Sick.</summary>
        AnointingOfTheSick = 6
    }

    /// <summary>
    /// The sacrament status of one member whose records the signed-in member may see (Parish.usp_SacramentalRecord_Manage ActionId 3, script 885): whether the
    /// member has received Baptism, First Communion, Confirmation and Marriage, from a live register entry linked to the member in any parish or a date in the
    /// member's sacrament summary (Parish.MemberSacrament). The Sacrament Status card and the Family Sacramental Status grid of the Member Portal.
    /// </summary>
    public class SacramentStatusResult: SacramentalRecordMemberResult
    {
        /// <summary>Gets or sets a value indicating whether the member has received Baptism.</summary>
        public bool HasBaptism { get; set; }

        /// <summary>Gets or sets a value indicating whether the member has received First Communion.</summary>
        public bool HasEucharist { get; set; }

        /// <summary>Gets or sets a value indicating whether the member has received Confirmation.</summary>
        public bool HasConfirmation { get; set; }

        /// <summary>Gets or sets a value indicating whether the member has received Marriage.</summary>
        public bool HasMatrimony { get; set; }
    }
}
