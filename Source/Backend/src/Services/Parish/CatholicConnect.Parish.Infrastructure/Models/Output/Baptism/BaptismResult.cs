namespace CatholicConnect.Parish.Infrastructure.Models.Output.Baptism
{
    /// <summary>
    /// One row of the baptism list (Parish.usp_Baptism_Manage ActionId 5): the shared list columns, the Christian name, the date and the godparents.
    /// </summary>
    public class BaptismListResult: SacramentListResult
    {
        /// <summary>Gets or sets the Christian (baptism) name.</summary>
        public string BaptismName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the baptism.</summary>
        public DateTime BaptismDate { get; set; }

        /// <summary>Gets or sets the godfather's name, or null.</summary>
        public string? GodfatherName { get; set; }

        /// <summary>Gets or sets the godmother's name, or null.</summary>
        public string? GodmotherName { get; set; }
    }

    /// <summary>
    /// One baptism entry read whole (Parish.usp_Baptism_Manage ActionId 4, and the entry of the certificate, ActionId 7).
    /// </summary>
    public class BaptismResult: SacramentParentsResult
    {
        /// <summary>Gets or sets the gender (0 male, 1 female).</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the place of birth, or null.</summary>
        public string? PlaceOfBirth { get; set; }

        /// <summary>Gets or sets the Christian (baptism) name.</summary>
        public string BaptismName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the baptism.</summary>
        public DateTime BaptismDate { get; set; }

        /// <summary>Gets or sets the godfather's name, or null.</summary>
        public string? GodfatherName { get; set; }

        /// <summary>Gets or sets the godmother's name, or null.</summary>
        public string? GodmotherName { get; set; }
    }
}
