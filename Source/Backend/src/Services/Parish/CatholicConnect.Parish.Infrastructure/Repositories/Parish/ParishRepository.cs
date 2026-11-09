namespace CatholicConnect.Parish.Infrastructure.Repositories.Parish
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class ParishRepository: IParishRepository
    {
    }
}
