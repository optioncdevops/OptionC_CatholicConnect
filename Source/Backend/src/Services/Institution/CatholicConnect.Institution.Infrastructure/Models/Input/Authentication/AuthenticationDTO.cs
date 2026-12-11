namespace CatholicConnect.Institution.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The base of the e-mail inputs: the e-mail address of an account.
    /// </summary>
    public class EmailDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address of the account.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.SignIn: the e-mail and password of an Institution portal account. Checked by SignInDTOValidator.
    /// </summary>
    public class SignInDTO: EmailDTO
    {
        /// <summary>
        /// Gets or sets the password, compared in SQL Server; it is never stored or logged.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.ForgotPassword: the e-mail of the account that asks for a link. Checked by ForgotPasswordDTOValidator.
    /// </summary>
    public class ForgotPasswordDTO: EmailDTO
    {
    }

    /// <summary>
    /// The body of AuthenticationController.SelectInstitution: the institution chosen on Choose Your Institution (IN19). The account must hold an active row for it; the server
    /// checks that, so a request that names another institution is refused.
    /// </summary>
    public class SelectInstitutionDTO
    {
        /// <summary>
        /// Gets or sets the institution (dbo.Institution.Id) to open.
        /// </summary>
        public int InstitutionId { get; set; }
    }

    /// <summary>
    /// The body of AuthenticationController.AuthenticateLaunch: the one-time code CFR put in the launch URL, the kind of entity and the institution the person clicked in the CFR hub
    /// (IN19). Checked by CfrLaunchDTOValidator.
    /// </summary>
    public class CfrLaunchDTO
    {
        /// <summary>
        /// Gets or sets the one-time launch code; the API exchanges it with CFR, which proves the e-mail address.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind of entity the launch URL named (a hint only, for example "institution"). Optional.
        /// </summary>
        public string? EntityType { get; set; }

        /// <summary>
        /// Gets or sets the institution (dbo.Institution.Id, the EntityId of the CFR launch) the person clicked in the hub; null when the URL named none (one institution goes
        /// straight in, several answer the choice). The account must hold an active row for it.
        /// </summary>
        public int? EntityId { get; set; }
    }

    /// <summary>
    /// The new password typed twice: the shared part of SetPasswordDTO and ChangePasswordDTO.
    /// </summary>
    public class NewPasswordDTO
    {
        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password typed a second time; it must equal NewPassword.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.SetPassword: the token of the link and the new password typed twice. Checked by SetPasswordDTOValidator.
    /// </summary>
    public class SetPasswordDTO: NewPasswordDTO
    {
        /// <summary>
        /// Gets or sets the token of the invitation or forgot-password link (the plain value from the mail; only its SHA-256 hash is ever stored).
        /// </summary>
        public string Token { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.ChangePassword: the current password and the new password typed twice. Checked by ChangePasswordDTOValidator.
    /// </summary>
    public class ChangePasswordDTO: NewPasswordDTO
    {
        /// <summary>
        /// Gets or sets the current password, checked in SQL Server before anything changes.
        /// </summary>
        public string CurrentPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// What a proven sign-in (password, CFR launch or the token of SelectInstitution) asks IAuthenticationService.StartSessionAsync for: the account and the institution to open.
    /// Built on the server, never bound from a request.
    /// </summary>
    public class SessionStartDTO
    {
        /// <summary>
        /// Gets or sets the account whose identity is proven.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the institution to open; 0 = choose automatically (one institution goes straight in, several answer the choice token).
        /// </summary>
        public int InstitutionId { get; set; }
    }
}
