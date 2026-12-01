namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The category of a diocese or a parish (dbo.Diocese.CustomersType, dbo.Parish.CustomersType, script 607). The values are stored and never change.
    /// </summary>
    public enum CustomersType: byte
    {
        /// <summary>A customer that is active (the default).</summary>
        ActiveCustomers = 1,

        /// <summary>Not a customer.</summary>
        NonCustomers = 2,

        /// <summary>A customer that left.</summary>
        FormerCustomers = 3,

        /// <summary>Temporarily closed: a diocese of this category is closed (IsClosed) and the grids show it as Inactive.</summary>
        TemporarilyClosed = 4
    }
}
