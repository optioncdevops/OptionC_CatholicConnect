namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Profile
{
    /// <summary>
    /// Input DTO of the Contact Details dialog of My Profile: the mobile number, the address and, unless it is the same, the mailing address (the columns of Diocese.Person).
    /// The user and the diocese are never part of the request (they are the signed-in user's). Bound from the JSON body of ProfileController.UpdateContact.
    /// </summary>
    public class ContactDTO
    {
        /// <summary>
        /// Gets or sets the mobile number (required, the format (999) 999-9999 of the Pastors and Staff forms).
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first line of the address (required).
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second line of the address.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the address (required).
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state of the address (dbo.State.Id); required when the country has states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the address (required, 12345 or 12345-6789).
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country of the address (dbo.Country.Id, required).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the mailing address is the address (the mailing fields are then ignored and stored empty).
        /// </summary>
        public bool MailingSameAsAddress { get; set; } = true;

        /// <summary>
        /// Gets or sets the first line of the mailing address (required when it differs from the address).
        /// </summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the mailing address.
        /// </summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the mailing address (required when it differs).
        /// </summary>
        public string? MailingCity { get; set; }

        /// <summary>
        /// Gets or sets the state of the mailing address; required when its country has states.
        /// </summary>
        public int? MailingStateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the mailing address (required when it differs).
        /// </summary>
        public string? MailingZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country of the mailing address (dbo.Country.Id, required when it differs).
        /// </summary>
        public int? MailingCountryId { get; set; }
    }

    /// <summary>
    /// Input DTO of a photo upload: one image file (PNG or JPEG, at most 1 MB) in the form field "image", like every image of the Diocese service. Bound from the multipart form of
    /// ProfileController.UploadPhoto.
    /// </summary>
    public class ProfilePhotoDTO: DioceseImageDTO
    {
    }
}
