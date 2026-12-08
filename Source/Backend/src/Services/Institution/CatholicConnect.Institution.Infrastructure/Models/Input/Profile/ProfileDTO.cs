namespace CatholicConnect.Institution.Infrastructure.Models.Input.Profile
{
    /// <summary>
    /// The body of ProfileController.UpdateProfile: the names of the signed-in account (decision IN20). The e-mail is the login and is not changed here. Checked by ProfileDTOValidator.
    /// </summary>
    public class ProfileDTO
    {
        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;
    }
}
