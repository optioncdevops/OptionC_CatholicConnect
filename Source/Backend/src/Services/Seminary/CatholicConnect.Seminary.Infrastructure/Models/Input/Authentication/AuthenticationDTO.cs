namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The sign-in form of the Seminary Portal (AuthenticationController.SignIn).
    /// </summary>
    public class SignInDTO
    {
        /// <summary>Gets or sets the e-mail of the account (Seminary.UserAccount.Email).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the password typed on the form; it is compared in SQL Server and never stored, logged or returned.</summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// The seminary a signed-in person enters (AuthenticationController.ChooseSeminary): the Choose Seminary page after a sign-in with two or more seminaries, and the seminary switcher.
    /// </summary>
    public class ChooseSeminaryDTO
    {
        /// <summary>Gets or sets the Seminary.Seminary row to enter; the server checks that the signed-in person is linked to it.</summary>
        public int SeminaryId { get; set; }
    }
}
