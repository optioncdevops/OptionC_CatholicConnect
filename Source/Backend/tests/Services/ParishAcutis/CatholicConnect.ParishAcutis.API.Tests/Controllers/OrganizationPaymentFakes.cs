namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IOrganizationPaymentService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeOrganizationPaymentService: IOrganizationPaymentService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetOrganizationPaymentAsync.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationPaymentAsync(int organizationId)
        {
            Calls.Add(nameof(GetOrganizationPaymentAsync));
            LastArgument = organizationId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveOrganizationPaymentAsync.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveOrganizationPaymentAsync(OrganizationPaymentDTO input)
        {
            Calls.Add(nameof(SaveOrganizationPaymentAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
