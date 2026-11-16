namespace CatholicConnect.Parish.Infrastructure.Models.Input.Confirmation
{
    /// <summary>
    /// Input DTO to add an entry to the confirmation register of the signed-in user's parish. Bound from the JSON body of ConfirmationController.SaveConfirmation.
    /// </summary>
    public class ConfirmationDTO: SacramentParentsDTO
    {
        /// <summary>Gets or sets the confirmation name, or null.</summary>
        public string? ConfirmationName { get; set; }

        /// <summary>Gets or sets the date of the confirmation (required, not in the future).</summary>
        public DateTime? ConfirmationDate { get; set; }

        /// <summary>Gets or sets the sponsor's name, or null.</summary>
        public string? SponsorName { get; set; }
    }

    /// <summary>
    /// Input DTO to update a confirmation entry: the same columns plus the identifier (the code never changes). Bound from the JSON body of
    /// ConfirmationController.UpdateConfirmation.
    /// </summary>
    public class ConfirmationUpdateDTO: ConfirmationDTO
    {
        /// <summary>Gets or sets the identifier of the entry to update.</summary>
        public int Id { get; set; }
    }
}
