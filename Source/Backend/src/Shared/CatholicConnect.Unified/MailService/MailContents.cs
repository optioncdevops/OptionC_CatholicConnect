namespace CatholicConnect.Unified.MailService
{
    /// <summary>
    /// All HTML of the system mails: the branded shell and one method per mail body. Every value is HTML-encoded.
    /// Add a method here per mail; <see cref="ISmtpMailService"/> wraps the body in <see cref="BrandedShell"/> when it sends.
    /// </summary>
    public static class MailContents
    {
        private const string FallbackContactAddress = "noreply@example.com";

        /// <summary>
        /// Wraps a mail body in the branded HTML shell (colours, disclaimer, contact address).
        /// </summary>
        /// <param name="mailContent">Inner HTML of the mail.</param>
        /// <param name="contactAddress">Contact address named in the disclaimer; a no-reply address is used when blank.</param>
        /// <returns>The complete HTML body.</returns>
        public static string BrandedShell(string mailContent, string? contactAddress)
        {
            string contact = string.IsNullOrWhiteSpace(contactAddress) ? FallbackContactAddress : contactAddress.Trim();

            return @"<div style=""color: #000; font-family: Verdana, Arial, Helvetica, sans-serif; font-size: 13px; line-height: 1.629; background: linear-gradient(90deg, rgb(180, 208, 224) 0%, rgb(221, 238, 255) 100%); box-shadow: inset 0 0 20px #82b3cf; padding: 1rem 2rem;"">"
                + @"<div style=""background-color:#fff;padding: 2rem;"">"
                + mailContent
                + @"<p style=""margin-top:2rem;border-top:solid 1px #808080""><span style=""text-transform: uppercase; font-size: 10pt;"">Disclaimer</span><br /><span style=""line-height: 12.26px; font-size: 8pt"">Please do not respond directly to this email. The originating email, "
                + HtmlEncode(contact)
                + ", is not monitored.<br /></span></p></div></div>";
        }

        /// <summary>
        /// Builds the mail that carries the first-login credentials of a new account.
        /// </summary>
        /// <param name="accountLabel">Name of the account type or application.</param>
        /// <param name="firstName">First name of the recipient.</param>
        /// <param name="username">Login user name.</param>
        /// <param name="password">First-login (temporary) password.</param>
        /// <param name="loginUrl">Optional login page URL; the link is left out when blank.</param>
        /// <returns>The HTML body.</returns>
        public static string NewUserCredentials(string accountLabel, string firstName, string username, string password, string? loginUrl)
        {
            var body = new StringBuilder();
            body.Append("<h2>Your Catholic Connect account</h2>");
            body.Append("<p>Hello ").Append(HtmlEncode(firstName)).Append(",</p>");
            body.Append("<p>An account has been created for you on <strong>").Append(HtmlEncode(accountLabel)).Append("</strong>.</p>");
            body.Append("<p>Use the credentials below to sign in:</p>");
            body.Append("<ul>");
            body.Append("<li><strong>Username:</strong> ").Append(HtmlEncode(username)).Append("</li>");
            body.Append("<li><strong>Temporary password:</strong> ").Append(HtmlEncode(password)).Append("</li>");
            body.Append("</ul>");
            if (!string.IsNullOrWhiteSpace(loginUrl))
            {
                body.Append("<p><a href=\"").Append(HtmlEncode(loginUrl.Trim())).Append("\">Open login page</a></p>");
            }

            body.Append("<p><strong>Important:</strong> you will be asked to choose a new password the first time you sign in.</p>");
            body.Append("<p>- Catholic Connect</p>");
            return body.ToString();
        }

        /// <summary>
        /// Builds the mail that carries the verification code of the "Forgot password" flow.
        /// </summary>
        /// <param name="firstName">First name of the recipient, or null.</param>
        /// <param name="code">The verification code.</param>
        /// <param name="expiryMinutes">Minutes the code stays valid.</param>
        /// <returns>The HTML body.</returns>
        public static string PasswordResetCode(string? firstName, string code, int expiryMinutes)
        {
            var body = new StringBuilder();
            body.Append("<h2>Reset your password</h2>");
            body.Append("<p>Hello").Append(string.IsNullOrWhiteSpace(firstName) ? string.Empty : $" {HtmlEncode(firstName.Trim())}").Append(",</p>");
            body.Append("<p>We received a request to reset the password of your Catholic Connect account. Enter this verification code on the reset page to continue.</p>");
            body.Append("<p style=\"font-size:28px;font-weight:700;letter-spacing:8px;font-family:Consolas,'Courier New',monospace;\">").Append(HtmlEncode(code)).Append("</p>");
            body.Append("<p>The code expires in ").Append(expiryMinutes).Append(" minutes and can only be used once. Never share it with anyone.</p>");
            body.Append("<p>If you did not ask to reset your password, you can ignore this email - your password has not changed.</p>");
            body.Append("<p>- Catholic Connect</p>");
            return body.ToString();
        }

        /// <summary>The subject of the forgot-password mail that carries the reset link.</summary>
        public const string PasswordResetSubject = "Reset Your Catholic Connect Password";

        /// <summary>
        /// Builds the mail that carries the reset link of the "Forgot password" flow (the link holds a one-time token; the mail is the only place it is ever sent).
        /// </summary>
        /// <param name="firstName">First name of the recipient, or null.</param>
        /// <param name="resetLink">The full address of the reset page with the token.</param>
        /// <param name="expiryMinutes">Minutes the link stays valid.</param>
        /// <returns>The HTML body.</returns>
        public static string PasswordResetLink(string? firstName, string resetLink, int expiryMinutes)
        {
            return PasswordResetLink(firstName, resetLink, expiryMinutes, DefaultProductName);
        }

        /// <summary>The product name the shared mails use when a service does not name its own.</summary>
        public const string DefaultProductName = "Catholic Connect";

        /// <summary>
        /// Builds the subject of the forgot-password mail for a product, for example "Reset Your EventGive Password".
        /// </summary>
        /// <param name="productName">The product the user signed up to; blank falls back to <see cref="DefaultProductName"/>.</param>
        /// <returns>The subject.</returns>
        public static string PasswordResetSubjectFor(string? productName)
        {
            return $"Reset Your {(string.IsNullOrWhiteSpace(productName) ? DefaultProductName : productName.Trim())} Password";
        }

        /// <summary>
        /// Writes a validity period for a mail: whole hours when the minutes divide by 60 ("24 hours", "1 hour"), otherwise minutes ("30 minutes").
        /// </summary>
        /// <param name="expiryMinutes">Minutes the link stays valid.</param>
        /// <returns>The text, for example "24 hours".</returns>
        public static string ExpiryText(int expiryMinutes)
        {
            if (expiryMinutes > 0 && expiryMinutes % 60 == 0)
            {
                int hours = expiryMinutes / 60;
                return hours == 1 ? "1 hour" : $"{hours} hours";
            }

            return expiryMinutes == 1 ? "1 minute" : $"{expiryMinutes} minutes";
        }

        /// <summary>
        /// Builds the mail that carries the reset link of the "Forgot password" flow for a named product. The validity is written as hours when the minutes are
        /// whole hours ("24 hours", not "1440 minutes").
        /// </summary>
        /// <param name="firstName">First name of the recipient, or null.</param>
        /// <param name="resetLink">The full address of the reset page with the token.</param>
        /// <param name="expiryMinutes">Minutes the link stays valid.</param>
        /// <param name="productName">The product the user signed up to; blank falls back to <see cref="DefaultProductName"/>.</param>
        /// <returns>The HTML body.</returns>
        public static string PasswordResetLink(string? firstName, string resetLink, int expiryMinutes, string? productName)
        {
            ArgumentNullException.ThrowIfNull(resetLink);

            string product = HtmlEncode(string.IsNullOrWhiteSpace(productName) ? DefaultProductName : productName.Trim());
            var body = new StringBuilder();
            body.Append("<h2>Reset your password</h2>");
            body.Append("<p>Hello").Append(string.IsNullOrWhiteSpace(firstName) ? string.Empty : $" {HtmlEncode(firstName.Trim())}").Append(",</p>");
            body.Append("<p>We received a request to reset the password of your ").Append(product).Append(" account. Use the link below to choose a new password.</p>");
            body.Append("<p><a href=\"").Append(HtmlEncode(resetLink.Trim())).Append("\">Reset my password</a></p>");
            body.Append("<p>The link expires in ").Append(ExpiryText(expiryMinutes)).Append(" and can only be used once. Never share it with anyone.</p>");
            body.Append("<p>If you did not ask to reset your password, you can ignore this email - your password has not changed.</p>");
            body.Append("<p>- ").Append(product).Append("</p>");
            return body.ToString();
        }

        /// <summary>
        /// Builds the mail that tells a user a news item of a category they follow was published (Communication Center news category alert).
        /// </summary>
        /// <param name="firstName">First name of the recipient, or null.</param>
        /// <param name="title">Title of the news item.</param>
        /// <param name="summary">Short description of the news item, or null.</param>
        /// <returns>The HTML body.</returns>
        public static string NewsCategoryAlert(string? firstName, string title, string? summary)
        {
            var body = new StringBuilder();
            body.Append("<p>Hello").Append(string.IsNullOrWhiteSpace(firstName) ? string.Empty : $" {HtmlEncode(firstName.Trim())}").Append(",</p>");
            body.Append("<p>New news was published in a category you follow:</p>");
            body.Append("<h3>").Append(HtmlEncode(title)).Append("</h3>");
            if (!string.IsNullOrWhiteSpace(summary))
            {
                body.Append("<p>").Append(HtmlEncode(summary.Trim())).Append("</p>");
            }

            body.Append("<p>Sign in to the parish portal to read it. You can change which news you receive by email in the Communication Center.</p>");
            return body.ToString();
        }

        /// <summary>The subject of the invitation to the Institution portal (a new account: the mail carries the set-password link).</summary>
        public const string InstitutionInvitationSubject = "You Are Invited To The Catholic Connect Institution Portal";

        /// <summary>
        /// Builds the invitation of a new Institution portal account (Institutions IN8 / IN10): the institution's name and the one-time link of the Set Password page.
        /// </summary>
        /// <param name="firstName">First name of the recipient, or null.</param>
        /// <param name="institutionName">The name of the institution the account opens.</param>
        /// <param name="setPasswordLink">The full address of the Set Password page with the token.</param>
        /// <param name="expiryDays">Days the link stays valid.</param>
        /// <returns>The HTML body.</returns>
        public static string InstitutionInvitation(string? firstName, string institutionName, string setPasswordLink, int expiryDays)
        {
            ArgumentNullException.ThrowIfNull(institutionName);
            ArgumentNullException.ThrowIfNull(setPasswordLink);

            var body = new StringBuilder();
            body.Append("<h2>Welcome to the Institution portal</h2>");
            body.Append("<p>Hello").Append(string.IsNullOrWhiteSpace(firstName) ? string.Empty : $" {HtmlEncode(firstName.Trim())}").Append(",</p>");
            body.Append("<p>You have been given access to <strong>").Append(HtmlEncode(institutionName.Trim())).Append("</strong> in the Catholic Connect Institution portal. Use the link below to choose your password and sign in.</p>");
            body.Append("<p><a href=\"").Append(HtmlEncode(setPasswordLink.Trim())).Append("\">Set my password</a></p>");
            body.Append("<p>The link expires in ").Append(expiryDays).Append(" days and can only be used once. Never share it with anyone.</p>");
            body.Append("<p>If you did not expect this invitation, you can ignore this email.</p>");
            body.Append("<p>- Catholic Connect</p>");
            return body.ToString();
        }

        /// <summary>The subject of the mail that tells an existing Catholic Connect account it was given access to an institution.</summary>
        public const string InstitutionAccessSubject = "You Have Access To An Institution In Catholic Connect";

        /// <summary>
        /// Builds the mail that tells an existing Catholic Connect account it was given access to an institution (Institutions IN19: no second account, the password is unchanged).
        /// </summary>
        /// <param name="firstName">First name of the recipient, or null.</param>
        /// <param name="institutionName">The name of the institution the account now opens.</param>
        /// <param name="signInUrl">The address of the Sign In page of the institution app.</param>
        /// <returns>The HTML body.</returns>
        public static string InstitutionAccessGranted(string? firstName, string institutionName, string signInUrl)
        {
            ArgumentNullException.ThrowIfNull(institutionName);
            ArgumentNullException.ThrowIfNull(signInUrl);

            var body = new StringBuilder();
            body.Append("<h2>New institution access</h2>");
            body.Append("<p>Hello").Append(string.IsNullOrWhiteSpace(firstName) ? string.Empty : $" {HtmlEncode(firstName.Trim())}").Append(",</p>");
            body.Append("<p>Your Catholic Connect account has been given access to <strong>").Append(HtmlEncode(institutionName.Trim())).Append("</strong> in the Institution portal. Sign in with your usual email and password.</p>");
            body.Append("<p><a href=\"").Append(HtmlEncode(signInUrl.Trim())).Append("\">Sign in to the Institution portal</a></p>");
            body.Append("<p>If you do not know your password, use Forgot Password on the sign-in page.</p>");
            body.Append("<p>- Catholic Connect</p>");
            return body.ToString();
        }

        /// <summary>The subject of the compliance reminder of the Institution portal.</summary>
        public const string InstitutionComplianceReminderSubject = "Compliance Renewals Due In Your Institution";

        /// <summary>
        /// Builds the compliance reminder of the Institution portal (Institutions IN29, phase IN5): the items of one institution that reached 90, 60 or 30 days before their
        /// renewal date, or are due today, and a link to the Sign In page. The recipient is an Institution Admin or a person given access to Compliance Renewals or the module.
        /// </summary>
        /// <param name="firstName">First name of the recipient, or null.</param>
        /// <param name="institutionName">The name of the institution.</param>
        /// <param name="lines">The items to renew.</param>
        /// <param name="signInUrl">The address of the Sign In page of the institution app, or null / empty for no link.</param>
        /// <returns>The HTML body.</returns>
        public static string InstitutionComplianceReminder(string? firstName, string institutionName, IReadOnlyCollection<ComplianceReminderMailLine> lines, string? signInUrl)
        {
            ArgumentNullException.ThrowIfNull(institutionName);
            ArgumentNullException.ThrowIfNull(lines);

            var body = new StringBuilder();
            body.Append("<h2>Compliance renewals</h2>");
            body.Append("<p>Hello").Append(string.IsNullOrWhiteSpace(firstName) ? string.Empty : $" {HtmlEncode(firstName.Trim())}").Append(",</p>");
            body.Append("<p>The following items of <strong>").Append(HtmlEncode(institutionName.Trim())).Append("</strong> are due for renewal:</p>");
            body.Append("<table cellpadding=\"6\" cellspacing=\"0\" border=\"1\"><tr><th>Person</th><th>Item</th><th>Due on</th><th>Days left</th></tr>");
            foreach (var line in lines)
            {
                body.Append("<tr><td>").Append(HtmlEncode(line.PersonName)).Append("</td><td>").Append(HtmlEncode(line.ItemName)).Append("</td><td>").Append(HtmlEncode(line.DueOn))
                    .Append("</td><td>").Append(line.DaysLeft <= 0 ? "Today" : line.DaysLeft.ToString(CultureInfo.InvariantCulture)).Append("</td></tr>");
            }

            body.Append("</table>");
            if (!string.IsNullOrWhiteSpace(signInUrl))
            {
                body.Append("<p><a href=\"").Append(HtmlEncode(signInUrl.Trim())).Append("\">Open Compliance Renewals in the Institution portal</a></p>");
            }

            body.Append("<p>You receive this email because you keep the staff records of this institution.</p>");
            body.Append("<p>- Catholic Connect</p>");
            return body.ToString();
        }

        private static string HtmlEncode(string? value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }
    }
}
