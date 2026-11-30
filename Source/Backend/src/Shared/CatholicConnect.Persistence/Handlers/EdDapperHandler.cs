namespace CatholicConnect.Persistence.Handlers
{
    /// <summary>
    /// Dapper implementation of IEdDapperHandler: the DapperHandler behaviour (its own SqlConnection per call, 300-second timeout) on
    /// ConnectionStrings:EdConnString, the Event and Donor database optionccom_ed, instead of ConnString.
    /// </summary>
    /// <param name="configuration">Application configuration holding the EdConnString connection string.</param>
    public class EdDapperHandler(IConfiguration configuration): DapperHandler(configuration), IEdDapperHandler
    {
        /// <summary>
        /// Gets the name of the connection string this handler opens: EdConnString (optionccom_ed).
        /// </summary>
        protected override string ConnectionName => Constant.DBConnectionName.EdConnString;
    }
}
