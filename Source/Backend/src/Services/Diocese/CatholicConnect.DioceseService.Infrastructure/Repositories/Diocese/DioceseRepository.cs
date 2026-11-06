namespace CatholicConnect.Diocese.Infrastructure.Repositories.Diocese
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDioceseRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class DioceseRepository: IDioceseRepository
    {
    }
}
