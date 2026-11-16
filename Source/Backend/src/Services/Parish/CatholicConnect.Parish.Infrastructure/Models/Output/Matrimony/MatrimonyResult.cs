namespace CatholicConnect.Parish.Infrastructure.Models.Output.Matrimony
{
    /// <summary>
    /// One row of the matrimony list (Parish.usp_Matrimony_Manage ActionId 5): the row columns, the groom and the bride (member and names), the date of the marriage
    /// and the witnesses.
    /// </summary>
    public class MatrimonyListResult: SacramentRowResult
    {
        /// <summary>Gets or sets the groom's member of the parish, or null for a non-member.</summary>
        public int? GroomMemberId { get; set; }

        /// <summary>Gets or sets the groom's first name.</summary>
        public string GroomFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the groom's middle name, or null.</summary>
        public string? GroomMiddleName { get; set; }

        /// <summary>Gets or sets the groom's last name.</summary>
        public string GroomLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the bride's member of the parish, or null for a non-member.</summary>
        public int? BrideMemberId { get; set; }

        /// <summary>Gets or sets the bride's first name.</summary>
        public string BrideFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the bride's middle name, or null.</summary>
        public string? BrideMiddleName { get; set; }

        /// <summary>Gets or sets the bride's last name.</summary>
        public string BrideLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the marriage.</summary>
        public DateTime MarriageDate { get; set; }

        /// <summary>Gets or sets the first witness's name.</summary>
        public string FirstWitnessName { get; set; } = string.Empty;

        /// <summary>Gets or sets the second witness's name.</summary>
        public string SecondWitnessName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One matrimony entry read whole (Parish.usp_Matrimony_Manage ActionId 4, and the entry of the certificate, ActionId 7): the list columns, the member code and
    /// family of each linked spouse, the dates of birth and parents, the place, the register book references, the notations and the remarks. The register columns
    /// that SacramentEntryResult carries for the one-person registers are declared here again, because the entry derives from its list row.
    /// </summary>
    public class MatrimonyResult: MatrimonyListResult
    {
        /// <summary>Gets or sets the groom's member code, or null for a non-member.</summary>
        public string? GroomMemberCode { get; set; }

        /// <summary>Gets or sets the family name of the groom's member, or null for a non-member.</summary>
        public string? GroomFamilyName { get; set; }

        /// <summary>Gets or sets the groom's date of birth, or null.</summary>
        public DateTime? GroomDateOfBirth { get; set; }

        /// <summary>Gets or sets the groom's father's name, or null.</summary>
        public string? GroomFatherName { get; set; }

        /// <summary>Gets or sets the groom's mother's name, or null.</summary>
        public string? GroomMotherName { get; set; }

        /// <summary>Gets or sets the bride's member code, or null for a non-member.</summary>
        public string? BrideMemberCode { get; set; }

        /// <summary>Gets or sets the family name of the bride's member, or null for a non-member.</summary>
        public string? BrideFamilyName { get; set; }

        /// <summary>Gets or sets the bride's date of birth, or null.</summary>
        public DateTime? BrideDateOfBirth { get; set; }

        /// <summary>Gets or sets the bride's father's name, or null.</summary>
        public string? BrideFatherName { get; set; }

        /// <summary>Gets or sets the bride's mother's name, or null.</summary>
        public string? BrideMotherName { get; set; }

        /// <summary>Gets or sets the place of the marriage.</summary>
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
}
