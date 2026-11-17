namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of the directory writes (column Outcome of Donor.usp_Organization_Manage, Donor.usp_Donor_Manage and
    /// Donor.usp_Profile_Manage, scripts 009 and 010). The values are written by the procedures and never change; each service maps the codes
    /// its action can return to a status and a DonorMessages text.
    /// </summary>
    public enum DirectoryOutcome
    {
        /// <summary>The write was done (a create: the record was created).</summary>
        Done = 1,

        /// <summary>The organisation is unknown, or the account is not a member of the token's organisation.</summary>
        NotFound = 2,

        /// <summary>Another organisation already has the e-mail.</summary>
        EmailInUse = 3,

        /// <summary>The account is already a member of the organisation.</summary>
        AlreadyMember = 4,

        /// <summary>An existing account joined the organisation.</summary>
        Joined = 5,

        /// <summary>A deleted membership in the organisation was restored.</summary>
        Reactivated = 6,

        /// <summary>The member is not a donor (role 3), so the action is refused.</summary>
        NotADonor = 7,

        /// <summary>Only a donor can be promoted.</summary>
        NotPromotable = 8,

        /// <summary>Only an Admin promoted from donor can be demoted.</summary>
        NotDemotable = 9,

        /// <summary>The caller cannot demote himself.</summary>
        CannotDemoteSelf = 10,

        /// <summary>The account with the e-mail is deleted.</summary>
        AccountUnavailable = 11,

        /// <summary>A state or country is not in the look-up lists.</summary>
        LookupInvalid = 12
    }
}
