namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The sign-in form: the e-mail address and the password of an Acutis user.
    /// </summary>
    public class SignInDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address (the login).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// What the API knows about the caller of a sign-in: the client address and the browser. Set by the controller from the request and passed as its own parameter of the
    /// service, so it is never bound from the body. Both values are already trimmed and capped to the column sizes.
    /// </summary>
    public class SignInClientDTO
    {
        /// <summary>
        /// Gets or sets the client address (IPv4 or IPv6 text, at most AuthenticationLimits.IpAddressMaxLength characters), or null when it is unknown.
        /// </summary>
        public string? IpAddress { get; set; }

        /// <summary>
        /// Gets or sets the browser (the User-Agent header, at most AuthenticationLimits.BrowserMaxLength characters), or null when the request sent none.
        /// </summary>
        public string? Browser { get; set; }
    }

    /// <summary>
    /// The change password form of the signed-in user. The user is the one in the token; no user id is sent.
    /// </summary>
    public class ChangePasswordDTO
    {
        /// <summary>
        /// Gets or sets the current password.
        /// </summary>
        public string CurrentPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the confirmation of the new password.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
