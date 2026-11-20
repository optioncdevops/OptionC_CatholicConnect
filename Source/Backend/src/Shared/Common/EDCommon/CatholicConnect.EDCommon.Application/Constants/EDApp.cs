namespace CatholicConnect.EDCommon.Application.Constants
{
    /// <summary>
    /// The two apps that share one account table (dbo.UserDetails): Event and Donor. The numeric values are stored in dbo.UserDetails.LastAppId and never change.
    /// </summary>
    public enum EDApp
    {
        /// <summary>The Event app.</summary>
        Event = 1,

        /// <summary>The Donor app.</summary>
        Donor = 2
    }
}
