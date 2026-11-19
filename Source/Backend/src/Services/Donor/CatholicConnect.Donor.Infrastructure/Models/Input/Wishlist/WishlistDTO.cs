namespace CatholicConnect.Donor.Infrastructure.Models.Input.Wishlist
{
    /// <summary>
    /// Input DTO of a wishlist add (legacy AddWishList, a GET with the donor from the browser): the event. The donor is the token's user, never
    /// a field.
    /// </summary>
    public class WishlistAddDTO
    {
        /// <summary>Gets or sets the event (a fund-raising, not-deleted event of one of the caller's organisations).</summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// The wishlist row a remove names (legacy remove-donor-wishlist, inline SQL with no owner check); it must be a listed row of the caller.
    /// </summary>
    public class WishlistKeyDTO
    {
        /// <summary>Gets or sets the wishlist row (Donor.MyWishlist.WishlistId).</summary>
        public int WishlistId { get; set; }
    }

    /// <summary>
    /// Query DTO of My Wishlist: paging, search (a prefix of the event or organisation name) and sort (added, the default, newest first; event;
    /// organization).
    /// </summary>
    public class WishlistQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// One row of a wishlist payment: the event, the amount the donor typed and Donate As (individual, or one of the caller's joined groups).
    /// </summary>
    public class WishlistPayLineDTO
    {
        /// <summary>Gets or sets the event of the row.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the amount (1.00 to 999,999.99, two decimals).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets Donate As: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the group of a group row (one of the caller's joined groups); ignored for an individual row.</summary>
        public int? GroupId { get; set; }
    }

    /// <summary>
    /// Input DTO of a wishlist payment (legacy update-wishlist: a "$" / "," delimited string with float amounts, defect 15): a typed list of
    /// rows, each charged as a one-time donation.
    /// </summary>
    public class WishlistPayDTO
    {
        /// <summary>Gets or sets the rows to pay (1 to 50, an event once).</summary>
        public List<WishlistPayLineDTO> Lines { get; set; } = [];
    }
}
