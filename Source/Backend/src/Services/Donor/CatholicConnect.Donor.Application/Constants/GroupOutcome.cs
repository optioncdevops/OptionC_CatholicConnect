namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of the donor's groups, organisation view and subscriptions (column Outcome of Donor.usp_Group_Manage,
    /// Donor.usp_Membership_Manage and Donor.usp_Subscription_Manage, script 012). The values are written by the procedures and never change;
    /// each service maps the codes its action can return to a status and a DonorMessages text. Kept apart from DirectoryOutcome so the slice A
    /// mappings stay as they are.
    /// </summary>
    public enum GroupOutcome
    {
        /// <summary>The write was done (a create: the group was created).</summary>
        Done = 1,

        /// <summary>The group, member, invitation, membership or subscription is unknown, deleted or not the caller's own.</summary>
        NotFound = 2,

        /// <summary>The caller does not administer the group (a delete: neither the creator nor a group admin).</summary>
        NotGroupAdmin = 3,

        /// <summary>The caller is not a joined member, so he cannot exit.</summary>
        NotJoined = 4,

        /// <summary>The creator of the group cannot be removed.</summary>
        CreatorNotRemovable = 5,

        /// <summary>The caller tried to remove himself (exit is the way to leave).</summary>
        CannotRemoveSelf = 6,

        /// <summary>A relation type other than the offered ones (101 Mother, 102 Father).</summary>
        RelationTypeInvalid = 7
    }
}
