namespace CatholicConnect.Donor.Infrastructure.Models.Input.Registration
{
    /// <summary>
    /// Input DTO of the e-mail check of the public sign-up, and the base of SignUpDTO: the organisation and the e-mail.
    /// </summary>
    public class CheckEmailDTO
    {
        /// <summary>
        /// Gets or sets the organisation the user signs up to (dbo.Organizations.OrganizationId).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the public sign-up. The role is not an input: it is always Donor.
    /// </summary>
    public class SignUpDTO: CheckEmailDTO
    {
        /// <summary>
        /// Gets or sets the first name of a new account.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of a new account.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password: the new account's password, or the existing account's own password, which must match.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number: exactly 10 digits (the form strips the (###) ###-#### mask), required as on the legacy sign-up form,
        /// stored on a new account (dbo.UserDetails.PhoneNumber); an existing account that joins keeps its own.
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
