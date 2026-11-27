namespace CatholicConnect.Persistence.Handlers
{
    /// <summary>
    /// Runs SQL through Dapper on the Event and Donor database (ConnectionStrings:EdConnString, optionccom_ed) for a service whose own
    /// ConnString points at another database. It has the same members as IDapperHandler; a repository that works on optionccom_ed data
    /// takes this interface instead of IDapperHandler, so the database it reaches is visible in its constructor.
    /// </summary>
    public interface IEdDapperHandler: IDapperHandler
    {
    }
}
