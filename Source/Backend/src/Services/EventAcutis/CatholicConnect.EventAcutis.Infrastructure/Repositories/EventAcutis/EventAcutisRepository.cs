namespace CatholicConnect.EventAcutis.Infrastructure.Repositories.EventAcutis
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventAcutisRepository for the EventAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class EventAcutisRepository: IEventAcutisRepository
    {
    }
}
