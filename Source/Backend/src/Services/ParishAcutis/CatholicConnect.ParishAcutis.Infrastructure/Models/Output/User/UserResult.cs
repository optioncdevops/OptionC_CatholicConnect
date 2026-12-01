namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.User
{
    /// <summary>
    /// One row of the Acutis user list: who the user is, the role, the status, the work phone and the last sign-in. Never carries a password or a hash.
    /// Mapped by Dapper from result 1 of ParishAcutis.usp_User_Manage (ActionId 5) and from ActionId 4.
    /// </summary>
    public class UserBaseResult
    {
        /// <summary>
        /// Gets or sets the user identifier (ParishAcutis.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role identifier.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role name.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the user is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the work phone number, or null for a user whose profile has not been saved yet.
        /// </summary>
        public string? OfficePhone { get; set; }

        /// <summary>
        /// Gets or sets when the user last signed in to the Acutis portal (UTC), or null for a user who never signed in.
        /// </summary>
        public DateTime? LastLoginOn { get; set; }
    }

    /// <summary>
    /// One Acutis user with the contact, address and photo flag, for the edit form. The profile columns are null for a user whose profile has
    /// not been saved yet (the first administrator). Never carries a password or a hash, and never the stored photo file name.
    /// </summary>
    public class UserResult: UserBaseResult
    {
        /// <summary>
        /// Gets or sets the middle name, or null.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the gender: 0 male, 1 female, or null when not given.
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Gets or sets the home phone number, or null.
        /// </summary>
        public string? HomePhone { get; set; }

        /// <summary>
        /// Gets or sets the mobile phone number, or null.
        /// </summary>
        public string? CellPhone { get; set; }

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? Address1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? Address2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state identifier, or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the country identifier, or null.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the zip or postal code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user has a photo (GetPhoto then returns it).
        /// </summary>
        public bool HasPhoto { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of ParishAcutis.usp_User_Manage.
    /// </summary>
    public class UserSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a negative UserSaveStatus
        /// (0 is NotFound).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the photo file the service must remove from the file folder after the action: the one an update replaced or removed,
        /// or the one of a deleted user; null when nothing is to be removed.
        /// </summary>
        public string? PreviousPhotoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of ParishAcutis.usp_User_Manage (an add returns the new id when positive).
    /// </summary>
    public enum UserSaveStatus
    {
        /// <summary>A user with the same e-mail exists.</summary>
        EmailExists = -1,

        /// <summary>The role is not an Acutis role.</summary>
        InvalidRole = -2,

        /// <summary>The country does not exist or is not active.</summary>
        InvalidCountry = -3,

        /// <summary>The state does not belong to the country.</summary>
        InvalidState = -4,

        /// <summary>The country has states and none was given.</summary>
        StateRequired = -5,

        /// <summary>The last active Acutis Admin may not be deleted, deactivated or given another role.</summary>
        LastAdministrator = -6,

        /// <summary>A user may not delete himself.</summary>
        SelfDelete = -7,

        /// <summary>Only an Acutis Admin may create, change, give or take away the Acutis Admin role, or delete such an account.</summary>
        AdminRoleRestricted = -8,

        /// <summary>Nobody may change the role of the own account.</summary>
        OwnRoleChange = -9,

        /// <summary>Nobody may activate or deactivate the own account.</summary>
        OwnStatusChange = -10,

        /// <summary>The own password is not set through the administrator action (the profile page asks for the current password).</summary>
        OwnPasswordReset = -11,

        /// <summary>The user does not exist.</summary>
        NotFound = 0,

        /// <summary>The user was updated or deleted.</summary>
        Done = 1
    }
}
