namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of the public sign-up (Donor.usp_Registration_Manage ActionId 3). The values are written by the procedure.
    /// </summary>
    public enum SignUpOutcome
    {
        /// <summary>A new account was created with the role Donor.</summary>
        Created = 1,

        /// <summary>An existing account joined the organisation with the role Donor.</summary>
        Joined = 2,

        /// <summary>The account is already a member of the organisation.</summary>
        AlreadyMember = 3,

        /// <summary>The account exists and the password given is not its password.</summary>
        WrongPassword = 4,

        /// <summary>The organisation is unknown or has no active Donor licence.</summary>
        OrganizationClosed = 5,

        /// <summary>The account with this e-mail is deleted; it is never reactivated by a sign-up.</summary>
        AccountUnavailable = 6,

        /// <summary>The account's membership in the organisation was removed or its access switched off by the organisation.</summary>
        MembershipRemoved = 7
    }
}
