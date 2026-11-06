namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.ParishAcutis
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishAcutisRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class ParishAcutisRepository: IParishAcutisRepository
    {
    }
}
