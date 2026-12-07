namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.User
{
    /// <summary>
    /// The editable columns every Acutis user save sends (add and update), as the multipart form fields of the user form. The audit columns, the
    /// portal flags and the password are never part of the shared base. The photo is the optional image part of the form.
    /// </summary>
    public class UserBaseDTO
    {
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
        /// Gets or sets the gender: 0 male, 1 female (the legacy coding, ParishAcutis.UserDetails.Gender).
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Gets or sets the home phone number, or null.
        /// </summary>
        public string? HomePhone { get; set; }

        /// <summary>
        /// Gets or sets the mobile phone number.
        /// </summary>
        public string CellPhone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the work phone number.
        /// </summary>
        public string OfficePhone { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string Address1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? Address2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id); null for a country without states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the zip or postal code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address, which is also the user name of the sign-in.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role (ParishAcutis.Role.Id).
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user is active; null keeps the current status on an update and means active on a new user (an omitted field never re-activates anyone).
        /// </summary>
        public bool? IsActive { get; set; }

        /// <summary>
        /// Gets or sets the photo (PNG or JPEG, at most 1 MB), or null for none.
        /// </summary>
        public IFormFile? Photo { get; set; }
    }

    /// <summary>
    /// Input DTO to add an Acutis user: the editable columns plus the password typed twice. Bound from the multipart form of
    /// UserController.SaveUser; only the hash of the password is stored.
    /// </summary>
    public class UserDTO: UserBaseDTO
    {
        /// <summary>
        /// Gets or sets the password of the new user.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password typed a second time.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to update an Acutis user: the editable columns plus the identifier and the choice to remove the photo. The password is not
    /// changed by an update. Bound from the multipart form of UserController.UpdateUser.
    /// </summary>
    public class UserUpdateDTO: UserBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the user to update.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current photo is removed (ignored when a new photo is sent, which replaces it).
        /// </summary>
        public bool RemovePhoto { get; set; }
    }

    /// <summary>
    /// Input DTO to activate or deactivate an Acutis user from the User Details grid. Bound from the JSON body of UserController.UpdateUserStatus.
    /// </summary>
    public class UserStatusDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the user whose status is changed.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active after the change (true activates, false deactivates).
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Input DTO to set a new password of another Acutis user from the User Details grid (the Change Password popup). Bound from the JSON body of
    /// UserController.ResetUserPassword. The password is encrypted in SQL Server and never returned.
    /// </summary>
    public class UserPasswordDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the user whose password is set.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the new password (8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character).
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password typed a second time.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query of the Acutis user list: paging, search (prefix of the last name, first name or e-mail) and sort (name, email, role, status).
    /// Bound from the query string of UserController.GetUsers.
    /// </summary>
    public class UserQueryDTO: PagedQueryDTO
    {
    }
}
