namespace CatholicConnect.Parish.Infrastructure.Models.Input.Profile
{
    /// <summary>
    /// Input DTO of the Contact Details dialog of My Profile: the mobile number, the mailing address and, unless it is the same, the physical address.
    /// The user is never part of the request (it is the signed-in user). Bound from the JSON body of ProfileController.UpdateContact.
    /// </summary>
    public class ContactDTO
    {
        /// <summary>
        /// Gets or sets the mobile number (required, at least 10 digits).
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first line of the mailing address (required).
        /// </summary>
        public string MailingAddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second line of the mailing address.
        /// </summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the mailing address (required).
        /// </summary>
        public string MailingCity { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state of the mailing address (dbo.State.Id); required when the country has states.
        /// </summary>
        public int? MailingStateId { get; set; }

        /// <summary>
        /// Gets or sets the country of the mailing address (dbo.Country.Id, required).
        /// </summary>
        public int MailingCountryId { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the mailing address (required; the United States format for that country).
        /// </summary>
        public string MailingZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the physical address is the mailing address (the physical fields are then ignored).
        /// </summary>
        public bool IsPhysicalSameAsMailing { get; set; }

        /// <summary>
        /// Gets or sets the first line of the physical address (required when it differs from the mailing address).
        /// </summary>
        public string? PhysicalAddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the physical address.
        /// </summary>
        public string? PhysicalAddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the physical address (required when it differs).
        /// </summary>
        public string? PhysicalCity { get; set; }

        /// <summary>
        /// Gets or sets the state of the physical address; required when its country has states.
        /// </summary>
        public int? PhysicalStateId { get; set; }

        /// <summary>
        /// Gets or sets the country of the physical address (required when it differs).
        /// </summary>
        public int? PhysicalCountryId { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the physical address (required when it differs).
        /// </summary>
        public string? PhysicalZipCode { get; set; }
    }

    /// <summary>
    /// Input DTO of a photo upload: one image file (PNG or JPEG, at most 1 MB). Bound from the multipart form of ProfileController.UploadPhoto.
    /// </summary>
    public class ProfilePhotoDTO
    {
        /// <summary>
        /// Gets or sets the photo.
        /// </summary>
        public IFormFile? Photo { get; set; }
    }

    /// <summary>
    /// Input DTO of the Change Number dialog of the Communication Center: only the mobile number. The user is the signed-in user.
    /// Bound from the JSON body of ProfileController.UpdateMobile.
    /// </summary>
    public class MobileDTO
    {
        /// <summary>
        /// Gets or sets the mobile number (required, at least 10 digits).
        /// </summary>
        public string Mobile { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the Send OTP button of the Change Email dialog: the new sign-in e-mail the code is mailed to.
    /// The user is never part of the request (it is the signed-in user). Bound from the JSON body of ProfileController.SendEmailChangeCode; the base of ChangeEmailDTO.
    /// </summary>
    public class SendEmailChangeCodeDTO
    {
        /// <summary>
        /// Gets or sets the new sign-in e-mail (required, an e-mail address, at most 255 characters).
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the Save button of the Change Email dialog: the new sign-in e-mail and the code mailed to it, which proves the address is the user's.
    /// The user is never part of the request (it is the signed-in user). Bound from the JSON body of ProfileController.ChangeEmail.
    /// </summary>
    public class ChangeEmailDTO: SendEmailChangeCodeDTO
    {
        /// <summary>
        /// Gets or sets the six-digit code mailed to the new e-mail (required); the procedure compares its hash and never stores the code.
        /// </summary>
        public string Code { get; set; } = string.Empty;
    }
}
