namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of Donor.usp_EventShare_Manage (column Outcome, script 026). The values are written by the procedure and never change;
    /// EventShareService maps them to a status and a DonorMessages text.
    /// </summary>
    public enum EventShareOutcome
    {
        /// <summary>The links were stored, the groups shared, or the link accepted.</summary>
        Done = 1,

        /// <summary>The event is not one the caller may share, a group is not his, or the link is not valid.</summary>
        NotFound = 2,

        /// <summary>A donor's social or e-mail share of an event whose global share switch is off.</summary>
        NotGlobal = 3,

        /// <summary>The caller's membership of the link's organisation was removed by the Admin; nothing was written.</summary>
        MembershipRemoved = 4
    }
}
