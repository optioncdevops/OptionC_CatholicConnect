namespace CatholicConnect.Parish.Infrastructure.Models.Input.Baptism
{
    /// <summary>
    /// Input DTO to add an entry to the baptism register of the signed-in user's parish. Bound from the JSON body of BaptismController.SaveBaptism.
    /// </summary>
    public class BaptismDTO: SacramentParentsDTO
    {
        /// <summary>Gets or sets the gender (0 male, 1 female).</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the place of birth, or null.</summary>
        public string? PlaceOfBirth { get; set; }

        /// <summary>Gets or sets the Christian (baptism) name.</summary>
        public string BaptismName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the baptism (required, not in the future, not before the date of birth).</summary>
        public DateTime? BaptismDate { get; set; }

        /// <summary>Gets or sets the godfather's name, or null (a godfather or a godmother is required).</summary>
        public string? GodfatherName { get; set; }

        /// <summary>Gets or sets the godmother's name, or null (a godfather or a godmother is required).</summary>
        public string? GodmotherName { get; set; }
    }

    /// <summary>
    /// Input DTO to update a baptism entry: the same columns plus the identifier (the code never changes). Bound from the JSON body of BaptismController.UpdateBaptism.
    /// </summary>
    public class BaptismUpdateDTO: BaptismDTO
    {
        /// <summary>Gets or sets the identifier of the entry to update.</summary>
        public int Id { get; set; }
    }
}
