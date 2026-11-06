namespace CatholicConnect.Acutis.Infrastructure.Repositories.Acutis
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAcutisRepository for the Acutis microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class AcutisRepository: IAcutisRepository
    {
    }
}
