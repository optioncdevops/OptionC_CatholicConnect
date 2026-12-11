namespace CatholicConnect.Unified.EventPortal
{
    /// <summary>
    /// The built-in passphrase that locks the organisation payment keys of dbo.OrganizationPayment (owner decision 2026-12-09, as MattMoney keeps its own key in code): the ParishAcutis
    /// API saves the keys under it and the Event API opens them with it, so both must carry the same value. It is used when MattMoney:OrgKeyEncryptionKey is not set; a value in
    /// the settings overrides it. Changing this value makes every stored key unreadable until the organisations enter their keys again.
    /// </summary>
    public static class MattMoneyKeyDefaults
    {
        /// <summary>The passphrase used when MattMoney:OrgKeyEncryptionKey is empty (40 characters, within the 32 to 128 the procedure accepts).</summary>
        public const string OrgKeyPassphrase = "k2WpD2hMncULhxEZTjWUvQryeZfibAMrxoPzDCVp";
    }
}
