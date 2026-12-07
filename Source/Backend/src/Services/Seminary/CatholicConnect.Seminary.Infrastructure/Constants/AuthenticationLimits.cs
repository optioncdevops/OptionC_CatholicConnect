namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the sign-in of the Seminary Portal. The lengths equal the columns of Seminary.UserAccount and the parameters of Seminary.usp_Authentication_Manage
    /// (script 623). They live in the Infrastructure project because the validators (API) and the parameter sizes of the repository both use them. The frontend validator
    /// mirrors these values.
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>Maximum length of an e-mail address (Seminary.UserAccount.Email, the nvarchar(255) @Email parameter).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>Maximum length of a password (the nvarchar(40) @Password parameter).</summary>
        public const int PasswordMaxLength = 40;
    }
}
