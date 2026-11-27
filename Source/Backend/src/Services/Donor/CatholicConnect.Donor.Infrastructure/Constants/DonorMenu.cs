namespace CatholicConnect.Donor.Infrastructure.Constants
{
    /// <summary>
    /// Entries of Donor.Menu_List that the Donor API leaves out of every menu it sends (owner decision 2026-11-26: the organisations, their access rights, their logo
    /// and their CFR sync are managed in the Acutis portal, ParishAcutis phase 11). The rows stay in the table untouched (no script); the Donor pages, routes and
    /// API stay as they are for now.
    /// </summary>
    public static class DonorMenu
    {
        /// <summary>
        /// The hidden entries (Donor.Menu_List.Menu_Id, SuperAdmin only): 104 Organization Access Rights (seeded by 003) and 109 Organizations (seeded by 008).
        /// </summary>
        public static readonly FrozenSet<int> HiddenFeatureIds = FrozenSet.ToFrozenSet([104, 109]);
    }
}
