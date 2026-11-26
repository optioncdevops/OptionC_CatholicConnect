namespace CatholicConnect.Persistence.Handlers
{
    /// <summary>
    /// Dapper implementation of IEDDapperHandler: the DapperHandler calls (own SqlConnection per call, 300-second timeout, typed parameters) on
    /// ConnectionStrings:EDConnString, the Event / Donor database, instead of ConnString.
    /// </summary>
    /// <param name="configuration">Application configuration holding the EDConnString connection string.</param>
    public class EDDapperHandler(IConfiguration configuration): DapperHandler(configuration), IEDDapperHandler
    {
        /// <summary>
        /// Gets the name of the connection string every call of this handler opens: EDConnString (the Event / Donor database).
        /// </summary>
        protected override string ConnectionName => Constant.DBConnectionName.EDConnString;
    }
}
