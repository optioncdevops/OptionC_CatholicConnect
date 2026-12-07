namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIAssistant
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAIAssistantRepository for the AIAssistant microservice.
    /// Infrastructure Responsibility:
    /// - Runs QueryText / StoredProcedure through IDapperHandler with the names of Params; inject IDapperHandler on the one-line constructor when the first method is added.
    /// </summary>
    public class AIAssistantRepository: IAIAssistantRepository
    {
    }
}
