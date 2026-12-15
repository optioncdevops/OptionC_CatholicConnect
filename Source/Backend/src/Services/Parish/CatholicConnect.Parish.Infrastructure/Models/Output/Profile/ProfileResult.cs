namespace CatholicConnect.Parish.Infrastructure.Models.Output.Profile
{
    /// <summary>
    /// The profile of the signed-in user (Parish.usp_Profile_Manage ActionId 1): the account from dbo.UserDetails (read only on the page), the contact
    /// details of Parish.UserProfile (null when nothing was saved yet) with the state and country names, and whether a photo is stored. The stored photo
    /// file name never leaves the server.
    /// </summary>
    public class ProfileResult
    {
        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the primary role.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the parish.
        /// </summary>
        public string? ParishName { get; set; }

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the first line of the mailing address.
        /// </summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the mailing address.
        /// </summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the mailing address.
        /// </summary>
        public string? MailingCity { get; set; }

        /// <summary>
        /// Gets or sets the state of the mailing address.
        /// </summary>
        public int? MailingStateId { get; set; }

        /// <summary>
        /// Gets or sets the state name of the mailing address.
        /// </summary>
        public string? MailingStateName { get; set; }

        /// <summary>
        /// Gets or sets the country of the mailing address.
        /// </summary>
        public int? MailingCountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name of the mailing address.
        /// </summary>
        public string? MailingCountryName { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the mailing address.
        /// </summary>
        public string? MailingZipCode { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the physical address is the mailing address.
        /// </summary>
        public bool IsPhysicalSameAsMailing { get; set; }

        /// <summary>
        /// Gets or sets the first line of the physical address.
        /// </summary>
        public string? PhysicalAddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the physical address.
        /// </summary>
        public string? PhysicalAddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the physical address.
        /// </summary>
        public string? PhysicalCity { get; set; }

        /// <summary>
        /// Gets or sets the state of the physical address.
        /// </summary>
        public int? PhysicalStateId { get; set; }

        /// <summary>
        /// Gets or sets the state name of the physical address.
        /// </summary>
        public string? PhysicalStateName { get; set; }

        /// <summary>
        /// Gets or sets the country of the physical address.
        /// </summary>
        public int? PhysicalCountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name of the physical address.
        /// </summary>
        public string? PhysicalCountryName { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the physical address.
        /// </summary>
        public string? PhysicalZipCode { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a photo is stored (the page fetches it through GetPhoto).
        /// </summary>
        public bool HasPhoto { get; set; }
    }

    /// <summary>
    /// A country of the Contact Details dialog (Parish.usp_Profile_Manage ActionId 5, first result set).
    /// </summary>
    public class ProfileCountryOptionResult
    {
        /// <summary>
        /// Gets or sets the country identifier.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the country has states (a state is then required).
        /// </summary>
        public bool HasStates { get; set; }
    }

    /// <summary>
    /// A state of the Contact Details dialog (Parish.usp_Profile_Manage ActionId 5, second result set).
    /// </summary>
    public class ProfileStateOptionResult
    {
        /// <summary>
        /// Gets or sets the state identifier.
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the country of the state.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string StateName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of ProfileController.GetOptions: the countries and the states of the Contact Details dialog in one call.
    /// </summary>
    public class ProfileOptionsResult
    {
        /// <summary>
        /// Gets or sets the active countries by name.
        /// </summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the active states by name, each with its country.
        /// </summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the contact save (Parish.usp_Profile_Manage ActionId 2).
    /// </summary>
    public class ProfileSaveResult
    {
        /// <summary>
        /// Gets or sets the result: a ProfileSaveStatus.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the photo set and remove (Parish.usp_Profile_Manage ActionId 3 and 6): the result and the file the service removes.
    /// </summary>
    public class ProfilePhotoSaveResult: ProfileSaveResult
    {
        /// <summary>
        /// Gets or sets the stored file name of the photo that was replaced or removed, or null.
        /// </summary>
        public string? PreviousPhotoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the save actions of Parish.usp_Profile_Manage.
    /// </summary>
    public enum ProfileSaveStatus
    {
        /// <summary>The physical state is required for the selected country.</summary>
        PhysicalStateRequired = -8,

        /// <summary>The physical state does not belong to the physical country.</summary>
        PhysicalStateNotInCountry = -7,

        /// <summary>The physical country is not valid.</summary>
        PhysicalCountryInvalid = -6,

        /// <summary>The mailing state is required for the selected country.</summary>
        MailingStateRequired = -5,

        /// <summary>The mailing state does not belong to the mailing country.</summary>
        MailingStateNotInCountry = -4,

        /// <summary>The mailing country is not valid.</summary>
        MailingCountryInvalid = -3,

        /// <summary>The user does not exist, or has no photo to remove.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The result codes of Parish.usp_Profile_EmailChange_Manage (script 883), read from a ProfileSaveResult row.
    /// </summary>
    public enum ProfileEmailStatus
    {
        /// <summary>Too many wrong codes in the current one-hour window (verify).</summary>
        TooManyTries = -7,

        /// <summary>The code is wrong (verify).</summary>
        CodeWrong = -5,

        /// <summary>No live code for this e-mail: none, expired or sent to another address (verify).</summary>
        CodeExpired = -4,

        /// <summary>A code was sent less than the resend wait ago (send).</summary>
        ResendTooSoon = -3,

        /// <summary>Another account that is not deleted uses the e-mail.</summary>
        EmailInUse = -2,

        /// <summary>The user does not exist or cannot use the Parish portal.</summary>
        NotFound = 0,

        /// <summary>The code was stored (send) or the e-mail was changed (verify).</summary>
        Done = 1,

        /// <summary>The e-mail is the one already stored (send).</summary>
        Unchanged = 2
    }
}
