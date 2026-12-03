namespace CatholicConnect.Seminary.Infrastructure.Repositories.Seminary
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISeminaryRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class SeminaryRepository: ISeminaryRepository
    {
    }
}
