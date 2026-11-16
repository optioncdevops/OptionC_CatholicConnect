namespace CatholicConnect.Parish.Infrastructure.Models.Input.Matrimony
{
    /// <summary>
    /// Input DTO to add an entry to the matrimony register of the signed-in user's parish: the shared register columns, the groom and the bride (each an optional
    /// member of the parish with the names always stored on the entry, decision P30), the date of the marriage and the two witnesses. Bound from the JSON body of
    /// MatrimonyController.SaveMatrimony.
    /// </summary>
    public class MatrimonyDTO: SacramentRecordDTO
    {
        /// <summary>Gets or sets the groom's member of the parish (Parish.Member.Id), or null for a non-member.</summary>
        public int? GroomMemberId { get; set; }

        /// <summary>Gets or sets the groom's first name.</summary>
        public string GroomFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the groom's middle name, or null.</summary>
        public string? GroomMiddleName { get; set; }

        /// <summary>Gets or sets the groom's last name.</summary>
        public string GroomLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the groom's date of birth, or null.</summary>
        public DateTime? GroomDateOfBirth { get; set; }

        /// <summary>Gets or sets the groom's father's name, or null.</summary>
        public string? GroomFatherName { get; set; }

        /// <summary>Gets or sets the groom's mother's name, or null.</summary>
        public string? GroomMotherName { get; set; }

        /// <summary>Gets or sets the bride's member of the parish (Parish.Member.Id), or null for a non-member.</summary>
        public int? BrideMemberId { get; set; }

        /// <summary>Gets or sets the bride's first name.</summary>
        public string BrideFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the bride's middle name, or null.</summary>
        public string? BrideMiddleName { get; set; }

        /// <summary>Gets or sets the bride's last name.</summary>
        public string BrideLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the bride's date of birth, or null.</summary>
        public DateTime? BrideDateOfBirth { get; set; }

        /// <summary>Gets or sets the bride's father's name, or null.</summary>
        public string? BrideFatherName { get; set; }

        /// <summary>Gets or sets the bride's mother's name, or null.</summary>
        public string? BrideMotherName { get; set; }

        /// <summary>Gets or sets the date of the marriage (required, not in the future).</summary>
        public DateTime? MarriageDate { get; set; }

        /// <summary>Gets or sets the first witness's name (required).</summary>
        public string FirstWitnessName { get; set; } = string.Empty;

        /// <summary>Gets or sets the second witness's name (required).</summary>
        public string SecondWitnessName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to update a matrimony entry: the same columns plus the identifier (the code never changes). Bound from the JSON body of
    /// MatrimonyController.UpdateMatrimony.
    /// </summary>
    public class MatrimonyUpdateDTO: MatrimonyDTO
    {
        /// <summary>Gets or sets the identifier of the entry to update.</summary>
        public int Id { get; set; }
    }
}
