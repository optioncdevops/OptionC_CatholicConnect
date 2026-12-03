namespace CatholicConnect.Event.Infrastructure.Models.Output.User
{
    /// <summary>
    /// One Event staff user of the organisation as the Users list and the edit form show it. It never holds a password, encrypted or not.
    /// </summary>
    public class UserResult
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
        /// Gets or sets the last name (empty when none).
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number (empty when none).
        /// </summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the organisation is the home organisation of the account; false for a member through another organisation, who is read only.
        /// </summary>
        public bool IsHomeOrganization { get; set; }

        /// <summary>
        /// Gets or sets the name of the organisation the account belongs to (empty when not found, and in the single-user read, which does not return it).
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether this is the signed-in user (who cannot delete himself).
        /// </summary>
        public bool IsCurrentUser { get; set; }

        /// <summary>
        /// Gets or sets the date the account was created.
        /// </summary>
        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the role of the user in the organisation.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of the role of the user in the organisation.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result codes of Event.usp_User_Manage (script 130) in the Result column of a write: a new identifier above 0 after an add, otherwise one of these.
    /// </summary>
    public enum UserSaveStatus
    {
        /// <summary>An active account already has this e-mail (any organisation); it is never taken over.</summary>
        EmailExists = -1,

        /// <summary>A deleted account has this e-mail; it is not revived here.</summary>
        EmailRemoved = -2,

        /// <summary>The caller tries to delete himself.</summary>
        CannotDeleteSelf = -3,

        /// <summary>The user is the last Event Manager of the organisation.</summary>
        LastManager = -4,

        /// <summary>The user belongs to another organisation (listed through a membership), so it is read only here.</summary>
        OtherOrganization = -5,

        /// <summary>A name or the e-mail holds a character the column cannot store, or the password is empty.</summary>
        ValueRejected = -6,

        /// <summary>The role is not a live role of the organisation (script 161).</summary>
        RoleInvalid = -7,

        /// <summary>The caller tries to change his own role (script 161).</summary>
        OwnRoleChange = -8,

        /// <summary>The user is not staff of the organisation (or the organisation does not exist).</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
