namespace CatholicConnect.Donor.Infrastructure.Repositories.Donor
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDonorRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class DonorRepository: IDonorRepository
    {
    }
}
