namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of Donor.usp_Wishlist_Manage (column Outcome, script 023). The values are written by the procedure and never change;
    /// WishlistService maps them to a status and a DonorMessages text.
    /// </summary>
    public enum WishlistOutcome
    {
        /// <summary>The row was added, restored or removed.</summary>
        Done = 1,

        /// <summary>The event is not a fund-raising, not-deleted event of the caller's organisations, or the row is not a listed row of the caller.</summary>
        NotFound = 2,

        /// <summary>The event is already on the caller's wishlist: nothing changed.</summary>
        AlreadyAdded = 3
    }
}
