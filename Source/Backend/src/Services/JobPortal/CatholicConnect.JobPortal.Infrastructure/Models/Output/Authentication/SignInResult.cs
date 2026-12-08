namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// An issued Job Portal access token and when it expires.
    /// </summary>
    public class TokenResult
    {
        /// <summary>Gets or sets the signed JWT (audience CatholicConnect.JobPortal).</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets when the token expires (UTC).</summary>
        public DateTime ExpiresAt { get; set; }
    }

    /// <summary>
    /// The answer of a sign-in or an account switch: the token and the account it was issued for.
    /// </summary>
    public class SignInResult: TokenResult
    {
        /// <summary>Gets or sets the account the token was issued for.</summary>
        public AccountResult Account { get; set; } = new();
    }

    /// <summary>
    /// The answer of a password sign-in (phase JP0b): the token, the account and every account of the e-mail. The base of the CFR launch answer.
    /// </summary>
    public class PasswordSignInResult: SignInResult
    {
        /// <summary>Gets or sets every active account of the e-mail, the signed-in one first.</summary>
        public List<AccountResult> Accounts { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the person must choose one of several accounts (Choose Your Account).</summary>
        public bool RequiresChoice { get; set; }
    }

    /// <summary>
    /// The answer of a CFR launch: the password sign-in answer plus the CFR values the app switcher needs.
    /// </summary>
    public class LaunchSignInResult: PasswordSignInResult
    {
        /// <summary>Gets or sets the CFR user id, for the CFR app switcher.</summary>
        public Guid CfrUserId { get; set; }

        /// <summary>Gets or sets the e-mail CFR proved.</summary>
        public string CfrEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets the CFR token of the launch, for the CFR app switcher.</summary>
        public string CfrLaunchToken { get; set; } = string.Empty;

        /// <summary>Gets or sets the CFR product id of the launch.</summary>
        public Guid CfrProductId { get; set; }
    }
}
