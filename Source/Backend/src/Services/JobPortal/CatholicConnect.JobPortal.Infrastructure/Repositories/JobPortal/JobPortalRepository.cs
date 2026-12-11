namespace CatholicConnect.JobPortal.Infrastructure.Repositories.JobPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IJobPortalRepository for the JobPortal microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class JobPortalRepository: IJobPortalRepository
    {
    }
}
