namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCongregationService: ICongregationService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCongregationListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCongregationListAsync(CongregationQueryDTO query)
        {
            return Record(nameof(GetCongregationListAsync), query);
        }

        /// <summary>Records GetCongregationByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCongregationByIdAsync(int id)
        {
            return Record(nameof(GetCongregationByIdAsync), id);
        }

        /// <summary>Records GetCongregationOptionsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCongregationOptionsAsync(CongregationOptionQueryDTO query)
        {
            return Record(nameof(GetCongregationOptionsAsync), query);
        }

        /// <summary>Records GetCongregationLogoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCongregationLogoAsync(int id)
        {
            return Record(nameof(GetCongregationLogoAsync), id);
        }

        /// <summary>Records AddCongregationAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCongregationAsync(CongregationDTO input)
        {
            return Record(nameof(AddCongregationAsync), input);
        }

        /// <summary>Records UpdateCongregationAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCongregationAsync(CongregationUpdateDTO input)
        {
            return Record(nameof(UpdateCongregationAsync), input);
        }

        /// <summary>Records SaveCongregationLogoAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveCongregationLogoAsync(CongregationLogoDTO input)
        {
            return Record(nameof(SaveCongregationLogoAsync), input);
        }

        /// <summary>Records DeleteCongregationAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCongregationAsync(int id)
        {
            return Record(nameof(DeleteCongregationAsync), id);
        }

        /// <summary>Records DeleteCongregationLogoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCongregationLogoAsync(int id)
        {
            return Record(nameof(DeleteCongregationLogoAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationProvinceService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCongregationProvinceService: ICongregationProvinceService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetProvinceListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProvinceListAsync(CongregationProvinceQueryDTO query)
        {
            return Record(nameof(GetProvinceListAsync), query);
        }

        /// <summary>Records GetProvinceByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProvinceByIdAsync(int id)
        {
            return Record(nameof(GetProvinceByIdAsync), id);
        }

        /// <summary>Records AddProvinceAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddProvinceAsync(CongregationProvinceDTO input)
        {
            return Record(nameof(AddProvinceAsync), input);
        }

        /// <summary>Records UpdateProvinceAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateProvinceAsync(CongregationProvinceUpdateDTO input)
        {
            return Record(nameof(UpdateProvinceAsync), input);
        }

        /// <summary>Records DeleteProvinceAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteProvinceAsync(int id)
        {
            return Record(nameof(DeleteProvinceAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationRequestService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCongregationRequestService: ICongregationRequestService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetRequestListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRequestListAsync(CongregationRequestQueryDTO query)
        {
            return Record(nameof(GetRequestListAsync), query);
        }

        /// <summary>Records GetRequestByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRequestByIdAsync(int id)
        {
            return Record(nameof(GetRequestByIdAsync), id);
        }

        /// <summary>Records ApproveRequestAsync.</summary>
        /// <param name="input">The approval.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveRequestAsync(CongregationRequestApproveDTO input)
        {
            return Record(nameof(ApproveRequestAsync), input);
        }

        /// <summary>Records RejectRequestAsync.</summary>
        /// <param name="input">The rejection.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectRequestAsync(CongregationRequestRejectDTO input)
        {
            return Record(nameof(RejectRequestAsync), input);
        }
    }
}
