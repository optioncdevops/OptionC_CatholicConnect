namespace CatholicConnect.Event.Infrastructure.Repositories.Event
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class EventRepository: IEventRepository
    {
    }
}
