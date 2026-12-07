namespace CatholicConnect.Event.Infrastructure.Models.Input.Participant
{
    /// <summary>
    /// Input DTO of the participant sign-up (the legacy user-registration page): the account, the names and the address. The account is one per e-mail and not of a
    /// parish (decision P5-2); the password is encrypted by the procedure (EV10). Bound from the body of ParticipantAccountController.SignUp.
    /// </summary>
    public class ParticipantSignUpDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address: the sign-in name, unique in any letter case.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password as typed (8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a symbol).
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password typed again; it must equal Password.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the middle name, or null.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date of birth (yyyy-MM-dd, in the past), or null.
        /// </summary>
        public string? DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the gender (1 Male, 2 Female, 3 Other), or null.
        /// </summary>
        public int? Gender { get; set; }

        /// <summary>
        /// Gets or sets the phone number, or null (optional since script 153).
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the first address line, or null (optional since script 153).
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null (optional since script 153).
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state (dbo.State.Id), or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code, or null (optional since script 153).
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id), or null.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the image captcha the form was given (ParticipantAccount/GetCaptcha); never stored.
        /// </summary>
        public string? CaptchaId { get; set; }

        /// <summary>
        /// Gets or sets the characters the person read in the captcha image; checked by the server (once per captcha), never stored.
        /// </summary>
        public string? CaptchaAnswer { get; set; }
    }

    /// <summary>
    /// Input DTO of the e-mail verification: the six-digit code the participant received. The participant is the one of the token.
    /// </summary>
    public class VerifyEmailDTO
    {
        /// <summary>
        /// Gets or sets the code as typed (six digits).
        /// </summary>
        public string Code { get; set; } = string.Empty;
    }
}
