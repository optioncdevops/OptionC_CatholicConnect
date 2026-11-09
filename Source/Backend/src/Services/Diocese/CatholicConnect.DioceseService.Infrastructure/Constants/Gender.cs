namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Gender of a person account (dbo.UserAccount.Gender). The values are the legacy coding and are stored: 0 Male, 1 Female.
    /// </summary>
    public enum Gender: byte
    {
        /// <summary>Male.</summary>
        Male = 0,

        /// <summary>Female.</summary>
        Female = 1
    }
}
