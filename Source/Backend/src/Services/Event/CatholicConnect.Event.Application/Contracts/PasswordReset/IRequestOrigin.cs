namespace CatholicConnect.Event.Application.Contracts.PasswordReset
{
    /// <summary>
    /// The site (origin) the current request comes from, as the forgot-password flow needs it to build the reset link (QA D45 / D46).
    /// The API implements it from the Origin header, so the Application layer does not depend on ASP.NET.
    /// </summary>
    public interface IRequestOrigin
    {
        /// <summary>Gets the Origin header of the request (scheme, host and port, for example "https://event.newoptionc.com"); empty when the request has none.</summary>
        string Origin { get; }
    }
}
