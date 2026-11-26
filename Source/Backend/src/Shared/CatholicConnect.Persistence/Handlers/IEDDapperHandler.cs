namespace CatholicConnect.Persistence.Handlers
{
    /// <summary>
    /// The Dapper handler of the Event / Donor database (optionccom_ed, ConnectionStrings:EDConnString) for a host that reads two databases. It has the
    /// members of IDapperHandler; a repository injects it beside IDapperHandler (ConnString) and picks the one that holds the data. Only the Report
    /// service registers it; every other host keeps the one IDapperHandler.
    /// </summary>
    public interface IEDDapperHandler: IDapperHandler
    {
    }
}
